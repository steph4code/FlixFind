using FlixFind.Ai.Classification;

namespace FlixFind.Api.Search;

/// <summary>The property names of the model's JSON answer, shared by the schema writer and the mapper.</summary>
public static class SearchIntentFields
{
    public const string Kind = "kind";
    public const string OriginCountries = "origin_countries";
    public const string ExcludeOriginCountries = "exclude_origin_countries";
    public const string OriginRegions = "origin_regions";
    public const string OriginalLanguages = "original_languages";
    public const string YearMin = "year_min";
    public const string YearMax = "year_max";
    public const string MaxRuntimeMinutes = "max_runtime_minutes";
    public const string MaxSeasons = "max_seasons";
    public const string SeriesFinished = "series_finished";
    public const string Formats = "formats";
    public const string Audiences = "audiences";
    public const string BasedOn = "based_on";
    public const string ProtagonistAges = "protagonist_ages";
    public const string Endings = "endings";
    public const string TimePeriods = "time_periods";
    public const string IncludeGenres = "include_genres";
    public const string ExcludeGenres = "exclude_genres";
    public const string IncludeTags = "include_tags";
    public const string ExcludeTags = "exclude_tags";
    public const string ExcludeContentWarnings = "exclude_content_warnings";
    public const string People = "people";
    public const string Events = "events";
    public const string Places = "places";
    public const string Subjects = "subjects";
    public const string Credits = "credits";
    public const string StreamingServices = "streaming_services";
    public const string MinImdbRating = "min_imdb_rating";
    public const string Sort = "sort";
    public const string ReferenceTitles = "reference_titles";
    public const string SearchText = "search_text";

    public const string Title = "title";
    public const string Year = "year";

    // The schema has no nullable fields: unions with null made the compiled grammar too large for the API. "Not
    // mentioned" is a value instead (0, "", or the first enum value) and the mapper turns it back into null.

    /// <summary>"Not mentioned" for <see cref="Kind"/> and <see cref="Sort"/>.</summary>
    public const string NotMentioned = "any";

    /// <summary>Allowed values of <see cref="Kind"/>.</summary>
    public static readonly string[] KindValues = [NotMentioned, "movie", "tv"];

    /// <summary>Allowed values of <see cref="Sort"/>.</summary>
    public static readonly string[] SortValues = [NotMentioned, "relevance", "rating", "newest", "popular"];

    /// <summary>Allowed values of <see cref="SeriesFinished"/>.</summary>
    public static readonly string[] SeriesFinishedValues = [NotMentioned, "finished", "ongoing"];

    /// <summary>Each single-choice classification field and the list field that holds it in the search intent, in schema order.</summary>
    public static readonly (string Classification, string Intent)[] SingleChoice =
    [
        (ClassificationFields.Format, Formats),
        (ClassificationFields.Audience, Audiences),
        (ClassificationFields.BasedOn, BasedOn),
        (ClassificationFields.ProtagonistAge, ProtagonistAges),
        (ClassificationFields.Ending, Endings),
        (ClassificationFields.TimePeriod, TimePeriods),
    ];

    /// <summary>Every property of the answer, in schema order. All of them are required.</summary>
    public static readonly string[] All =
    [
        Kind, OriginCountries, ExcludeOriginCountries, OriginRegions, OriginalLanguages,
        YearMin, YearMax, MaxRuntimeMinutes, MaxSeasons, SeriesFinished,
        Formats, Audiences, BasedOn, ProtagonistAges, Endings, TimePeriods,
        IncludeGenres, ExcludeGenres, IncludeTags, ExcludeTags, ExcludeContentWarnings,
        People, Events, Places, Subjects, Credits,
        StreamingServices, MinImdbRating, Sort, ReferenceTitles, SearchText,
    ];
}
