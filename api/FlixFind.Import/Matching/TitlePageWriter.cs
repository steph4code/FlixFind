using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FlixFind.Import.Matching;

/// <summary>A candidate that could not become a catalog title, and why. Remembered so it isn't retried at once.</summary>
public sealed record MatchFailure(string ImdbId, string Error);

/// <summary>Saves a page of matched titles and the failures found with them, and finds titles already in the catalog.</summary>
public sealed class TitlePageWriter(
    IServiceScopeFactory scopes, NpgsqlDataSource dataSource, TimeProvider time, ILogger<TitlePageWriter> logger)
{
    private const string DuplicateSql = """
        SELECT t.kind, t.tmdb_id, t.imdb_id
        FROM catalog.title t
        JOIN unnest(@kinds::text[], @ids::int[]) AS p(kind, tmdb_id)
          ON t.kind = p.kind AND t.tmdb_id = p.tmdb_id
        """;

    public async Task<Dictionary<(Kind, int), string>> FindExistingAsync(List<Title> titles, CancellationToken ct)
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
    public async Task<int> SavePageAsync(List<Title> titles, List<MatchFailure> failures, CancellationToken ct)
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
        var rejected = new List<MatchFailure>(failures);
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
                rejected.Add(new MatchFailure(title.ImdbId, $"The database rejected this title: {(ex.InnerException ?? ex).Message}"));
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

    private async Task<int> UpsertFailuresAsync(FlixFindDbContext db, List<MatchFailure> failures, CancellationToken ct)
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
