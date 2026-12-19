using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Matching;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tmdb;

/// <summary>
/// Fetches cast, crew and where each title streams from TMDB for titles that are classified and embedded and haven't
/// been fetched yet, or not for <see cref="CatalogImportOptions.EnrichRefreshDays"/> days. New titles get the same data
/// when they are matched; this step fills in titles from before that and keeps streaming availability fresh. Calls only
/// TMDB: nothing here is sent to Anthropic or Voyage. A title that fails is left for the next run.
/// </summary>
public sealed class EnrichTitlesStep(
    TmdbClient client,
    IServiceScopeFactory scopes,
    TitleEnrichmentWriter writer,
    IOptions<CatalogImportOptions> options,
    TimeProvider time,
    ILogger<EnrichTitlesStep> logger) : IImportStep
{
    public string Name => "Enrich titles from TMDB";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var opts = options.Value;
        var cap = ctx.EnrichCount is { } count ? Math.Min(opts.EnrichMaxTitlesPerRun, count) : opts.EnrichMaxTitlesPerRun;
        var staleBefore = time.GetUtcNow().AddDays(-opts.EnrichRefreshDays);
        // Titles that failed this run stay due, so remember them or the same ones would come back every page.
        var failed = new HashSet<long>();
        var done = 0;

        while (done < cap)
        {
            ct.ThrowIfCancellationRequested();
            var take = Math.Min(opts.BatchSize, cap - done);

            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();

            var due = await db.Titles.AsNoTracking()
                .Where(t => t.IsActive && t.Embedding != null && (t.TmdbEnrichedAt == null || t.TmdbEnrichedAt < staleBefore))
                .Where(t => !failed.Contains(t.TitleId))
                .OrderBy(t => t.TmdbEnrichedAt != null).ThenBy(t => t.TmdbEnrichedAt).ThenByDescending(t => t.ImdbVotes ?? 0).ThenBy(t => t.TitleId)
                .Take(take)
                .Select(t => new { t.TitleId, t.Kind, t.TmdbId })
                .ToListAsync(ct);
            if (due.Count == 0) break;

            var results = new Dictionary<long, TitleEnrichment>();
            await Parallel.ForEachAsync(
                due, new ParallelOptions { MaxDegreeOfParallelism = options.Value.MaxConcurrency, CancellationToken = ct },
                async (title, token) =>
                {
                    var found = await FetchAsync(title.Kind, title.TmdbId, token);
                    lock (results)
                    {
                        if (found is null) failed.Add(title.TitleId);
                        else results[title.TitleId] = found;
                    }
                });

            if (results.Count > 0)
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                await writer.SaveAsync(db, results, ct);
                await tx.CommitAsync(ct);
            }

            done += due.Count;
            ctx.Stats.Enriched += results.Count;
            ctx.Stats.EnrichFailed += due.Count - results.Count;
            logger.LogInformation("Enriched {Count} of {Page} titles from TMDB", results.Count, due.Count);
        }
    }

    /// <summary>Null when TMDB no longer lists the title or the request failed; the title is tried again on the next run.</summary>
    private async Task<TitleEnrichment?> FetchAsync(Kind kind, int tmdbId, CancellationToken ct)
    {
        try
        {
            if (kind == Kind.Movie)
            {
                var m = await client.GetMovieAsync(tmdbId, ct);
                return m is null ? null : TmdbEnrichmentMapper.Map(m.Credits, null, m.WatchProviders);
            }

            var t = await client.GetTvAsync(tmdbId, ct);
            return t is null ? null : TmdbEnrichmentMapper.Map(t.Credits, t.CreatedBy, t.WatchProviders);
        }
        catch (Exception e) when (e is HttpRequestException or System.Text.Json.JsonException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning("TMDB {Kind} {TmdbId} could not be refreshed: {Message}", kind, tmdbId, e.Message);
            return null;
        }
    }
}
