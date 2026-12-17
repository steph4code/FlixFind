namespace FlixFind.Api.Search;

/// <summary>A title in the taste pool, as far as choosing surprises is concerned.</summary>
public sealed record SurpriseCandidate(long TitleId, double Closeness, decimal? ImdbRating, int? ImdbVotes);

/// <summary>
/// "Surprise" picks: well-rated titles that fit the search but sit outside the person's usual taste. Pure maths, no database.
/// </summary>
public static class SurpriseSelector
{
    /// <summary>
    /// Up to <paramref name="slots"/> candidates whose taste closeness is at or below <paramref name="ceiling"/>,
    /// best quality first (IMDb rating, then votes, then id so ties are stable).
    /// </summary>
    public static IReadOnlyList<long> Pick(IEnumerable<SurpriseCandidate> candidates, double ceiling, int slots) =>
        slots <= 0
            ? []
            : [.. candidates
                .Where(c => c.Closeness <= ceiling)
                .OrderByDescending(c => c.ImdbRating ?? 0m)
                .ThenByDescending(c => c.ImdbVotes ?? 0)
                .ThenBy(c => c.TitleId)
                .Take(slots)
                .Select(c => c.TitleId)];

    /// <summary>
    /// Puts the surprises into the list at fixed places: the first at <paramref name="firstPosition"/> (1-based), each
    /// next one <paramref name="spacing"/> places later, or at the end if the list is too short. A surprise already in
    /// the regular list is not added twice.
    /// </summary>
    public static IReadOnlyList<long> Merge(IReadOnlyList<long> regular, IReadOnlyList<long> surprises, int firstPosition, int spacing)
    {
        var result = new List<long>(regular);
        var index = 0;
        foreach (var id in surprises.Distinct())
        {
            if (regular.Contains(id)) continue;
            var at = Math.Min(Math.Max(firstPosition - 1, 0) + index * Math.Max(spacing, 1), result.Count);
            result.Insert(at, id);
            index++;
        }
        return result;
    }
}
