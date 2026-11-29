using System.Diagnostics;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;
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
    ILogger<MatchNewTitlesStep> logger) : IImportStep
{
    /// <summary>Consecutive transient failures after which the run stops: TMDB is probably down.</summary>
    internal const int MaxConsecutiveFailures = 50;

    private const string QueueSql = """
        SELECT c.imdb_id, c.title_type, c.primary_title, c.original_title, c.start_year, c.end_year,
               c.runtime_minutes, c.imdb_rating, c.imdb_votes, c.season_count, c.episode_count
        FROM staging.candidate c
        WHERE NOT EXISTS (SELECT 1 FROM catalog.title t WHERE t.imdb_id = c.imdb_id)
          AND NOT EXISTS (SELECT 1 FROM catalog.tmdb_match_failure f
                          WHERE f.imdb_id = c.imdb_id AND f.attempted_at > @cutoff)
          AND (c.imdb_votes < @afterVotes OR (c.imdb_votes = @afterVotes AND c.imdb_id > @afterId))
        ORDER BY c.imdb_votes DESC, c.imdb_id
        LIMIT @n
        """;

    private const string DuplicateSql = """
        SELECT t.kind, t.tmdb_id, t.imdb_id
        FROM catalog.title t
        JOIN unnest(@kinds::text[], @ids::int[]) AS p(kind, tmdb_id)
          ON t.kind = p.kind AND t.tmdb_id = p.tmdb_id
        """;

    public string Name => "Match new titles";

    private sealed record Failure(string ImdbId, string Error);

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
            if (ctx.Limit is { } limit)
            {
                var remaining = limit - ctx.Stats.Matched;
                if (remaining <= 0) break;
                size = (int)Math.Min(size, remaining);
            }

            var candidates = await ReadQueueAsync(afterVotes, afterId, size, ct);
            if (candidates.Count == 0) break;
            page++;
            var started = Stopwatch.GetTimestamp();

            var (outcomes, tripped) = await MatchPageAsync(matcher, candidates, opts.MaxConcurrency, consecutiveFailed, ct);
            consecutiveFailed = tripped.Consecutive;

            var (titles, failures, matched, notFound, errors) = await SortOutcomesAsync(candidates, outcomes, languages, ctx.RunId, ct);
            var inserted = await SavePageAsync(titles, failures, ct);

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

    private async Task<List<Candidate>> ReadQueueAsync(int afterVotes, string afterId, int size, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand(QueueSql);
        cmd.Parameters.AddWithValue("cutoff", time.GetUtcNow().AddDays(-options.Value.RetryDays));
        cmd.Parameters.AddWithValue("afterVotes", afterVotes);
        cmd.Parameters.AddWithValue("afterId", afterId);
        cmd.Parameters.AddWithValue("n", size);

        var list = new List<Candidate>(size);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new Candidate(
                r.GetString(0), r.GetString(1), r.GetString(2),
                r.IsDBNull(3) ? null : r.GetString(3),
                r.IsDBNull(4) ? null : r.GetInt32(4),
                r.IsDBNull(5) ? null : r.GetInt32(5),
                r.IsDBNull(6) ? null : r.GetInt32(6),
                r.IsDBNull(7) ? null : r.GetDecimal(7),
                r.IsDBNull(8) ? null : r.GetInt32(8),
                r.IsDBNull(9) ? null : r.GetInt32(9),
                r.IsDBNull(10) ? null : r.GetInt32(10)));
        }

        return list;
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

    private async Task<(List<Title> Titles, List<Failure> Failures, int Matched, int NotFound, int Errors)> SortOutcomesAsync(
        List<Candidate> candidates, MatchResult?[] outcomes, HashSet<string> languages, Guid runId, CancellationToken ct)
    {
        var titles = new List<Title>();
        var failures = new List<Failure>();
        int matched = 0, notFound = 0, errors = 0;
        var seen = new Dictionary<(Kind, int), string>();
        var toCheck = new List<Title>();

        for (var i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            switch (outcomes[i])
            {
                case MatchResult.NotFound nf:
                    notFound++;
                    failures.Add(new Failure(c.ImdbId, nf.Reason));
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
                        failures.Add(new Failure(c.ImdbId, ex.Message));
                        break;
                    }

                    if (!languages.Contains(title.OriginalLanguage))
                    {
                        failures.Add(new Failure(c.ImdbId, $"Original language '{title.OriginalLanguage}' is not in catalog.language."));
                        break;
                    }

                    if (seen.TryGetValue((title.Kind, title.TmdbId), out var other))
                    {
                        failures.Add(new Failure(c.ImdbId, $"TMDB {title.Kind} {title.TmdbId} was already matched to {other} in this run."));
                        break;
                    }

                    seen[(title.Kind, title.TmdbId)] = c.ImdbId;
                    toCheck.Add(title);
                    break;
            }
        }

        var existing = await FindExistingAsync(toCheck, ct);
        foreach (var title in toCheck)
        {
            if (existing.TryGetValue((title.Kind, title.TmdbId), out var owner))
                failures.Add(new Failure(title.ImdbId, $"TMDB {title.Kind} {title.TmdbId} already belongs to {owner}."));
            else
                titles.Add(title);
        }

        return (titles, failures, matched, notFound, errors);
    }

    private async Task<Dictionary<(Kind, int), string>> FindExistingAsync(List<Title> titles, CancellationToken ct)
    {
        var found = new Dictionary<(Kind, int), string>();
        if (titles.Count == 0) return found;

        await using var cmd = dataSource.CreateCommand(DuplicateSql);
        cmd.Parameters.AddWithValue("kinds", titles.Select(t => KindName(t.Kind)).ToArray());
        cmd.Parameters.AddWithValue("ids", titles.Select(t => t.TmdbId).ToArray());
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            found[(r.GetString(0) == "movie" ? Kind.Movie : Kind.Tv, r.GetInt32(1))] = r.GetString(2);
        return found;
    }

    private static string KindName(Kind kind) => kind == Kind.Movie ? "movie" : "tv";

    /// <summary>Saves titles and failure rows in one transaction; if a title is rejected, redoes the page row by row.</summary>
    private async Task<int> SavePageAsync(List<Title> titles, List<Failure> failures, CancellationToken ct)
    {
        if (titles.Count == 0 && failures.Count == 0) return 0;

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            db.Titles.AddRange(titles);
            await db.SaveChangesAsync(ct);
            await ClearFailuresAsync(db, titles.Select(t => t.ImdbId).ToArray(), ct);
            await UpsertFailuresAsync(db, failures, ct);
            await tx.CommitAsync(ct);
            return titles.Count;
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Saving a page failed; retrying its {Count} titles one by one.", titles.Count);
        }

        var saved = 0;
        var rejected = new List<Failure>(failures);
        foreach (var title in titles)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
                db.Titles.Add(Clone(title));
                await db.SaveChangesAsync(ct);
                await ClearFailuresAsync(db, [title.ImdbId], ct);
                saved++;
            }
            catch (DbUpdateException ex)
            {
                rejected.Add(new Failure(title.ImdbId, $"The database rejected this title: {(ex.InnerException ?? ex).Message}"));
            }
        }

        await using var failScope = scopes.CreateAsyncScope();
        await UpsertFailuresAsync(failScope.ServiceProvider.GetRequiredService<FlixFindDbContext>(), rejected, ct);
        return saved;
    }

    /// <summary>A fresh copy, so the row isn't still tracked by the context that just failed.</summary>
    private static Title Clone(Title t) => new()
    {
        Kind = t.Kind, TmdbId = t.TmdbId, ImdbId = t.ImdbId, DisplayTitle = t.DisplayTitle,
        OriginalTitle = t.OriginalTitle, OriginalLanguage = t.OriginalLanguage, OriginCountries = t.OriginCountries,
        Overview = t.Overview, Status = t.Status, IsLimitedSeries = t.IsLimitedSeries, ReleaseDate = t.ReleaseDate,
        LastAirDate = t.LastAirDate, RuntimeMinutes = t.RuntimeMinutes, SeasonCount = t.SeasonCount,
        EpisodeCount = t.EpisodeCount, PosterPath = t.PosterPath, BackdropPath = t.BackdropPath,
        ImdbRating = t.ImdbRating, ImdbVotes = t.ImdbVotes, IsActive = t.IsActive,
        CreatedAt = t.CreatedAt, UpdatedAt = t.UpdatedAt, CreatedByRunId = t.CreatedByRunId,
    };

    private static Task<int> ClearFailuresAsync(FlixFindDbContext db, string[] imdbIds, CancellationToken ct) =>
        imdbIds.Length == 0
            ? Task.FromResult(0)
            : db.Database.ExecuteSqlAsync($"DELETE FROM catalog.tmdb_match_failure WHERE imdb_id = ANY({imdbIds})", ct);

    private async Task<int> UpsertFailuresAsync(FlixFindDbContext db, List<Failure> failures, CancellationToken ct)
    {
        if (failures.Count == 0) return 0;
        var ids = failures.Select(f => f.ImdbId).ToArray();
        var errors = failures.Select(f => f.Error).ToArray();
        var at = time.GetUtcNow();
        return await db.Database.ExecuteSqlAsync($"""
            INSERT INTO catalog.tmdb_match_failure (imdb_id, attempted_at, error)
            SELECT u.id, {at}, u.err FROM unnest({ids}::text[], {errors}::text[]) AS u(id, err)
            ON CONFLICT (imdb_id) DO UPDATE SET attempted_at = EXCLUDED.attempted_at, error = EXCLUDED.error
            """, ct);
    }
}
