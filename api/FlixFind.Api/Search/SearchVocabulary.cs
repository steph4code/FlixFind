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
    // Common spellings the model may write instead of a code or a stored name. Values are codes; one that is not in the
    // vocabulary is ignored.
    private static readonly Dictionary<string, string> CountryAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["UK"] = "GB", ["Great Britain"] = "GB", ["Britain"] = "GB", ["England"] = "GB",
        ["USA"] = "US", ["U.S."] = "US", ["U.S.A."] = "US", ["America"] = "US", ["United States of America"] = "US",
        ["Korea"] = "KR", ["Republic of Korea"] = "KR",
    };

    private static readonly Dictionary<string, string> LanguageAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Mandarin"] = "zh", ["Chinese (Mandarin)"] = "zh",
    };

    private readonly Dictionary<string, string> _countries;
    private readonly Dictionary<string, string> _countryNames;
    private readonly Dictionary<string, string> _languageNames;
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
        _countryNames = ByName(countries.Select(c => (c.Name, c.Code)));
        _languageNames = ByName(languages.Select(l => (l.Name, l.Code)));
        _regions = regions.ToDictionary(r => r, r => r, StringComparer.OrdinalIgnoreCase);
        _languages = languages.ToDictionary(l => l.Code, l => l.Code, StringComparer.OrdinalIgnoreCase);
        _services = services.ToDictionary(s => s.Slug, s => s.Id, StringComparer.OrdinalIgnoreCase);
    }

    public ClassificationVocabulary Classification { get; }
    public IReadOnlyList<CountryEntry> Countries { get; }
    public IReadOnlyList<string> Regions { get; }
    public IReadOnlyList<LanguageEntry> Languages { get; }
    public IReadOnlyList<ServiceEntry> Services { get; }

    /// <summary>
    /// The stored country code for what the model wrote: a code ("kr"), an English name ("South Korea") or a common
    /// spelling ("UK"). Null when there is no such country.
    /// </summary>
    public string? FindCountry(string? value) => FindCode(value, _countries, _countryNames, CountryAliases, _countries);

    public string? FindRegion(string? name) => Find(_regions, name);

    /// <summary>The stored language code for a code ("ko"), an English name ("Korean") or a common spelling. Null when there is no such language.</summary>
    public string? FindLanguage(string? value) => FindCode(value, _languages, _languageNames, LanguageAliases, _languages);

    public short? FindService(string? slug) =>
        slug is not null && _services.TryGetValue(slug.Trim(), out var id) ? id : null;

    private static string? FindCode(
        string? value, Dictionary<string, string> codes, Dictionary<string, string> names,
        Dictionary<string, string> aliases, Dictionary<string, string> stored)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var key = value.Trim();
        if (codes.TryGetValue(key, out var code)) return code;
        if (names.TryGetValue(key, out code)) return code;
        // An alias counts only when the code it points to exists.
        return aliases.TryGetValue(key, out var alias) && stored.TryGetValue(alias, out code) ? code : null;
    }

    /// <summary>Name to code. When two entries share a name the first (lowest code) wins.</summary>
    private static Dictionary<string, string> ByName(IEnumerable<(string Name, string Code)> entries)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, code) in entries.OrderBy(e => e.Code, StringComparer.Ordinal))
            map.TryAdd(name.Trim(), code);
        return map;
    }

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
