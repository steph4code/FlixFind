using FlixFind.Import.Pipeline;
using Npgsql;

namespace FlixFind.Import.Tmdb;

/// <summary>
/// Copies TMDB's language and country lists into the catalog. catalog.title points at catalog.language,
/// so this runs before any title is saved. country.region is assigned by hand and is never touched.
/// </summary>
public sealed class SeedReferenceDataStep(TmdbClient client, NpgsqlDataSource dataSource) : IImportStep
{
    private const string LanguageSql = """
        INSERT INTO catalog.language (code, english_name)
        SELECT * FROM unnest(@codes::text[], @names::text[])
        ON CONFLICT (code) DO UPDATE SET english_name = EXCLUDED.english_name
        WHERE catalog.language.english_name IS DISTINCT FROM EXCLUDED.english_name
        """;

    private const string CountrySql = """
        INSERT INTO catalog.country (code, name)
        SELECT * FROM unnest(@codes::char(2)[], @names::text[])
        ON CONFLICT (code) DO UPDATE SET name = EXCLUDED.name
        WHERE catalog.country.name IS DISTINCT FROM EXCLUDED.name
        """;

    public string Name => "Seed languages and countries";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var languages = (await client.GetLanguagesAsync(ct))
            .Where(l => !string.IsNullOrWhiteSpace(l.Code))
            .DistinctBy(l => l.Code)
            .ToList();
        var countries = (await client.GetCountriesAsync(ct))
            .Where(c => c.Code is { Length: 2 })
            .DistinctBy(c => c.Code)
            .ToList();

        // An empty list means TMDB sent nothing useful; don't pretend the reference data is fresh.
        if (languages.Count == 0 || countries.Count == 0)
            throw new InvalidOperationException("TMDB returned no languages or no countries.");

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await Upsert(conn, LanguageSql,
            languages.Select(l => l.Code).ToArray(),
            languages.Select(l => First(l.EnglishName, l.Name, l.Code)).ToArray(), ct);
        await Upsert(conn, CountrySql,
            countries.Select(c => c.Code).ToArray(),
            countries.Select(c => First(c.EnglishName, c.NativeName, c.Code)).ToArray(), ct);

        ctx.Stats.LanguagesSeeded = languages.Count;
        ctx.Stats.CountriesSeeded = countries.Count;
    }

    private static string First(params string?[] values) =>
        values.First(v => !string.IsNullOrWhiteSpace(v))!;

    private static async Task Upsert(NpgsqlConnection conn, string sql, string[] codes, string[] names, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("codes", codes);
        cmd.Parameters.AddWithValue("names", names);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
