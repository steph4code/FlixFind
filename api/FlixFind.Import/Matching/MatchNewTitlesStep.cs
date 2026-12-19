using System.Diagnostics;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using FlixFind.Import.Tmdb;
using Microsoft.Extensions.Options;
using Npgsql;

namespace FlixFind.Import.Matching;

/// <summary>
/// Matches IMDb candidates that aren't in the catalog yet on TMDB and saves them to catalog.title.
/// Works through staging.candidate by votes, one page per transaction, so a stopped run resumes where it left off.
/// </summary>
public sealed class MatchNewTitlesStep(
    IServiceScopeFactory scopes,
    NpgsqlDataSource dataSource,
    IOptions<CatalogImportOptions> options,
    TimeProvider time,
    CandidateQueue queue,
    TitlePageWriter writer,
    ILogger<MatchNewTitlesStep> logger) : IImportStep
{
    /// <summary>Consecutive transient failures after which the run stops: TMDB is probably down.</summary>
    internal const int MaxConsecutiveFailures = 50;

    public string Name => "Match new titles";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var opts = options.Value;
        await using var runScope = scopes.CreateAsyncScope();
        var matcher = runScope.ServiceProvider.GetRequiredService<ITitleMatcher>();
        var languages = await LoadLanguagesAsync(ct);

        var afterVotes = int.MaxValue;
        var afterId = "";
        var page = 0;
        var consecutiveFailed = 0;

        while (true)
        {
            ct.ThrowIfCancellationRequested();
            var size = opts.BatchSize;
            if (ctx.MatchCount is { } limit)
            {
                var remaining = limit - ctx.Stats.Matched;
                if (remaining <= 0) break;
                size = (int)Math.Min(size, remaining);
            }

            var candidates = await queue.ReadAsync(afterVotes, afterId, size, ctx.Kind, ct);
            if (candidates.Count == 0) break;
            page++;
            var started = Stopwatch.GetTimestamp();

            var (outcomes, tripped) = await MatchPageAsync(matcher, candidates, opts.MaxConcurrency, consecutiveFailed, ct);
            consecutiveFailed = tripped.Consecutive;

            var (titles, failures, matched, notFound, errors, ageRatings, enrichment) = await SortOutcomesAsync(candidates, outcomes, languages, ctx.RunId, ct);
            var inserted = await writer.SavePageAsync(titles, failures, ct, ageRatings, enrichment);

            ctx.Stats.Matched += matched;
            ctx.Stats.NotFound += notFound;
            ctx.Stats.Errors += errors;
            ctx.Stats.Inserted += inserted;

            var elapsed = Stopwatch.GetElapsedTime(started);
            logger.LogInformation(
                "Match page {Page}: {Count} titles, matched {Matched}, not found {NotFound}, errors {Errors}, saved {Saved} ({Rate:0.0}/s)",
                page, candidates.Count, matched, notFound, errors, inserted, candidates.Count / Math.Max(elapsed.TotalSeconds, 0.001));

            if (tripped.Aborted)
                throw new InvalidOperationException(
                    $"TMDB failed {MaxConsecutiveFailures} requests in a row, so the run stopped. Titles saved so far are kept; run again later.");

            var last = candidates[^1];
            afterVotes = last.ImdbVotes ?? 0;
            afterId = last.ImdbId;
        }
    }

    private async Task<HashSet<string>> LoadLanguagesAsync(CancellationToken ct)
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);
        await using var cmd = dataSource.CreateCommand("SELECT code FROM catalog.language");
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) codes.Add(r.GetString(0));
        return codes;
    }

    /// <summary>
    /// Matches a page in parallel. Stops early (without throwing) once too many transient failures
    /// happen in a row; candidates that were never tried keep a null outcome.
    /// </summary>
    private static async Task<(MatchResult?[] Outcomes, (int Consecutive, bool Aborted) Tripped)> MatchPageAsync(
        ITitleMatcher matcher, List<Candidate> candidates, int concurrency, int consecutiveFailed, CancellationToken ct)
    {
        var outcomes = new MatchResult?[candidates.Count];
        var consecutive = consecutiveFailed;
        var aborted = false;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

        try
        {
            await Parallel.ForEachAsync(
                Enumerable.Range(0, candidates.Count),
                new ParallelOptions { MaxDegreeOfParallelism = concurrency, CancellationToken = cts.Token },
                async (i, token) =>
                {
                    var result = await matcher.MatchAsync(candidates[i], token);
                    outcomes[i] = result;

                    if (result is MatchResult.Failed)
                    {
                        if (Interlocked.Increment(ref consecutive) >= MaxConsecutiveFailures)
                        {
                            aborted = true;
                            await cts.CancelAsync();
                        }
                    }
                    else
                    {
                        Interlocked.Exchange(ref consecutive, 0);
                    }
                });
        }
        catch (OperationCanceledException) when (aborted && !ct.IsCancellationRequested)
        {
            // The circuit breaker tripped; the page's finished results are still saved.
        }

        return (outcomes, (consecutive, aborted));
    }

    private async Task<(List<Title> Titles, List<MatchFailure> Failures, int Matched, int NotFound, int Errors,
        Dictionary<(Kind, int), IReadOnlyList<AgeRatingKey>> AgeRatings,
        Dictionary<(Kind, int), TitleEnrichment> Enrichment)> SortOutcomesAsync(
        List<Candidate> candidates, MatchResult?[] outcomes, HashSet<string> languages, Guid runId, CancellationToken ct)
    {
        var titles = new List<Title>();
        var failures = new List<MatchFailure>();
        int matched = 0, notFound = 0, errors = 0;
        var seen = new Dictionary<(Kind, int), string>();
        var toCheck = new List<Title>();
        var ageRatings = new Dictionary<(Kind, int), IReadOnlyList<AgeRatingKey>>();
        var enrichment = new Dictionary<(Kind, int), TitleEnrichment>();

        for (var i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            switch (outcomes[i])
            {
                case MatchResult.NotFound nf:
                    notFound++;
                    failures.Add(new MatchFailure(c.ImdbId, nf.Reason));
                    break;

                case MatchResult.Failed f:
                    // Not recorded: the title stays in the queue and is tried again on the next run.
                    errors++;
                    logger.LogWarning("TMDB lookup failed for {ImdbId}: {Error}", c.ImdbId, f.Error);
                    break;

                case MatchResult.Matched m:
                    matched++;
                    Title title;
                    try
                    {
                        title = CatalogRowMapper.Map(c, m, time);
                        title.CreatedByRunId = runId;
                    }
                    catch (ArgumentException ex)
                    {
                        failures.Add(new MatchFailure(c.ImdbId, ex.Message));
                        break;
                    }

                    if (!languages.Contains(title.OriginalLanguage))
                    {
                        failures.Add(new MatchFailure(c.ImdbId, $"Original language '{title.OriginalLanguage}' is not in catalog.language."));
                        break;
                    }

                    if (seen.TryGetValue((title.Kind, title.TmdbId), out var other))
                    {
                        failures.Add(new MatchFailure(c.ImdbId, $"TMDB {title.Kind} {title.TmdbId} was already matched to {other} in this run."));
                        break;
                    }

                    seen[(title.Kind, title.TmdbId)] = c.ImdbId;
                    ageRatings[(title.Kind, title.TmdbId)] = m.Details.AgeRatings;
                    enrichment[(title.Kind, title.TmdbId)] = m.Details.Enrichment;
                    toCheck.Add(title);
                    break;
            }
        }

        var existing = await writer.FindExistingAsync(toCheck, ct);
        foreach (var title in toCheck)
        {
            if (existing.TryGetValue((title.Kind, title.TmdbId), out var owner))
                failures.Add(new MatchFailure(title.ImdbId, $"TMDB {title.Kind} {title.TmdbId} already belongs to {owner}."));
            else
                titles.Add(title);
        }

        return (titles, failures, matched, notFound, errors, ageRatings, enrichment);
    }
}
