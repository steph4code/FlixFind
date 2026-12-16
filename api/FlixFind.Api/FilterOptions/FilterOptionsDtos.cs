namespace FlixFind.Api.FilterOptions;

/// <summary>An age range a viewer can fall into, such as 7 to 9.</summary>
/// <param name="Slug">Stable code such as "7-9". Key translations and saved choices on this.</param>
/// <param name="MinAge">Youngest age in the band.</param>
/// <param name="MaxAge">Oldest age in the band, or null when the band has no upper limit.</param>
public sealed record AgeBandDto(string Slug, int MinAge, int? MaxAge);

/// <summary>A content warning a person can leave out, such as "graphic_violence".</summary>
/// <param name="Slug">Stable code. Key translations and saved choices on this.</param>
/// <param name="Label">English display name; clients may translate the slug instead.</param>
public sealed record ContentWarningDto(string Slug, string Label);

/// <summary>Everything the "Your filters" form offers as choices. Choices a person can leave unset ("Any") are not listed.</summary>
/// <param name="AgeBands">Age bands for the youngest viewer, youngest first.</param>
/// <param name="MinRatings">Lowest IMDb rating choices (out of 10), lowest first.</param>
/// <param name="MinVotes">Fewest-ratings choices (the number of IMDb votes a title needs), lowest first.</param>
/// <param name="MinEpisodes">Shortest-series choices (episode counts), lowest first.</param>
/// <param name="ContentWarnings">Content warnings a person can leave out, in display order.</param>
public sealed record FilterOptionsDto(
    AgeBandDto[] AgeBands,
    int[] MinRatings,
    int[] MinVotes,
    int[] MinEpisodes,
    ContentWarningDto[] ContentWarnings);
