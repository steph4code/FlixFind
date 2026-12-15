using System.Net;
using FlixFind.Data.Entities;
using FlixFind.Import.Matching;
using FlixFind.Import.Tmdb;
using FlixFind.Import;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tests.Tmdb;

public sealed class TmdbFindMatcherTests
{
    private const string FindPath = "/3/find/tt0000001";

    private static TmdbTestHost Host(Dictionary<string, string> routes, int maxRetries = 2) =>
        new(FakeTmdbHandler.Routes(routes), maxRetries);

    [Fact]
    public async Task Finds_a_tv_series_in_the_expected_list()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(tvIds: [66732]),
            ["/3/tv/66732"] = Samples.StrangerThings,
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        var matched = Assert.IsType<MatchResult.Matched>(result);
        Assert.False(matched.CrossList);
        Assert.Equal(Kind.Tv, matched.Details.Kind);
        Assert.Equal(66732, matched.Details.TmdbId);
        Assert.Equal(new DateOnly(2016, 7, 15), matched.Details.ReleaseDate);
        Assert.Equal(["US"], matched.Details.OriginCountries);
        Assert.Equal(5, matched.Details.SeasonCount);
    }

    [Fact]
    public async Task Sends_the_bearer_token_and_asks_for_the_imdb_source()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(movieIds: [496243]),
            ["/3/movie/496243"] = Samples.Parasite,
        });

        await host.Matcher.MatchAsync(Samples.Candidate(type: "movie"), default);

        var first = host.Handler.Seen[0];
        Assert.Equal("Bearer", first.Headers.Authorization?.Scheme);
        Assert.Equal(TmdbTestHost.Token, first.Headers.Authorization?.Parameter);
        Assert.Contains("external_source=imdb_id", first.RequestUri!.Query);
    }

    [Fact]
    public async Task Never_logs_the_token()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(movieIds: [496243]),
            ["/3/movie/496243"] = Samples.Parasite,
        });

        await host.Matcher.MatchAsync(Samples.Candidate(type: "movie"), default);

        Assert.NotEmpty(host.Logs.Entries);
        Assert.DoesNotContain(host.Logs.Entries, e => e.Message.Contains(TmdbTestHost.Token));
    }

    [Fact]
    public async Task Movie_found_in_the_tv_list_is_a_cross_list_match()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(tvIds: [66732]),
            ["/3/tv/66732"] = Samples.StrangerThings,
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(type: "movie"), default);

        var matched = Assert.IsType<MatchResult.Matched>(result);
        Assert.True(matched.CrossList);
        Assert.Equal(Kind.Tv, matched.Details.Kind);
    }

    [Fact]
    public async Task Tv_series_found_in_the_movie_list_is_a_cross_list_match()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(movieIds: [496243]),
            ["/3/movie/496243"] = Samples.Parasite,
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(type: "tvSeries"), default);

        var matched = Assert.IsType<MatchResult.Matched>(result);
        Assert.True(matched.CrossList);
        Assert.Equal(Kind.Movie, matched.Details.Kind);
    }

    [Fact]
    public async Task Several_results_use_the_first_and_log_a_warning()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(tvIds: [66732, 99]),
            ["/3/tv/66732"] = Samples.StrangerThings,
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        Assert.Equal(66732, Assert.IsType<MatchResult.Matched>(result).Details.TmdbId);
        Assert.Contains(host.Logs.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("tt0000001"));
    }

    [Fact]
    public async Task Both_lists_empty_is_not_found()
    {
        using var host = Host(new() { [FindPath] = Samples.Find() });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        Assert.IsType<MatchResult.NotFound>(result);
    }

    [Fact]
    public async Task Unreleased_movie_is_not_found()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(movieIds: [1]),
            ["/3/movie/1"] = """{"id":1,"title":"Soon","original_language":"en","status":"Post Production","origin_country":["US"],"release_date":""}""",
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(type: "movie"), default);

        var miss = Assert.IsType<MatchResult.NotFound>(result);
        Assert.Contains("not released", miss.Reason);
    }

    [Fact]
    public async Task Title_without_an_origin_country_is_not_found()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(tvIds: [5]),
            ["/3/tv/5"] = """{"id":5,"name":"Nowhere","original_language":"en","status":"Ended","origin_country":[]}""",
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        var miss = Assert.IsType<MatchResult.NotFound>(result);
        Assert.Contains("origin country", miss.Reason);
    }

    [Fact]
    public async Task Movie_origin_country_falls_back_to_production_countries()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(movieIds: [2]),
            ["/3/movie/2"] = """{"id":2,"title":"Film","original_language":"fr","status":"Released","release_date":"2020-01-01","production_countries":[{"iso_3166_1":"FR"},{"iso_3166_1":"BE"}]}""",
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(type: "movie"), default);

        Assert.Equal(["FR", "BE"], Assert.IsType<MatchResult.Matched>(result).Details.OriginCountries);
    }

    [Fact]
    public async Task Detail_endpoint_404_is_not_found()
    {
        using var host = Host(new() { [FindPath] = Samples.Find(tvIds: [66732]) });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        Assert.IsType<MatchResult.NotFound>(result);
    }

    [Fact]
    public async Task Empty_dates_read_as_null()
    {
        using var host = Host(new()
        {
            [FindPath] = Samples.Find(tvIds: [5]),
            ["/3/tv/5"] = """{"id":5,"name":"Show","original_language":"en","status":"Returning Series","origin_country":["US"],"first_air_date":"","last_air_date":""}""",
        });

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        var d = Assert.IsType<MatchResult.Matched>(result).Details;
        Assert.Null(d.ReleaseDate);
        Assert.Null(d.LastAirDate);
    }

    [Fact]
    public async Task Server_errors_after_retries_are_a_failure_not_a_miss()
    {
        var handler = new FakeTmdbHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var host = new TmdbTestHost(handler, maxRetries: 2);

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        Assert.IsType<MatchResult.Failed>(result);
        Assert.Equal(3, handler.Requests); // the first try plus two retries
    }

    [Fact]
    public async Task A_429_is_retried_and_can_then_succeed()
    {
        var calls = 0;
        var handler = new FakeTmdbHandler(req =>
        {
            if (req.RequestUri!.AbsolutePath == FindPath)
                return Interlocked.Increment(ref calls) == 1
                    ? new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                    : FakeTmdbHandler.Json(Samples.Find());
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });
        using var host = new TmdbTestHost(handler);

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        Assert.IsType<MatchResult.NotFound>(result);
        Assert.Equal(2, handler.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Rejected_token_throws_and_is_not_retried(HttpStatusCode status)
    {
        var handler = new FakeTmdbHandler(_ => new HttpResponseMessage(status));
        using var host = new TmdbTestHost(handler);

        await Assert.ThrowsAsync<TmdbUnauthorizedException>(() => host.Matcher.MatchAsync(Samples.Candidate(), default));
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    public async Task Rate_limiter_makes_requests_wait_instead_of_failing()
    {
        using var limiter = new TmdbRateLimiter(requestsPerSecond: 2);
        var started = DateTime.UtcNow;

        for (var i = 0; i < 4; i++)
            await limiter.WaitAsync(default);

        // Two tokens are ready at once; the other two arrive after the next refill.
        Assert.True(DateTime.UtcNow - started >= TimeSpan.FromMilliseconds(900));
    }

    [Fact]
    public void Missing_token_fails_options_validation()
    {
        var config = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddOptions<CatalogImportOptions>();
        services.AddTmdb(config);
        using var provider = services.BuildServiceProvider();

        var ex = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<TmdbOptions>>().Value);

        Assert.Contains("Tmdb:ReadAccessToken", ex.Message);
    }

    [Fact]
    public async Task Client_reads_languages_and_countries()
    {
        using var host = Host(new()
        {
            ["/3/configuration/languages"] = """[{"iso_639_1":"ko","english_name":"Korean","name":"한국어"}]""",
            ["/3/configuration/countries"] = """[{"iso_3166_1":"KR","english_name":"South Korea","native_name":"South Korea"}]""",
        });

        var languages = await host.Client.GetLanguagesAsync(default);
        var countries = await host.Client.GetCountriesAsync(default);

        Assert.Equal("ko", Assert.Single(languages).Code);
        Assert.Equal("KR", Assert.Single(countries).Code);
    }
}
