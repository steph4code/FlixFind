using FlixFind.Import.Pipeline;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace FlixFind.Import.Tmdb;

/// <summary>
/// Adds every rating TMDB lists for movies and tv to catalog.age_rating, so a rating is known before a title carries it.
/// Ratings the migration seeded are left alone, so a hand-set min_age is never overwritten. A new rating gets the age its
/// text implies ("12", "16+") or null, and the run logs those nulls so someone can decide them.
/// Runs after the reference-data step, because age_rating points at catalog.country.
/// </summary>
public sealed class SeedAgeRatingsStep(TmdbClient client, NpgsqlDataSource dataSource, ILogger<SeedAgeRatingsStep> logger) : IImportStep
{
    private const string InsertSql = """
        INSERT INTO catalog.age_rating (country, rating, min_age)
        SELECT u.country, u.rating, u.min_age::smallint
        FROM unnest(@countries::char(2)[], @ratings::text[], @ages::int[]) AS u(country, rating, min_age)
        JOIN catalog.country c ON c.code = u.country
        ON CONFLICT (country, rating) DO NOTHING
        """;

    private const string UnmappedSql = """
        SELECT country, rating FROM catalog.age_rating WHERE min_age IS NULL ORDER BY country, rating
        """;

    public string Name => "Seed age ratings";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var listed = new List<AgeRatingKey>();
        foreach (var kind in new[] { "movie", "tv" })
        {
            foreach (var (country, certifications) in await client.GetCertificationsAsync(kind, ct))
                listed.AddRange(certifications.Select(c => new AgeRatingKey(country, c.Certification ?? "")));
        }

        var ratings = AgeRatingRules.Clean(listed);
        // An empty answer means TMDB sent nothing useful; don't pretend the list is fresh.
        if (ratings.Count == 0)
            throw new InvalidOperationException("TMDB returned no age ratings.");

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using (var insert = new NpgsqlCommand(InsertSql, conn))
        {
            insert.Parameters.AddWithValue("countries", ratings.Select(r => r.Country).ToArray());
            insert.Parameters.AddWithValue("ratings", ratings.Select(r => r.Rating).ToArray());
            insert.Parameters.AddWithValue("ages", ratings.Select(r => AgeRatingRules.MinAgeFor(r.Rating) is { } a ? (int?)a : null).ToArray());
            ctx.Stats.AgeRatingsAdded = await insert.ExecuteNonQueryAsync(ct);
        }

        var unmapped = new List<string>();
        await using (var cmd = new NpgsqlCommand(UnmappedSql, conn))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct)) unmapped.Add($"{r.GetString(0).Trim()} {r.GetString(1)}");
        }

        ctx.Stats.AgeRatingsWithoutAge = unmapped.Count;
        if (unmapped.Count > 0)
            logger.LogInformation("{Count} age ratings have no minimum age yet: {Ratings}", unmapped.Count, string.Join(", ", unmapped));
    }
}
