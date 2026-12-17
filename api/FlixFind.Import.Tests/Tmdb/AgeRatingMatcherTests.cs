using FlixFind.Import.Matching;
using FlixFind.Import.Tmdb;

namespace FlixFind.Import.Tests.Tmdb;

public sealed class AgeRatingMatcherTests
{
    private const string FindPath = "/3/find/tt0000001";

    private static TmdbTestHost Host(Dictionary<string, string> routes) => new(FakeTmdbHandler.Routes(routes));

    [Theory]
    [InlineData("12", 12)]
    [InlineData("16+", 16)]
    [InlineData(" 7 ", 7)]
    [InlineData("0", 0)]
    [InlineData("TV-14", null)]
    [InlineData("NR", null)]
    [InlineData("R15+", null)]
    [InlineData("99", null)]
    [InlineData("", null)]
    public void A_number_in_the_rating_is_the_minimum_age(string rating, int? expected) =>
        Assert.Equal((short?)expected, AgeRatingRules.MinAgeFor(rating));

    [Fact]
    public void Cleaning_trims_dedupes_and_drops_blank_or_malformed_entries()
    {
        var cleaned = AgeRatingRules.Clean([
            new("us", " PG-13 "), new("US", "PG-13"), new("GB", ""), new("", "R"), new("USA", "R"), new("DE", "12"),
        ]);

        Assert.Equal([new AgeRatingKey("US", "PG-13"), new AgeRatingKey("DE", "12")], cleaned);
    }

    [Fact]
    public async Task A_movie_asks_for_release_dates_and_keeps_one_rating_per_country()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(movieIds: [496243]),
            ["/3/movie/496243"] = """
                {"id":496243,"title":"Parasite","original_title":"Parasite","original_language":"ko","status":"Released",
                 "origin_country":["KR"],
                 "release_dates":{"results":[
                   {"iso_3166_1":"US","release_dates":[
                     {"certification":"PG-13","type":4},{"certification":"R","type":3},{"certification":"","type":1}]},
                   {"iso_3166_1":"GB","release_dates":[{"certification":"15","type":5}]},
                   {"iso_3166_1":"DE","release_dates":[{"certification":"","type":3}]},
                   {"iso_3166_1":"KR","release_dates":[]}]}}
                """,
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(type: "movie"), default);

        var matched = Assert.IsType<MatchResult.Matched>(result);
        Assert.Equal([new AgeRatingKey("US", "R"), new AgeRatingKey("GB", "15")], matched.Details.AgeRatings);
        Assert.Contains(host.Handler.Seen, r => r.RequestUri!.Query.Contains("append_to_response=release_dates"));
    }

    [Fact]
    public async Task A_tv_show_asks_for_content_ratings()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(tvIds: [66732]),
            ["/3/tv/66732"] = """
                {"id":66732,"name":"Stranger Things","original_name":"Stranger Things","original_language":"en",
                 "status":"Ended","origin_country":["US"],
                 "content_ratings":{"results":[
                   {"iso_3166_1":"US","rating":"TV-14"},{"iso_3166_1":"GB","rating":"15"},{"iso_3166_1":"DE","rating":""}]}}
                """,
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        var matched = Assert.IsType<MatchResult.Matched>(result);
        Assert.Equal([new AgeRatingKey("US", "TV-14"), new AgeRatingKey("GB", "15")], matched.Details.AgeRatings);
        Assert.Contains(host.Handler.Seen, r => r.RequestUri!.Query.Contains("append_to_response=content_ratings"));
    }

    [Fact]
    public async Task A_title_with_no_ratings_still_matches()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(tvIds: [66732]),
            ["/3/tv/66732"] = Samples.StrangerThings,
        });

        var matched = Assert.IsType<MatchResult.Matched>(await host.Matcher.MatchAsync(Samples.Candidate(), default));

        Assert.Empty(matched.Details.AgeRatings);
    }
}
