using System.Security.Claims;
using FlixFind.Api.Watchlist;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class WatchlistServiceTests(PostgresFixture db) : IAsyncLifetime
{
    private const int FirstTmdbId = 9_300_000;
    private int _nextTmdbId = FirstTmdbId;

    public async Task InitializeAsync()
    {
        await Cleanup();
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('US', 'United States') ON CONFLICT DO NOTHING");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
    }

    public Task DisposeAsync() => Cleanup();

    private async Task Cleanup()
    {
        await db.ExecAsync($"DELETE FROM catalog.title WHERE tmdb_id >= {FirstTmdbId} AND tmdb_id < {FirstTmdbId + 10_000}");
        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub LIKE 'test-watchlist-%'""");
    }

    private FlixFindDbContext NewContext() =>
        new(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);

    private static ClaimsPrincipal Principal(string sub) =>
        new(new ClaimsIdentity([new Claim("sub", sub)], "test"));

    private async Task<long> AddTitleAsync(bool active = true)
    {
        await using var ctx = NewContext();
        var tmdb = _nextTmdbId++;
        var title = new Title
        {
            Kind = Kind.Tv, TmdbId = tmdb, ImdbId = $"tt{tmdb}", DisplayTitle = "A title", OriginalTitle = "A title",
            OriginalLanguage = "en", OriginCountries = ["US"], Status = Title.Statuses.Ended, IsActive = active,
        };
        ctx.Titles.Add(title);
        await ctx.SaveChangesAsync();
        return title.TitleId;
    }

    private async Task<long[]> ListAsync(string sub)
    {
        await using var ctx = NewContext();
        return (await WatchlistEndpoints.GetWatchlist(Principal(sub), new WatchlistService(ctx), CancellationToken.None)).Value!.TitleIds;
    }

    private async Task<Results<Ok<WatchlistEntryDto>, ValidationProblem>> AddAsync(string sub, long titleId)
    {
        await using var ctx = NewContext();
        return await WatchlistEndpoints.AddToWatchlist(titleId, Principal(sub), new WatchlistService(ctx), CancellationToken.None);
    }

    private async Task RemoveAsync(string sub, long titleId)
    {
        await using var ctx = NewContext();
        Assert.IsType<NoContent>(await WatchlistEndpoints.RemoveFromWatchlist(titleId, Principal(sub), new WatchlistService(ctx), CancellationToken.None));
    }

    private Task<long> RowCount(string sub) =>
        db.ScalarAsync<long>($"""
            SELECT count(*) FROM account.watchlist_item w
            JOIN account."user" u ON u.user_id = w.user_id WHERE u.cognito_sub = '{sub}'
            """);

    [Fact]
    public async Task A_person_with_nothing_saved_gets_an_empty_list_and_no_account_row()
    {
        Assert.Empty(await ListAsync("test-watchlist-none"));
        Assert.Equal(0, await db.ScalarAsync<long>("""SELECT count(*) FROM account."user" WHERE cognito_sub = 'test-watchlist-none'"""));
    }

    [Fact]
    public async Task Adding_a_title_puts_it_on_the_list_newest_first()
    {
        var first = await AddTitleAsync();
        var second = await AddTitleAsync();

        var added = Assert.IsType<Ok<WatchlistEntryDto>>((await AddAsync("test-watchlist-add", first)).Result);
        await AddAsync("test-watchlist-add", second);

        Assert.Equal(first, added.Value!.TitleId);
        Assert.Equal([second, first], await ListAsync("test-watchlist-add"));
    }

    [Fact]
    public async Task Adding_again_changes_nothing_and_keeps_the_first_date()
    {
        var first = await AddTitleAsync();
        var second = await AddTitleAsync();
        await AddAsync("test-watchlist-repeat", first);
        await AddAsync("test-watchlist-repeat", second);

        Assert.IsType<Ok<WatchlistEntryDto>>((await AddAsync("test-watchlist-repeat", first)).Result);

        Assert.Equal(2, await RowCount("test-watchlist-repeat"));
        Assert.Equal([second, first], await ListAsync("test-watchlist-repeat"));
    }

    [Fact]
    public async Task Removing_takes_the_title_off_and_removing_again_is_fine()
    {
        var title = await AddTitleAsync();
        await AddAsync("test-watchlist-remove", title);

        await RemoveAsync("test-watchlist-remove", title);
        await RemoveAsync("test-watchlist-remove", title);

        Assert.Empty(await ListAsync("test-watchlist-remove"));
    }

    [Fact]
    public async Task An_unknown_or_inactive_title_cannot_be_added()
    {
        var inactive = await AddTitleAsync(active: false);

        foreach (var id in new[] { 987_654_321L, inactive })
        {
            var problem = Assert.IsType<ValidationProblem>((await AddAsync("test-watchlist-unknown", id)).Result);
            Assert.Contains("titleId", problem.ProblemDetails.Errors.Keys);
        }
        Assert.Empty(await ListAsync("test-watchlist-unknown"));
    }

    [Fact]
    public async Task Each_person_has_their_own_list()
    {
        var title = await AddTitleAsync();
        await AddAsync("test-watchlist-a", title);
        await AddAsync("test-watchlist-b", title);

        await RemoveAsync("test-watchlist-a", title);

        Assert.Empty(await ListAsync("test-watchlist-a"));
        Assert.Equal([title], await ListAsync("test-watchlist-b"));
    }
}
