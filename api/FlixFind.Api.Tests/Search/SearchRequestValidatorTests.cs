using FlixFind.Api.Search;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Tests.Search;

public sealed class SearchRequestValidatorTests
{
    private readonly SearchOptions _options = new();
    private readonly SearchVocabulary _vocabulary = TestSearchVocabulary.Create();

    private SearchRequestValidator Validator() => new(Options.Create(_options));

    [Fact]
    public void A_good_request_is_trimmed_and_resolved()
    {
        var result = Validator().Validate(new SearchRequest("  slow burn  ", "kr", null, YoungestViewer: "7-9"), _vocabulary);

        Assert.Null(result.Errors);
        Assert.Equal(new ValidatedSearch("slow burn", 1, "KR", 7), result.Value);
    }

    [Fact]
    public void Notes_are_trimmed_and_blank_notes_become_null()
    {
        Assert.Equal("dystopian", Validator().Validate(new SearchRequest("a", null, null, Notes: "  dystopian "), _vocabulary).Value!.Notes);
        Assert.Null(Validator().Validate(new SearchRequest("a", null, null, Notes: "   "), _vocabulary).Value!.Notes);
    }

    [Fact]
    public void Notes_over_the_limit_are_refused()
    {
        var result = Validator().Validate(new SearchRequest("a", null, null, Notes: new string('a', _options.MaxQueryLength + 1)), _vocabulary);

        Assert.Contains("notes", result.Errors!.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_text_is_refused(string? text)
    {
        var result = Validator().Validate(new SearchRequest(text, null, null), _vocabulary);

        Assert.Equal(["Say what you are looking for."], result.Errors!["text"]);
    }

    [Fact]
    public void Text_over_the_limit_is_refused()
    {
        var result = Validator().Validate(new SearchRequest(new string('a', _options.MaxQueryLength + 1), null, null), _vocabulary);

        Assert.Equal([$"Use at most {_options.MaxQueryLength} characters."], result.Errors!["text"]);
    }

    [Fact]
    public void A_page_below_one_is_refused()
    {
        var result = Validator().Validate(new SearchRequest("anything", null, 0), _vocabulary);

        Assert.Equal(["The page must be 1 or more."], result.Errors!["page"]);
    }

    [Fact]
    public void An_unknown_country_is_refused()
    {
        var result = Validator().Validate(new SearchRequest("anything", "zz", null), _vocabulary);

        Assert.Equal(["Not a known country code: zz."], result.Errors!["country"]);
    }

    [Fact]
    public void An_unknown_age_band_is_refused()
    {
        var result = Validator().Validate(new SearchRequest("anything", null, null, YoungestViewer: "toddler"), _vocabulary);

        Assert.Equal(["Not a known age band: toddler."], result.Errors!["youngestViewer"]);
    }

    [Fact]
    public void A_min_episode_count_that_is_not_offered_is_refused()
    {
        var result = Validator().Validate(new SearchRequest("anything", null, null, MinEpisodes: 7), _vocabulary);

        Assert.Equal(["Pick one of: 6, 10, 20."], result.Errors!["minEpisodes"]);
    }

    [Fact]
    public void Every_problem_is_reported_at_once()
    {
        var result = Validator().Validate(new SearchRequest("", "zz", 0), _vocabulary);

        Assert.Equal(["country", "page", "text"], result.Errors!.Keys.Order(StringComparer.Ordinal));
    }
}
