using FlixFind.Api.Search;

namespace FlixFind.Api.Tests.Search;

public sealed class TasteScorerTests
{
    private static readonly float[] North = [0f, 1f];
    private static readonly float[] East = [1f, 0f];
    private static readonly float[] NorthEast = [1f, 1f];

    private static TasteProfile Profile(float[][]? liked = null, float[][]? disliked = null, float[][]? didNotFinish = null) =>
        new(liked ?? [], disliked ?? [], didNotFinish ?? []);

    [Fact]
    public void The_cosine_of_parallel_vectors_is_one_and_of_perpendicular_ones_zero()
    {
        Assert.Equal(1.0, TasteScorer.Cosine(NorthEast, [2f, 2f]), 6);
        Assert.Equal(0.0, TasteScorer.Cosine(East, North), 6);
    }

    [Fact]
    public void A_zero_vector_is_not_close_to_anything()
    {
        Assert.Equal(0.0, TasteScorer.Cosine([0f, 0f], East));
    }

    [Fact]
    public void With_no_likes_taste_is_off_and_scores_zero()
    {
        var profile = Profile(disliked: [East]);

        Assert.False(profile.IsActive);
        Assert.Equal(0.0, TasteScorer.Closeness(East, profile, 0.5, 0.25));
    }

    [Fact]
    public void The_nearest_liked_title_counts_not_the_average_of_them()
    {
        var profile = Profile(liked: [East, North]);

        Assert.Equal(1.0, TasteScorer.Closeness(East, profile, 0.5, 0.25), 6);
        Assert.Equal(1.0, TasteScorer.Closeness(North, profile, 0.5, 0.25), 6);
    }

    [Fact]
    public void A_dislike_and_a_did_not_finish_take_a_share_off()
    {
        var profile = Profile(liked: [East], disliked: [NorthEast], didNotFinish: [NorthEast]);
        var toNorthEast = TasteScorer.Cosine(East, NorthEast);

        var closeness = TasteScorer.Closeness(East, profile, 0.5, 0.25);

        Assert.Equal(1.0 - 0.5 * toNorthEast - 0.25 * toNorthEast, closeness, 6);
    }

    [Fact]
    public void No_others_means_no_similarity()
    {
        Assert.Equal(0.0, TasteScorer.NearestSimilarity(East, []));
    }

    [Fact]
    public void A_favorite_adds_a_bonus_on_top_of_being_liked()
    {
        var profile = new TasteProfile([East, North], [], [], [East]);

        Assert.Equal(1.0, TasteScorer.Closeness(East, profile, 0.5, 0.25), 6);
        Assert.Equal(1.5, TasteScorer.Closeness(East, profile, 0.5, 0.25, favoriteBonus: 0.5), 6);
        Assert.Equal(1.0, TasteScorer.Closeness(North, profile, 0.5, 0.25, favoriteBonus: 0.5), 6);   // liked, not a favorite
    }
}
