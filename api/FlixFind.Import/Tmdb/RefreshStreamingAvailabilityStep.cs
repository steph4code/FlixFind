using FlixFind.Import.Pipeline;
using Npgsql;

namespace FlixFind.Import.Tmdb;

/// <summary>
/// Fills avail.streaming_service.country_codes and logo_path from TMDB's watch-provider lists. The services
/// themselves are curated by hand; this only records where each one streams. A service counts as offered in a
/// country when any of its TMDB provider ids is listed there for movies or tv. Needs catalog.country, so it
/// runs after the reference-data step. Streaming data comes from JustWatch through TMDB.
/// </summary>
public sealed class RefreshStreamingAvailabilityStep(TmdbClient client, NpgsqlDataSource dataSource) : IImportStep
{
    private static readonly string[] Kinds = ["movie", "tv"];

    private const string UpdateSql = """
        UPDATE avail.streaming_service
        SET country_codes = @countries,
            logo_path = COALESCE(@logo, logo_path)
        WHERE service_id = @id
          AND (country_codes IS DISTINCT FROM @countries OR logo_path IS DISTINCT FROM COALESCE(@logo, logo_path))
        """;

    public string Name => "Refresh streaming availability";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);

        var services = await LoadServicesAsync(conn, ct);
        var countries = await LoadCountryCodesAsync(conn, ct);
        if (services.Count == 0 || countries.Count == 0)
            throw new InvalidOperationException("No streaming services or no countries to refresh. Run the reference-data step first.");

        var providerToService = new Dictionary<int, short>();
        foreach (var s in services)
            foreach (var providerId in s.ProviderIds)
                providerToService[providerId] = s.Id;

        var countriesByService = services.ToDictionary(s => s.Id, _ => new SortedSet<string>(StringComparer.Ordinal));
        var logoByService = new Dictionary<short, string>();
        var listed = 0;

        foreach (var country in countries)
        {
            foreach (var kind in Kinds)
            {
                foreach (var provider in await client.GetWatchProvidersAsync(kind, country, ct))
                {
                    if (!providerToService.TryGetValue(provider.ProviderId, out var serviceId)) continue;
                    countriesByService[serviceId].Add(country);
                    // Any listed provider's logo will do; the first one seen is kept.
                    if (!string.IsNullOrWhiteSpace(provider.LogoPath)) logoByService.TryAdd(serviceId, provider.LogoPath);
                }
            }
            listed++;
        }

        // Nothing matched anywhere means the provider ids or TMDB's answer are off; don't wipe the table to say so.
        if (countriesByService.Values.All(c => c.Count == 0))
            throw new InvalidOperationException($"TMDB listed none of our streaming services in any of {listed} countries.");

        foreach (var s in services)
        {
            await using var cmd = new NpgsqlCommand(UpdateSql, conn);
            cmd.Parameters.AddWithValue("id", s.Id);
            cmd.Parameters.AddWithValue("countries", countriesByService[s.Id].ToArray());
            cmd.Parameters.AddWithValue("logo", (object?)logoByService.GetValueOrDefault(s.Id) ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        ctx.Stats.ServicesRefreshed = services.Count;
    }

    private static async Task<List<(short Id, int[] ProviderIds)>> LoadServicesAsync(NpgsqlConnection conn, CancellationToken ct)
    {
        var list = new List<(short, int[])>();
        await using var cmd = new NpgsqlCommand("SELECT service_id, tmdb_provider_ids FROM avail.streaming_service", conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add((reader.GetInt16(0), reader.GetFieldValue<int[]>(1)));
        return list;
    }

    private static async Task<List<string>> LoadCountryCodesAsync(NpgsqlConnection conn, CancellationToken ct)
    {
        var list = new List<string>();
        await using var cmd = new NpgsqlCommand("SELECT code FROM catalog.country ORDER BY code", conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(reader.GetString(0).Trim());
        return list;
    }
}
