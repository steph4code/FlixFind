using FlixFind.Data.Entities;
using FlixFind.Import.Classification;

namespace FlixFind.Import.Tests.Classification;

public sealed class ClassificationUserMessageTests
{
    private static Title NewTitle(Kind kind = Kind.Movie) => new()
    {
        Kind = kind,
        TmdbId = 496243,
        ImdbId = "tt6751668",
        DisplayTitle = "Parasite",
        OriginalTitle = "기생충",
        OriginalLanguage = "ko",
        OriginCountries = ["KR"],
        Status = Title.Statuses.Released,
        ReleaseDate = new DateOnly(2019, 5, 30),
        Overview = "A poor family\ncons a rich one.",
    };

    [Fact]
    public void Includes_the_facts_and_keeps_the_overview_on_one_line()
    {
        var message = ClassificationUserMessage.Build(NewTitle(), [new("director", "Bong Joon Ho", null)]);

        Assert.StartsWith("<title_facts>\n", message);
        Assert.EndsWith("</title_facts>", message);
        Assert.Contains("IMDb id: tt6751668\n", message);
        Assert.Contains("TMDB id: 496243\n", message);
        Assert.Contains("Kind: movie\n", message);
        Assert.Contains("Original title: 기생충\n", message);
        Assert.Contains("Year: 2019\n", message);
        Assert.Contains("Origin countries: KR\n", message);
        Assert.Contains("Directors: Bong Joon Ho\n", message);
        Assert.Contains("TMDB overview: A poor family cons a rich one.\n", message);
    }

    [Fact]
    public void Leaves_out_empty_parts_and_tv_only_lines_for_movies()
    {
        var title = NewTitle();
        title.Overview = null;
        title.OriginalTitle = title.DisplayTitle;

        var message = ClassificationUserMessage.Build(title, []);

        Assert.DoesNotContain("Original title", message);
        Assert.DoesNotContain("TMDB overview", message);
        Assert.DoesNotContain("Directors", message);
        Assert.DoesNotContain("Cast", message);
        Assert.DoesNotContain("Seasons", message);
    }

    [Fact]
    public void Tv_shows_season_count_and_status_and_creators()
    {
        var title = NewTitle(Kind.Tv);
        title.SeasonCount = 3;
        title.Status = Title.Statuses.Ended;

        var message = ClassificationUserMessage.Build(title, [new("creator", "Baran bo Odar", null)]);

        Assert.Contains("Kind: tv\n", message);
        Assert.Contains("Seasons: 3\n", message);
        Assert.Contains("Status: ended\n", message);
        Assert.Contains("Creators: Baran bo Odar\n", message);
    }

    [Fact]
    public void Cast_is_the_first_five_by_billing_order()
    {
        var cast = Enumerable.Range(1, 8).Reverse().Select(i => new CreditName("cast", $"Actor {i}", (short)i)).ToList();

        var message = ClassificationUserMessage.Build(NewTitle(), cast);

        Assert.Contains("Cast: Actor 1, Actor 2, Actor 3, Actor 4, Actor 5\n", message);
    }
}
