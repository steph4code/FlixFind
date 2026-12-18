namespace FlixFind.Api.FilterOptions;

/// <summary>
/// The threshold choices the filters offer. One place, so the options endpoint and the saving of a
/// person's defaults can never disagree about what is allowed.
/// </summary>
public static class FilterLimits
{
    /// <summary>Lowest IMDb rating choices (out of 10), lowest first.</summary>
    public static readonly int[] MinRatings = [.. Enumerable.Range(1, 9)];

    /// <summary>Fewest-votes choices, lowest first.</summary>
    public static readonly int[] MinVotes = [1_000, 10_000, 100_000];

    /// <summary>Shortest-series choices (episode counts), lowest first.</summary>
    public static readonly int[] MinEpisodes = [6, 10, 20];

    /// <summary>
    /// The youngest-viewer bands, the same everywhere. Each country's ratings map to a minimum age in catalog.age_rating,
    /// and title_age_rating links titles to those ratings, so a search can match a band against a viewer's country.
    /// </summary>
    public static readonly AgeBandDto[] AgeBands =
    [
        new("under-7", 0, 6),
        new("7-9", 7, 9),
        new("10-12", 10, 12),
        new("13-15", 13, 15),
        new("16-plus", 16, null),
    ];
}
