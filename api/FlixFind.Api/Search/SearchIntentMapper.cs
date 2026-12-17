using System.Text.Json;
using FlixFind.Data.Entities;

namespace FlixFind.Api.Search;

/// <summary>
/// Turns the model's JSON into a <see cref="SearchIntent"/>, checked against the vocabulary: unknown slugs are dropped,
/// numbers are clamped, lists are de-duplicated and capped. An answer that is not a JSON object becomes a fallback
/// intent. Never touches the database. Logs slugs, never the person's text.
/// </summary>
public sealed class SearchIntentMapper(ILogger<SearchIntentMapper> logger, TimeProvider time)
{
    public const int MinYear = 1888;
    public const int YearsAhead = 5;
    public const int MaxRuntime = 600;
    public const int MaxSeasonCount = 100;
    public const double MinRating = 1;
    public const double MaxRating = 10;

    public const int MaxPerList = 5;
    public const int MaxNames = 10;
    public const int MaxReferenceTitles = 3;
    public const int MaxNameLength = 200;
    public const int MaxSearchTextLength = 500;

    public SearchIntent Map(string json, SearchVocabulary vocab, string rawText)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            logger.LogWarning("Search intent answer is not valid JSON: {Message}", ex.Message);
            return SearchIntent.Fallback(rawText);
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                logger.LogWarning("Search intent answer is not a JSON object");
                return SearchIntent.Fallback(rawText);
            }

            var issues = new List<string>();
            var c = vocab.Classification;

            var originCountries = ReadList(root, SearchIntentFields.OriginCountries, s => Str(vocab.FindCountry(s)), MaxPerList, issues);
            var excludeCountries = ReadList(root, SearchIntentFields.ExcludeOriginCountries, s => Str(vocab.FindCountry(s)), MaxPerList, issues);
            RemoveOverlap(originCountries, excludeCountries, SearchIntentFields.OriginCountries, issues);

            var includeGenres = ReadList(root, SearchIntentFields.IncludeGenres, s => Id(c.FindGenre(s)), MaxPerList, issues);
            var excludeGenres = ReadList(root, SearchIntentFields.ExcludeGenres, s => Id(c.FindGenre(s)), MaxPerList, issues);
            RemoveOverlap(includeGenres, excludeGenres, SearchIntentFields.IncludeGenres, issues);

            var includeTags = ReadList(root, SearchIntentFields.IncludeTags, s => Id(c.FindTag(s)), MaxPerList, issues);
            var excludeTags = ReadList(root, SearchIntentFields.ExcludeTags, s => Id(c.FindTag(s)), MaxPerList, issues);
            RemoveOverlap(includeTags, excludeTags, SearchIntentFields.IncludeTags, issues);

            var (yearMin, yearMax) = ReadYears(root, issues);

            var intent = new SearchIntent
            {
                Kind = ReadKind(root, issues),
                OriginCountries = originCountries,
                ExcludeOriginCountries = excludeCountries,
                OriginRegions = ReadList(root, SearchIntentFields.OriginRegions, s => Str(vocab.FindRegion(s)), MaxPerList, issues),
                OriginalLanguages = ReadList(root, SearchIntentFields.OriginalLanguages, s => Str(vocab.FindLanguage(s)), MaxPerList, issues),
                YearMin = yearMin,
                YearMax = yearMax,
                MaxRuntimeMinutes = Clamp(ReadPositiveInt(root, SearchIntentFields.MaxRuntimeMinutes), 1, MaxRuntime),
                MaxSeasons = Clamp(ReadPositiveInt(root, SearchIntentFields.MaxSeasons), 1, MaxSeasonCount),
                SeriesFinished = ReadSeriesFinished(root, issues),
                FormatIds = ReadSingleChoice(root, vocab, 0, issues),
                AudienceIds = ReadSingleChoice(root, vocab, 1, issues),
                BasedOnIds = ReadSingleChoice(root, vocab, 2, issues),
                ProtagonistAgeIds = ReadSingleChoice(root, vocab, 3, issues),
                EndingIds = ReadSingleChoice(root, vocab, 4, issues),
                TimePeriodIds = ReadSingleChoice(root, vocab, 5, issues),
                IncludeGenreIds = includeGenres,
                ExcludeGenreIds = excludeGenres,
                IncludeTagIds = includeTags,
                ExcludeTagIds = excludeTags,
                ExcludeContentWarningIds = ReadList(root, SearchIntentFields.ExcludeContentWarnings, s => Id(c.FindWarning(s)), MaxPerList, issues),
                People = ReadNames(root, SearchIntentFields.People),
                Events = ReadNames(root, SearchIntentFields.Events),
                Places = ReadNames(root, SearchIntentFields.Places),
                Subjects = ReadNames(root, SearchIntentFields.Subjects),
                Credits = ReadNames(root, SearchIntentFields.Credits),
                StreamingServiceIds = ReadList(root, SearchIntentFields.StreamingServices, s => Id(vocab.FindService(s)), MaxPerList, issues),
                MinImdbRating = ReadRating(root),
                Sort = ReadSort(root, issues),
                ReferenceTitles = ReadReferenceTitles(root),
                SearchText = ReadSearchText(root),
            };

            foreach (var issue in issues)
                logger.LogWarning("Search intent: {Issue}", issue);

            return intent;
        }
    }

    private static (bool, short) Id(short? id) => id is { } v ? (true, v) : (false, (short)0);

    private static (bool, string) Str(string? value) => value is null ? (false, "") : (true, value);

    /// <summary>Unknown values and repeats are dropped; the rest is capped.</summary>
    private static List<T> ReadList<T>(
        JsonElement root, string field, Func<string, (bool Found, T Value)> resolve, int cap, List<string> issues)
    {
        var result = new List<T>();
        foreach (var slug in ReadStrings(root, field))
        {
            var (found, value) = resolve(slug);
            if (!found)
            {
                issues.Add($"{field}: unknown value '{slug}' dropped");
                continue;
            }

            if (result.Contains(value)) continue;

            if (result.Count >= cap)
            {
                issues.Add($"{field}: more than {cap} entries, '{slug}' dropped");
                continue;
            }

            result.Add(value);
        }

        return result;
    }

    /// <summary>One value in both the include and the exclude list is a contradiction. Exclude wins: showing something the person rejected is worse than missing something.</summary>
    private static void RemoveOverlap<T>(List<T> include, List<T> exclude, string field, List<string> issues)
    {
        var removed = include.RemoveAll(exclude.Contains);
        if (removed > 0) issues.Add($"{field}: {removed} value(s) were also excluded, kept as excluded");
    }

    /// <summary>The single-choice fields in <see cref="SearchIntentFields.SingleChoice"/> order.</summary>
    private static List<short> ReadSingleChoice(JsonElement root, SearchVocabulary vocab, int index, List<string> issues)
    {
        var (classification, intent) = SearchIntentFields.SingleChoice[index];
        return ReadList(root, intent, s => Id(vocab.Classification.FindSingleChoice(classification, s)), MaxPerList, issues);
    }

    private (int? Min, int? Max) ReadYears(JsonElement root, List<string> issues)
    {
        var maxYear = time.GetUtcNow().Year + YearsAhead;
        var min = Clamp(ReadPositiveInt(root, SearchIntentFields.YearMin), MinYear, maxYear);
        var max = Clamp(ReadPositiveInt(root, SearchIntentFields.YearMax), MinYear, maxYear);
        if (min > max)
        {
            issues.Add("year_min is after year_max, swapped");
            (min, max) = (max, min);
        }

        return (min, max);
    }

    private static double? ReadRating(JsonElement root)
    {
        var value = ReadNumber(root, SearchIntentFields.MinImdbRating);
        if (value is null or <= 0) return null;
        return Math.Round(Math.Clamp(value.Value, MinRating, MaxRating), 1);
    }

    private static Kind? ReadKind(JsonElement root, List<string> issues)
    {
        var kind = ReadString(root, SearchIntentFields.Kind)?.Trim().ToLowerInvariant();
        switch (kind)
        {
            case null or "" or SearchIntentFields.NotMentioned: return null;
            case "movie": return Kind.Movie;
            case "tv": return Kind.Tv;
            default:
                issues.Add($"kind: unknown value '{kind}' dropped");
                return null;
        }
    }

    private static SearchSort? ReadSort(JsonElement root, List<string> issues)
    {
        var sort = ReadString(root, SearchIntentFields.Sort)?.Trim().ToLowerInvariant();
        switch (sort)
        {
            case null or "" or SearchIntentFields.NotMentioned: return null;
            case "relevance": return SearchSort.Relevance;
            case "rating": return SearchSort.Rating;
            case "newest": return SearchSort.Newest;
            case "popular": return SearchSort.Popular;
            default:
                issues.Add($"sort: unknown value '{sort}' dropped");
                return null;
        }
    }

    private List<ReferenceTitle> ReadReferenceTitles(JsonElement root)
    {
        var result = new List<ReferenceTitle>();
        if (!root.TryGetProperty(SearchIntentFields.ReferenceTitles, out var array) || array.ValueKind != JsonValueKind.Array)
            return result;

        var maxYear = time.GetUtcNow().Year + YearsAhead;
        foreach (var item in array.EnumerateArray())
        {
            var title = ReadString(item, SearchIntentFields.Title)?.Trim();
            if (string.IsNullOrEmpty(title) || title.Length > MaxNameLength) continue;

            // A wrong year would hide the right title, so an impossible year is dropped, not clamped.
            // 0 means no year was given.
            var year = ReadPositiveInt(item, SearchIntentFields.Year);
            if (year is < MinYear || year > maxYear) year = null;

            var reference = new ReferenceTitle(title, year);
            if (result.Any(r => string.Equals(r.Title, title, StringComparison.OrdinalIgnoreCase) && r.Year == year)) continue;

            result.Add(reference);
            if (result.Count == MaxReferenceTitles) break;
        }

        return result;
    }

    private static string? ReadSearchText(JsonElement root)
    {
        var text = ReadString(root, SearchIntentFields.SearchText)?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        return text.Length > MaxSearchTextLength ? text[..MaxSearchTextLength].TrimEnd() : text;
    }

    private static List<string> ReadNames(JsonElement root, string field) =>
        ReadStrings(root, field).Where(s => s.Length <= MaxNameLength).Take(MaxNames).ToList();

    private static int? Clamp(int? value, int min, int max) => value is null ? null : Math.Clamp(value.Value, min, max);

    private static string? ReadString(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static double? ReadNumber(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetDouble(out var number)
        && double.IsFinite(number)
            ? number
            : null;

    private static int? ReadInt(JsonElement element, string name)
    {
        var number = ReadNumber(element, name);
        return number is null ? null : (int)Math.Clamp(Math.Round(number.Value), int.MinValue, int.MaxValue);
    }

    /// <summary>A whole number where 0 (or less) means "not mentioned".</summary>
    private static int? ReadPositiveInt(JsonElement element, string name) =>
        ReadInt(element, name) is > 0 and var value ? value : null;

    /// <summary>"finished" is true, "ongoing" is false, anything else (including a plain true or false from an older answer) is read as a person would mean it.</summary>
    private static bool? ReadSeriesFinished(JsonElement root, List<string> issues)
    {
        if (root.TryGetProperty(SearchIntentFields.SeriesFinished, out var raw) && raw.ValueKind is JsonValueKind.True or JsonValueKind.False)
            return raw.GetBoolean();

        var value = ReadString(root, SearchIntentFields.SeriesFinished)?.Trim().ToLowerInvariant();
        switch (value)
        {
            case null or "" or SearchIntentFields.NotMentioned: return null;
            case "finished": return true;
            case "ongoing": return false;
            default:
                issues.Add($"series_finished: unknown value '{value}' dropped");
                return null;
        }
    }

    private static IEnumerable<string> ReadStrings(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var array) || array.ValueKind != JsonValueKind.Array)
            return [];

        return array.EnumerateArray()
            .Where(e => e.ValueKind == JsonValueKind.String)
            .Select(e => e.GetString()!.Trim())
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }
}
