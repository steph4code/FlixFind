using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FlixFind.Import.Tmdb;

/// <summary>URLs and JSON only. Auth, rate limiting and retries live in the HttpClient's handlers.</summary>
public sealed class TmdbClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new TmdbDateConverter() },
    };

    public Task<TmdbFindResponse?> FindByImdbIdAsync(string imdbId, CancellationToken ct) =>
        GetAsync<TmdbFindResponse>($"find/{Uri.EscapeDataString(imdbId)}?external_source=imdb_id", ct);

    /// <summary>Null when TMDB has no movie with that id.</summary>
    public Task<TmdbMovie?> GetMovieAsync(int tmdbId, CancellationToken ct) =>
        GetAsync<TmdbMovie>($"movie/{tmdbId}?append_to_response=release_dates,credits,watch/providers", ct);

    /// <summary>Null when TMDB has no tv show with that id.</summary>
    public Task<TmdbTv?> GetTvAsync(int tmdbId, CancellationToken ct) =>
        GetAsync<TmdbTv>($"tv/{tmdbId}?append_to_response=content_ratings,credits,watch/providers", ct);

    public async Task<IReadOnlyList<TmdbLanguage>> GetLanguagesAsync(CancellationToken ct) =>
        await GetAsync<List<TmdbLanguage>>("configuration/languages", ct) ?? [];

    public async Task<IReadOnlyList<TmdbCountry>> GetCountriesAsync(CancellationToken ct) =>
        await GetAsync<List<TmdbCountry>>("configuration/countries", ct) ?? [];

    /// <summary>Every rating TMDB uses, by country. <paramref name="kind"/> is "movie" or "tv".</summary>
    public async Task<IReadOnlyDictionary<string, List<TmdbCertification>>> GetCertificationsAsync(string kind, CancellationToken ct) =>
        (await GetAsync<TmdbCertificationsResponse>($"certification/{kind}/list", ct))?.Certifications
        ?? new Dictionary<string, List<TmdbCertification>>();

    /// <summary>The streaming providers TMDB lists for one country. <paramref name="kind"/> is "movie" or "tv".</summary>
    public async Task<IReadOnlyList<TmdbWatchProvider>> GetWatchProvidersAsync(string kind, string region, CancellationToken ct) =>
        (await GetAsync<TmdbWatchProvidersResponse>(
            $"watch/providers/{kind}?watch_region={Uri.EscapeDataString(region)}", ct))?.Results ?? [];

    private async Task<T?> GetAsync<T>(string url, CancellationToken ct)
    {
        using var response = await http.GetAsync(url, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return default;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(Json, ct);
    }
}
