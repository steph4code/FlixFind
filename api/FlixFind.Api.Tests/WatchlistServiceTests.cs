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
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('GB', 'United Kingdom') ON CONFLICT DO NOTHING");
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

    private async Task<WatchlistTitleDto[]> ListTitlesAsync(string sub)
    {
        await using var ctx = NewContext();
        return (await WatchlistEndpoints.GetWatchlistTitles(Principal(sub), new WatchlistService(ctx), CancellationToken.None)).Value!;
    }

    private async Task<Results<Ok<WatchlistEntryDto>, ValidationProblem>> AddAsync(string sub, long titleId, string? source = null)
    {
        await using var ctx = NewContext();
        var body = source is null ? null : new AddToWatchlistRequest(source);
        return await WatchlistEndpoints.AddToWatchlist(titleId, body, Principal(sub), new WatchlistService(ctx), CancellationToken.None);
    }

    private async Task CarryAsync(long titleId, string country, string serviceSlug)
    {
        var serviceId = await db.ScalarAsync<short>($"SELECT service_id FROM avail.streaming_service WHERE slug = '{serviceSlug}'");
        await using var ctx = NewContext();
        ctx.TitleProviders.Add(new TitleProvider { TitleId = titleId, Country = country, ServiceId = serviceId, FirstSeen = new DateOnly(2024, 1, 1) });
        await ctx.SaveChangesAsync();
    }

    private Task SetHomeCountryAsync(string sub, string country) =>
        db.ExecAsync($"""UPDATE account."user" SET home_country = '{country}' WHERE cognito_sub = '{sub}'""");

    private Task<bool> IsDeletedAsync(string sub, long titleId) =>
        db.ScalarAsync<bool>($"""
            SELECT w.is_deleted FROM account.watchlist_item w
            JOIN account."user" u ON u.user_id = w.user_id WHERE u.cognito_sub = '{sub}' AND w.title_id = {titleId}
            """);

    private Task<string?> DeletedAtAsync(string sub, long titleId) =>
        db.ScalarAsync<string?>($"""
            SELECT w.deleted_at::text FROM account.watchlist_item w
            JOIN account."user" u ON u.user_id = w.user_id WHERE u.cognito_sub = '{sub}' AND w.title_id = {titleId}
            """);

    private Task<string> AddedAtAsync(string sub, long titleId) =>
        db.ScalarAsync<string>($"""
            SELECT w.added_at::text FROM account.watchlist_item w
            JOIN account."user" u ON u.user_id = w.user_id WHERE u.cognito_sub = '{sub}' AND w.title_id = {titleId}
            """)!;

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

    [Fact]
    public async Task Removing_hides_the_title_from_both_lists_but_keeps_the_row()
    {
        var title = await AddTitleAsync();
        await AddAsync("test-watchlist-soft", title);

        await RemoveAsync("test-watchlist-soft", title);

        Assert.Empty(await ListAsync("test-watchlist-soft"));
        Assert.Empty(await ListTitlesAsync("test-watchlist-soft"));
        Assert.Equal(1, await RowCount("test-watchlist-soft"));
        Assert.True(await IsDeletedAsync("test-watchlist-soft", title));
        Assert.NotNull(await DeletedAtAsync("test-watchlist-soft", title));
    }

    [Fact]
    public async Task Removing_again_keeps_the_first_removal_time()
    {
        var title = await AddTitleAsync();
        await AddAsync("test-watchlist-twice", title);
        await RemoveAsync("test-watchlist-twice", title);
        var first = await DeletedAtAsync("test-watchlist-twice", title);

        await RemoveAsync("test-watchlist-twice", title);

        Assert.Equal(first, await DeletedAtAsync("test-watchlist-twice", title));
    }

    [Fact]
    public async Task Removing_a_title_that_was_never_saved_is_fine()
    {
        var title = await AddTitleAsync();

        await RemoveAsync("test-watchlist-never", title);

        Assert.Empty(await ListAsync("test-watchlist-never"));
    }

    [Fact]
    public async Task Saving_a_removed_title_again_brings_it_back_as_the_newest()
    {
        var first = await AddTitleAsync();
        var second = await AddTitleAsync();
        await AddAsync("test-watchlist-revive", first, "picks");
        await AddAsync("test-watchlist-revive", second);
        await RemoveAsync("test-watchlist-revive", first);
        var removedAddedAt = await AddedAtAsync("test-watchlist-revive", first);

        await AddAsync("test-watchlist-revive", first, "mood:cozy");

        Assert.Equal([first, second], await ListAsync("test-watchlist-revive"));
        Assert.False(await IsDeletedAsync("test-watchlist-revive", first));
        Assert.Null(await DeletedAtAsync("test-watchlist-revive", first));
        Assert.NotEqual(removedAddedAt, await AddedAtAsync("test-watchlist-revive", first));
        Assert.Equal("mood:cozy", (await ListTitlesAsync("test-watchlist-revive"))[0].Source);
        Assert.Equal(2, await RowCount("test-watchlist-revive"));
    }

    [Fact]
    public async Task Saving_a_title_that_is_already_saved_keeps_its_date_and_source()
    {
        var title = await AddTitleAsync();
        await AddAsync("test-watchlist-keep", title, "picks");
        var addedAt = await AddedAtAsync("test-watchlist-keep", title);

        await AddAsync("test-watchlist-keep", title, "mood:cozy");

        Assert.Equal(addedAt, await AddedAtAsync("test-watchlist-keep", title));
        Assert.Equal("picks", Assert.Single(await ListTitlesAsync("test-watchlist-keep")).Source);
    }

    [Fact]
    public async Task A_source_is_trimmed_and_a_blank_one_is_left_out()
    {
        var first = await AddTitleAsync();
        var second = await AddTitleAsync();

        await AddAsync("test-watchlist-source", first, "  country:KR  ");
        await AddAsync("test-watchlist-source", second, "   ");

        var titles = await ListTitlesAsync("test-watchlist-source");
        Assert.Null(titles.Single(t => t.TitleId == second).Source);
        Assert.Equal("country:KR", titles.Single(t => t.TitleId == first).Source);
    }

    [Fact]
    public async Task A_source_over_100_characters_is_refused()
    {
        var title = await AddTitleAsync();

        var problem = Assert.IsType<ValidationProblem>((await AddAsync("test-watchlist-long", title, new string('x', 101))).Result);

        Assert.Contains("source", problem.ProblemDetails.Errors.Keys);
        Assert.Empty(await ListAsync("test-watchlist-long"));
    }

    [Fact]
    public async Task The_titles_list_has_the_cards_newest_first_and_leaves_out_inactive_titles()
    {
        var first = await AddTitleAsync();
        var second = await AddTitleAsync();
        var retired = await AddTitleAsync();
        await AddAsync("test-watchlist-cards", first, "picks");
        await AddAsync("test-watchlist-cards", retired);
        await AddAsync("test-watchlist-cards", second, "liked:42");
        await db.ExecAsync($"UPDATE catalog.title SET is_active = false WHERE title_id = {retired}");

        var titles = await ListTitlesAsync("test-watchlist-cards");

        Assert.Equal([second, first], titles.Select(t => t.TitleId));
        Assert.Equal(["liked:42", "picks"], titles.Select(t => t.Source));
        Assert.Equal("A title", titles[0].Title);
        Assert.Equal("US", titles[0].OriginCountry);
        Assert.Equal(Kind.Tv, titles[0].Kind);
        Assert.True(titles[0].AddedAt >= titles[1].AddedAt);
    }

    [Fact]
    public async Task The_titles_list_shows_the_services_in_the_persons_home_country_only()
    {
        var title = await AddTitleAsync();
        await CarryAsync(title, "US", "netflix");
        await CarryAsync(title, "US", "prime-video");
        await CarryAsync(title, "GB", "disney-plus");
        await AddAsync("test-watchlist-home", title);

        Assert.Empty(Assert.Single(await ListTitlesAsync("test-watchlist-home")).ServiceSlugs);

        await SetHomeCountryAsync("test-watchlist-home", "US");
        Assert.Equal(["netflix", "prime-video"], Assert.Single(await ListTitlesAsync("test-watchlist-home")).ServiceSlugs.Order());

        await SetHomeCountryAsync("test-watchlist-home", "GB");
        Assert.Equal(["disney-plus"], Assert.Single(await ListTitlesAsync("test-watchlist-home")).ServiceSlugs);
    }

    [Fact]
    public async Task A_person_with_nothing_saved_gets_no_cards_and_no_account_row()
    {
        Assert.Empty(await ListTitlesAsync("test-watchlist-nocards"));
        Assert.Equal(0, await db.ScalarAsync<long>("""SELECT count(*) FROM account."user" WHERE cognito_sub = 'test-watchlist-nocards'"""));
    }

    [Fact]
    public async Task Removing_a_title_does_not_touch_another_persons_cards()
    {
        var title = await AddTitleAsync();
        await AddAsync("test-watchlist-c1", title);
        await AddAsync("test-watchlist-c2", title);

        await RemoveAsync("test-watchlist-c1", title);

        Assert.Empty(await ListTitlesAsync("test-watchlist-c1"));
        Assert.Equal(title, Assert.Single(await ListTitlesAsync("test-watchlist-c2")).TitleId);
        Assert.False(await IsDeletedAsync("test-watchlist-c2", title));
    }
}
