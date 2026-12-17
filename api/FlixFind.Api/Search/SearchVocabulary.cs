using FlixFind.Ai.Classification;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Search;

public sealed record CountryEntry(string Code, string Name);

public sealed record LanguageEntry(string Code, string Name);

public sealed record ServiceEntry(short Id, string Slug, string Name);

/// <summary>
/// Everything the search parser may pick from: the classification vocabulary plus countries, regions, languages and
/// streaming services. The prompt builder renders it and the mapper validates against it, so both always agree.
/// Every list is in a fixed order.
/// </summary>
public sealed class SearchVocabulary
{
    private readonly Dictionary<string, string> _countries;
    private readonly Dictionary<string, string> _regions;
    private readonly Dictionary<string, string> _languages;
    private readonly Dictionary<string, short> _services;

    public SearchVocabulary(
        ClassificationVocabulary classification,
        IReadOnlyList<CountryEntry> countries,
        IReadOnlyList<string> regions,
        IReadOnlyList<LanguageEntry> languages,
        IReadOnlyList<ServiceEntry> services)
    {
        Classification = classification;
        Countries = countries;
        Regions = regions;
        Languages = languages;
        Services = services;

        _countries = countries.ToDictionary(c => c.Code, c => c.Code, StringComparer.OrdinalIgnoreCase);
        _regions = regions.ToDictionary(r => r, r => r, StringComparer.OrdinalIgnoreCase);
        _languages = languages.ToDictionary(l => l.Code, l => l.Code, StringComparer.OrdinalIgnoreCase);
        _services = services.ToDictionary(s => s.Slug, s => s.Id, StringComparer.OrdinalIgnoreCase);
    }

    public ClassificationVocabulary Classification { get; }
    public IReadOnlyList<CountryEntry> Countries { get; }
    public IReadOnlyList<string> Regions { get; }
    public IReadOnlyList<LanguageEntry> Languages { get; }
    public IReadOnlyList<ServiceEntry> Services { get; }

    /// <summary>The stored spelling of a country code, or null when there is no such country.</summary>
    public string? FindCountry(string? code) => Find(_countries, code);

    public string? FindRegion(string? name) => Find(_regions, name);

    public string? FindLanguage(string? code) => Find(_languages, code);

    public short? FindService(string? slug) =>
        slug is not null && _services.TryGetValue(slug.Trim(), out var id) ? id : null;

    private static string? Find(Dictionary<string, string> map, string? key) =>
        key is not null && map.TryGetValue(key.Trim(), out var value) ? value : null;
}

public interface ISearchVocabularyProvider
{
    Task<SearchVocabulary> GetAsync(CancellationToken ct);
}

/// <summary>Loads the <see cref="SearchVocabulary"/> and keeps it in memory, so a search never waits on the lookup tables.</summary>
public sealed class SearchVocabularyProvider(
    FlixFindDbContext db, IMemoryCache cache, IOptions<SearchOptions> options) : ISearchVocabularyProvider
{
    private const string CacheKey = "search:vocabulary";

    public async Task<SearchVocabulary> GetAsync(CancellationToken ct) =>
        (await cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(options.Value.VocabularyCacheMinutes);
            return await LoadAsync(ct);
        }))!;

    private async Task<SearchVocabulary> LoadAsync(CancellationToken ct)
    {
        var classification = await ClassificationVocabulary.LoadAsync(db, ct);

        var countries = await db.Countries.AsNoTracking().OrderBy(c => c.Code)
            .Select(c => new CountryEntry(c.Code, c.Name)).ToListAsync(ct);
        var regions = await db.Countries.AsNoTracking().Where(c => c.Region != null)
            .Select(c => c.Region!).Distinct().OrderBy(r => r).ToListAsync(ct);
        var languages = await db.Languages.AsNoTracking().OrderBy(l => l.Code)
            .Select(l => new LanguageEntry(l.Code, l.EnglishName)).ToListAsync(ct);
        var services = await db.StreamingServices.AsNoTracking().OrderBy(s => s.SortOrder).ThenBy(s => s.ServiceId)
            .Select(s => new ServiceEntry(s.ServiceId, s.Slug, s.Name)).ToListAsync(ct);

        return new SearchVocabulary(classification, countries, regions, languages, services);
    }
}
