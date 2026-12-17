using FlixFind.Data.Entities;
using FlixFind.Import.Embedding;

namespace FlixFind.Import.Tests.Embedding;

public sealed class EmbeddingTextTests
{
    private static Title NewTitle(string? overview) => new()
    {
        ImdbId = "tt1", DisplayTitle = "T", OriginalTitle = "T", OriginalLanguage = "en", OriginCountries = ["US"],
        Status = "released", SearchOverview = overview,
    };

    [Fact]
    public void A_title_without_a_search_overview_has_nothing_to_embed()
    {
        Assert.Null(EmbeddingText.Build(NewTitle(null)));
        Assert.Null(EmbeddingText.Build(NewTitle("  ")));
    }

    [Fact]
    public void Parts_come_in_a_fixed_order_and_empty_ones_are_left_out()
    {
        var title = NewTitle("A family con their way into a rich home.");
        title.AboutPlaces = ["Seoul"];
        title.AboutSubjects = ["class divide", "inequality"];
        title.StoryElements = ["a flood"];

        Assert.Equal(
            "Overview: A family con their way into a rich home.\nSubjects: class divide, inequality\nPlaces: Seoul\nStory elements: a flood",
            EmbeddingText.Build(title));
    }

    [Fact]
    public void Line_breaks_in_free_text_are_collapsed()
    {
        Assert.Equal("Overview: One two", EmbeddingText.Build(NewTitle("One\ntwo")));
    }
}
