using FlixFind.Api.Search;

namespace FlixFind.Api.Tests.Search;

public sealed class SurpriseSelectorTests
{
    private static SurpriseCandidate C(long id, double closeness, decimal? rating = 7m, int? votes = 1000) => new(id, closeness, rating, votes);

    [Fact]
    public void Only_titles_at_or_below_the_ceiling_are_surprises_best_quality_first()
    {
        var picked = SurpriseSelector.Pick(
            [C(1, 0.9, 9m), C(2, 0.2, 7m), C(3, 0.5, 8m), C(4, 0.1, 8m, 5000)], ceiling: 0.5, slots: 2);

        Assert.Equal([4L, 3L], picked);   // 4 and 3 tie on rating; more votes first
    }

    [Fact]
    public void Ties_on_rating_and_votes_fall_back_to_the_id()
    {
        Assert.Equal([2L, 5L], SurpriseSelector.Pick([C(5, 0), C(2, 0)], 0.5, 2));
    }

    [Fact]
    public void Unrated_titles_come_last()
    {
        Assert.Equal([2L, 1L], SurpriseSelector.Pick([C(1, 0, null, null), C(2, 0, 5m)], 0.5, 2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void No_slots_means_no_surprises(int slots) => Assert.Empty(SurpriseSelector.Pick([C(1, 0)], 0.5, slots));

    [Fact]
    public void Nothing_far_enough_from_taste_gives_no_surprises() => Assert.Empty(SurpriseSelector.Pick([C(1, 0.8)], 0.5, 2));

    [Fact]
    public void Merge_puts_surprises_at_the_third_and_sixth_places()
    {
        var merged = SurpriseSelector.Merge([1, 2, 3, 4, 5, 6], [100, 200], firstPosition: 3, spacing: 3);

        Assert.Equal([1L, 2, 100, 3, 4, 200, 5, 6], merged);
    }

    [Fact]
    public void Merge_puts_surprises_at_the_end_when_the_list_is_short()
    {
        Assert.Equal([1L, 100, 200], SurpriseSelector.Merge([1], [100, 200], 3, 3));
    }

    [Fact]
    public void Merge_never_repeats_a_title()
    {
        var merged = SurpriseSelector.Merge([1, 2, 3, 4], [3, 100, 100], 3, 3);

        Assert.Equal([1L, 2, 100, 3, 4], merged);
    }
}
