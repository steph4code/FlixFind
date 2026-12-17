namespace FlixFind.Api.Search;

/// <summary>A title that shaped taste, named so it can be shown to the person and saved for debugging.</summary>
public sealed record TasteTitle(long TitleId, string Title);

/// <summary>
/// The embeddings of the titles a person reacted to, newest first within each group. Only the groups that shape search.
/// <paramref name="LikedTitles"/> names the titles of <paramref name="Liked"/>, in the same order.
/// </summary>
public sealed record TasteProfile(
    IReadOnlyList<float[]> Liked, IReadOnlyList<float[]> Disliked, IReadOnlyList<float[]> DidNotFinish,
    IReadOnlyList<float[]>? Favorites = null, IReadOnlyList<TasteTitle>? LikedTitles = null)
{
    /// <summary>The titles of <see cref="Liked"/>, or none when they were not named.</summary>
    public IReadOnlyList<TasteTitle> NamedLiked => LikedTitles ?? [];

    /// <summary>The titles they love most. These are also in <see cref="Liked"/>; here they earn a bonus on top.</summary>
    public IReadOnlyList<float[]> FavoriteTitles => Favorites ?? [];

    /// <summary>Taste only counts once the person has liked something; with no likes there is nothing to steer toward.</summary>
    public bool IsActive => Liked.Count > 0;
}

/// <summary>How close a title is to what a person likes, and far from what they do not. Pure maths, no database.</summary>
public static class TasteScorer
{
    /// <summary>
    /// The similarity to the nearest liked title, plus a share of the similarity to the nearest favorite, less a share of the similarity to the nearest disliked title and the
    /// nearest did-not-finish title. Higher means more to their taste. Zero when the person has liked nothing.
    /// </summary>
    public static double Closeness(float[] title, TasteProfile profile, double dislikePenalty, double didNotFinishPenalty, double favoriteBonus = 0)
    {
        if (!profile.IsActive) return 0;

        return NearestSimilarity(title, profile.Liked)
            + favoriteBonus * NearestSimilarity(title, profile.FavoriteTitles)
            - dislikePenalty * NearestSimilarity(title, profile.Disliked)
            - didNotFinishPenalty * NearestSimilarity(title, profile.DidNotFinish);
    }

    /// <summary>The highest cosine similarity between the title and any of the others; 0 when there are none.</summary>
    public static double NearestSimilarity(float[] title, IReadOnlyList<float[]> others)
    {
        if (others.Count == 0) return 0;

        var best = double.NegativeInfinity;
        foreach (var other in others) best = Math.Max(best, Cosine(title, other));
        return best;
    }

    public static double Cosine(float[] a, float[] b)
    {
        double dot = 0, normA = 0, normB = 0;
        var length = Math.Min(a.Length, b.Length);
        for (var i = 0; i < length; i++)
        {
            dot += (double)a[i] * b[i];
            normA += (double)a[i] * a[i];
            normB += (double)b[i] * b[i];
        }
        return normA <= 0 || normB <= 0 ? 0 : dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }
}
