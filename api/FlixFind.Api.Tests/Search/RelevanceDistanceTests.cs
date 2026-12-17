using FlixFind.Api.Search;
using Pgvector;

namespace FlixFind.Api.Tests.Search;

public sealed class RelevanceDistanceTests
{
    private static HalfVector Vector(float x) => new(new[] { (Half)x });

    [Fact]
    public void Nothing_to_measure_distance_to_gives_nothing()
    {
        Assert.Null(RelevanceDistance.Build(null, [], 0.5, 0.5));
    }

    [Fact]
    public void Text_alone_or_references_alone_give_a_score()
    {
        Assert.NotNull(RelevanceDistance.Build(Vector(1), [], 0.5, 0.5));
        Assert.NotNull(RelevanceDistance.Build(null, [Vector(1), Vector(2)], 0.5, 0.5));
    }

    [Fact]
    public void Text_and_references_together_need_a_weight_to_count()
    {
        Assert.NotNull(RelevanceDistance.Build(Vector(1), [Vector(2)], 0.5, 0.5));
        Assert.Null(RelevanceDistance.Build(Vector(1), [Vector(2)], 0, 0));
    }
}
