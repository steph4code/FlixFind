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
}
