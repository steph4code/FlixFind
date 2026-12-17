using FlixFind.Ai.Classification;
using FlixFind.Import.Classification;

namespace FlixFind.Import.Tests.Classification;

/// <summary>A small in-memory vocabulary, so mapper tests need no database.</summary>
internal static class TestVocabulary
{
    public static readonly string[] WarningSlugs = ["self_harm_or_suicide", "vomit"];

    private static readonly Dictionary<string, string[]> Single = new()
    {
        ["format"] = ["live_action", "animation"],
        ["audience"] = ["family", "adult"],
        ["based_on"] = ["original", "book"],
        ["protagonist_age"] = ["adult", "mixed"],
        ["ending"] = ["happy", "bittersweet"],
        ["time_period"] = ["2000s", "2010s"],
    };

    private static readonly string[] GenreSlugs = ["sci_fi", "mystery", "drama"];

    private static readonly (string Slug, string Category)[] TagSlugs =
    [
        ("time_travel", "story elements and tropes"),
        ("grief", "themes"),
        ("major_character_dies", ClassificationVocabulary.SpoilerCategorySlug),
        ("twist_ending", ClassificationVocabulary.SpoilerCategorySlug),
    ];

    // Ids are 1-based positions, so tests can compute the expected id from the slug.
    public static short Id(string field, string slug) => (short)(Array.IndexOf(Single[field], slug) + 1);
    public static short GenreId(string slug) => (short)(Array.IndexOf(GenreSlugs, slug) + 1);
    public static short TagId(string slug) => (short)(Array.FindIndex(TagSlugs, t => t.Slug == slug) + 1);
    public static short WarningId(string slug) => (short)(Array.IndexOf(WarningSlugs, slug) + 1);

    public static ClassificationVocabulary Create() => new(
        Single.ToDictionary(
            kv => kv.Key,
            kv => (IReadOnlyList<VocabularyEntry>)kv.Value.Select((s, i) => new VocabularyEntry((short)(i + 1), s, $"{s} definition")).ToList()),
        GenreSlugs.Select((s, i) => new VocabularyEntry((short)(i + 1), s, $"{s} definition")).ToList(),
        WarningSlugs.Select((s, i) => new WarningEntry((short)(i + 1), s, $"{s} definition", $"{s} exclusions")).ToList(),
        TagSlugs.Select(t => t.Category).Distinct().Select(c => new TagCategoryEntry(c, c, c)).ToList(),
        TagSlugs.Select((t, i) => new TagEntry((short)(i + 1), t.Slug, $"{t.Slug} definition", t.Category)).ToList());
}
