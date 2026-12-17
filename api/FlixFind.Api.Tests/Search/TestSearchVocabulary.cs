using FlixFind.Ai.Classification;
using FlixFind.Api.Search;

namespace FlixFind.Api.Tests.Search;

/// <summary>A small in-memory vocabulary, so search tests need no database. Ids are 1-based positions.</summary>
internal static class TestSearchVocabulary
{
    public static readonly string[] Countries = ["GB", "KR", "US"];
    public static readonly string[] Regions = ["Nordics", "Latin America"];
    public static readonly string[] Languages = ["en", "es", "ko"];
    public static readonly string[] Services = ["netflix", "prime-video"];
    public static readonly string[] Genres = ["thriller", "comedy", "drama"];
    public static readonly string[] Tags = ["vampires", "time_travel", "twist_ending"];
    public static readonly string[] Warnings = ["graphic_violence", "vomit"];

    public static readonly Dictionary<string, string[]> Single = new()
    {
        ["format"] = ["live_action", "animation"],
        ["audience"] = ["family", "adult"],
        ["based_on"] = ["original", "book"],
        ["protagonist_age"] = ["adult", "teen"],
        ["ending"] = ["happy", "bittersweet"],
        ["time_period"] = ["2000s", "2010s"],
    };

    public static short Id(string[] list, string slug) => (short)(Array.IndexOf(list, slug) + 1);

    public static SearchVocabulary Create(string[]? extraGenres = null)
    {
        var genres = extraGenres is null ? Genres : [.. Genres, .. extraGenres];
        var classification = new ClassificationVocabulary(
            Single.ToDictionary(
                kv => kv.Key,
                kv => (IReadOnlyList<VocabularyEntry>)kv.Value.Select((s, i) => new VocabularyEntry((short)(i + 1), s, $"{s} definition")).ToList()),
            genres.Select((s, i) => new VocabularyEntry((short)(i + 1), s, $"{s} definition")).ToList(),
            Warnings.Select((s, i) => new WarningEntry((short)(i + 1), s, $"{s} definition", $"{s} exclusions")).ToList(),
            [new TagCategoryEntry("themes", "Themes", "Themes")],
            Tags.Select((s, i) => new TagEntry((short)(i + 1), s, $"{s} definition", "themes")).ToList());

        return new SearchVocabulary(
            classification,
            Countries.Select(c => new CountryEntry(c, $"{c} name")).ToList(),
            Regions,
            Languages.Select(l => new LanguageEntry(l, $"{l} language")).ToList(),
            Services.Select((s, i) => new ServiceEntry((short)(i + 1), s, $"{s} name")).ToList());
    }
}
