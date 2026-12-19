using FlixFind.Data.Entities;

namespace FlixFind.Api.Search;

/// <summary>What a person typed, and where they watch.</summary>
/// <param name="Text">What they are looking for, in their own words. Required, at most 300 characters.</param>
/// <param name="Country">ISO 3166-1 alpha-2 code of the country whose streaming services to use. Falls back to the signed-in person's home country.</param>
/// <param name="Page">1-based page number. Defaults to 1.</param>
/// <param name="Kind">Only shows ("tv") or only films ("movie"). Null means either. Wins over a kind found in the text.</param>
/// <param name="YoungestViewer">Slug of the youngest viewer's age band (for example "7-9"), from the filter options. Only titles rated for that age or younger are returned; titles with no rating are left out. Null means no kids are watching.</param>
/// <param name="MinEpisodes">Fewest episodes a series must have: one of the filter options' minimum-episode choices. Films are not affected. Null means no limit.</param>
/// <param name="Subtitles">"any" or "english" (English-language titles only) for this search. Null uses the person's saved choice.</param>
/// <param name="Notes">The part of <paramref name="Text"/> the person typed themselves, apart from the mood labels. The tags it names count for more than the moods. Null when they typed nothing.</param>
public sealed record SearchRequest(
    string? Text, string? Country, int? Page,
    Kind? Kind = null,
    string? YoungestViewer = null,
    int? MinEpisodes = null,
    Subtitles? Subtitles = null,
    string? Notes = null);

/// <summary>A title the person named as an example, as FlixFind understood it.</summary>
public sealed record ReferenceTitleDto(long TitleId, string Title, int? Year);

/// <summary>
/// What FlixFind understood the search text to mean, as slugs and codes the client can show as chips and translate.
/// Empty lists and null mean "not mentioned".
/// </summary>
public sealed record SearchIntentDto(
    Kind? Kind,
    string[] OriginCountries,
    string[] ExcludeOriginCountries,
    string[] OriginRegions,
    string[] OriginalLanguages,
    int? YearMin,
    int? YearMax,
    int? MaxRuntimeMinutes,
    int? MaxSeasons,
    bool? SeriesFinished,
    string[] Formats,
    string[] Audiences,
    string[] BasedOn,
    string[] ProtagonistAges,
    string[] Endings,
    string[] TimePeriods,
    string[] IncludeGenres,
    string[] ExcludeGenres,
    string[] IncludeTags,
    string[] ExcludeTags,
    string[] ExcludeContentWarnings,
    string[] People,
    string[] Events,
    string[] Places,
    string[] Subjects,
    string[] Credits,
    string[] StreamingServices,
    double? MinImdbRating,
    SearchSort? Sort,
    string? SearchText,
    bool IsFallback);

/// <summary>One title in the results.</summary>
/// <param name="Year">Release year, or null when unknown.</param>
/// <param name="Tagline">A short hook of under 15 words to make someone curious, or null when the title has none yet.</param>
/// <param name="OriginCountry">ISO 3166-1 alpha-2 code of the main country it comes from.</param>
/// <param name="ServiceSlugs">Slugs of the streaming services that carry it in the searched country. Empty when no country is known.</param>
/// <param name="Why">One sentence on why it fits what the person asked for or liked, or null when none was written (only searches explain their picks).</param>
public sealed record TitleCardDto(
    long TitleId,
    Kind Kind,
    string Title,
    int? Year,
    string? PosterPath,
    decimal? ImdbRating,
    int? ImdbVotes,
    string? Overview,
    string? Tagline,
    string OriginCountry,
    string[] ServiceSlugs,
    string? Why = null);

/// <summary>One page of search results.</summary>
/// <param name="Intent">What the search text was understood to mean.</param>
/// <param name="ReferenceTitles">The "like X" titles that were found. They never appear in the results.</param>
/// <param name="HasMore">True when another page follows.</param>
public sealed record SearchResponseDto(
    SearchIntentDto Intent,
    ReferenceTitleDto[] ReferenceTitles,
    TitleCardDto[] Titles,
    int Page,
    bool HasMore);
