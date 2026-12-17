using FlixFind.Api.Titles;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class TitleServiceTests(PostgresFixture db) : IAsyncLifetime
{
    private const int FirstTmdbId = 9_300_000;
    private int _nextTmdbId = FirstTmdbId;

    public async Task InitializeAsync()
    {
        await Cleanup();
        foreach (var (code, name) in new[] { ("US", "United States"), ("FR", "France"), ("KR", "South Korea") })
            await db.ExecAsync($"INSERT INTO catalog.country (code, name) VALUES ('{code}', '{name}') ON CONFLICT DO NOTHING");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
    }

    public Task DisposeAsync() => Cleanup();

    private Task Cleanup() =>
        db.ExecAsync($"DELETE FROM catalog.title WHERE tmdb_id >= {FirstTmdbId} AND tmdb_id < {FirstTmdbId + 10_000}");

    private FlixFindDbContext NewContext() =>
        new(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);

    private async Task AddAsync(string name, int votes = 0, string country = "US", bool active = true, string? poster = "/p.jpg", string? original = null)
    {
        await using var ctx = NewContext();
        var tmdb = _nextTmdbId++;
        ctx.Titles.Add(new Title
        {
            Kind = Kind.Tv, TmdbId = tmdb, ImdbId = $"tt{tmdb}", DisplayTitle = name, OriginalTitle = original ?? name,
            OriginalLanguage = "en", OriginCountries = [country], Status = Title.Statuses.Ended, IsActive = active,
            ImdbVotes = votes, PosterPath = poster, ReleaseDate = new DateOnly(2019, 5, 1),
        });
        await ctx.SaveChangesAsync();
    }

    private static TitleService Service(FlixFindDbContext ctx, TitleOptions? options = null) =>
        new(ctx, new MemoryCache(new MemoryCacheOptions()), Options.Create(options ?? new TitleOptions()));

    private async Task<TitleSummaryDto[]> LookupAsync(string? text, int? limit = null)
    {
        await using var ctx = NewContext();
        var result = await TitleEndpoints.LookupTitles(Service(ctx), text, limit, CancellationToken.None);
        return Assert.IsType<Ok<TitleSummaryDto[]>>(result.Result).Value!;
    }

    [Fact]
    public async Task Lookup_matches_names_that_start_with_the_text_first_then_the_most_voted()
    {
        await AddAsync("Behind the Quokka", votes: 9000);
        await AddAsync("The Quokka", votes: 10);
        await AddAsync("Quokka Grylls", votes: 5);
        await AddAsync("Quokka Bureau", votes: 500);

        Assert.Equal(
            ["Quokka Bureau", "Quokka Grylls", "Behind the Quokka", "The Quokka"],
            (await LookupAsync("QUOKKA")).Select(t => t.Name));
    }

    [Fact]
    public async Task Lookup_finds_the_original_name_and_leaves_out_inactive_titles()
    {
        await AddAsync("Money Heist", original: "La casa de papel", country: "FR");
        await AddAsync("Money Gone", active: false);

        Assert.Equal(["Money Heist"], (await LookupAsync("casa de")).Select(t => t.Name));
        Assert.Equal(["Money Heist"], (await LookupAsync("money")).Select(t => t.Name));
    }

    [Fact]
    public async Task Lookup_returns_what_a_poster_row_needs()
    {
        await AddAsync("Parasite zzz", country: "KR");

        var hit = Assert.Single(await LookupAsync("parasite zzz"));

        Assert.Equal(new TitleSummaryDto(hit.TitleId, Kind.Tv, "Parasite zzz", 2019, "KR", "/p.jpg"), hit);
    }

    [Fact]
    public async Task Lookup_is_limited_and_needs_at_least_two_characters()
    {
        for (var i = 0; i < 12; i++) await AddAsync($"Zxq title {i}");

        Assert.Equal(5, (await LookupAsync("zxq")).Length);
        Assert.Equal(2, (await LookupAsync("zxq", 2)).Length);
        Assert.Equal(10, (await LookupAsync("zxq", 500)).Length);

        await using var ctx = NewContext();
        var result = await TitleEndpoints.LookupTitles(Service(ctx), "z", null, CancellationToken.None);
        Assert.Equal(["q"], Assert.IsType<ValidationProblem>(result.Result).ProblemDetails.Errors.Keys);
    }

    [Fact]
    public void Round_robin_takes_one_from_each_country_in_turn()
    {
        static TitleSummaryDto T(long id, string country) => new(id, Kind.Tv, $"T{id}", null, country, null);
        var pool = new[] { T(1, "US"), T(2, "US"), T(3, "KR"), T(4, "US"), T(5, "FR"), T(6, "KR") };

        Assert.Equal([1L, 3, 5, 2, 6], TitleService.RoundRobinByCountry(pool, 5).Select(t => t.TitleId));
        Assert.Equal(6, TitleService.RoundRobinByCountry(pool, 50).Length);
    }

    [Fact]
    public async Task Suggestions_are_well_known_titles_with_a_poster_from_different_countries()
    {
        await AddAsync("Famous US one", votes: 900_000_000, country: "US");
        await AddAsync("Famous US two", votes: 800_000_000, country: "US");
        await AddAsync("Famous KR", votes: 700_000_000, country: "KR");
        await AddAsync("Famous no poster", votes: 950_000_000, country: "FR", poster: null);
        await AddAsync("Famous inactive", votes: 960_000_000, country: "FR", active: false);

        await using var ctx = NewContext();
        var suggestions = await Service(ctx, new TitleOptions { SuggestionCount = 3 }).GetTasteSuggestionsAsync(CancellationToken.None);

        Assert.Equal(["Famous US one", "Famous KR", "Famous US two"], suggestions.Select(t => t.Name));
    }

    [Fact]
    public async Task Suggestions_stay_the_same_until_the_cache_expires()
    {
        await AddAsync("Cached favorite", votes: 990_000_000);
        await using var ctx = NewContext();
        var service = Service(ctx);
        var first = await service.GetTasteSuggestionsAsync(CancellationToken.None);

        await AddAsync("Newer favorite", votes: 999_000_000);

        Assert.Same(first, await service.GetTasteSuggestionsAsync(CancellationToken.None));
    }
}
