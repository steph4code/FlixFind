using System.Security.Claims;
using FlixFind.Api.Account;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class AccountFiltersEndpointTests(PostgresFixture db) : IAsyncLifetime
{
    // The migration seeds the content warnings. Tests add their own from 10000 up and remove them after,
    // people first, because a saved exclusion keeps its warning from being deleted.
    public Task InitializeAsync() => Cleanup();
    public Task DisposeAsync() => Cleanup();

    private async Task Cleanup()
    {
        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub LIKE 'test-%'""");
        await db.ExecAsync("DELETE FROM catalog.content_warning WHERE content_warning_id >= 10000");
    }

    private FlixFindDbContext NewContext() =>
        new(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);

    private static ClaimsPrincipal Principal(string sub) =>
        new(new ClaimsIdentity([new Claim("sub", sub)], "test"));

    private async Task<MyFiltersDto> GetAsync(string sub)
    {
        await using var ctx = NewContext();
        return (await AccountEndpoints.GetFilters(Principal(sub), new AccountService(ctx), CancellationToken.None)).Value!;
    }

    private async Task<Results<Ok<MyFiltersDto>, ValidationProblem>> SaveAsync(string sub, SaveFiltersRequest request)
    {
        await using var ctx = NewContext();
        return await AccountEndpoints.SaveFilters(request, Principal(sub), new AccountService(ctx), CancellationToken.None);
    }

    private async Task<MyFiltersDto> SaveOkAsync(string sub, SaveFiltersRequest request) =>
        Assert.IsType<Ok<MyFiltersDto>>((await SaveAsync(sub, request)).Result).Value!;

    private static string[] ErrorKeys(Results<Ok<MyFiltersDto>, ValidationProblem> result) =>
        Assert.IsType<ValidationProblem>(result.Result).ProblemDetails.Errors.Keys.Order().ToArray();

    private Task<long> ExclusionCount(string sub) =>
        db.ScalarAsync<long>($"""
            SELECT count(*) FROM account.user_default_exclusion e
            JOIN account."user" u ON u.user_id = e.user_id WHERE u.cognito_sub = '{sub}'
            """);

    [Fact]
    public async Task A_new_person_has_no_limits_and_nothing_left_out()
    {
        var filters = await GetAsync("test-new-filters");

        Assert.Null(filters.MinRating);
        Assert.Null(filters.MinVotes);
        Assert.Empty(filters.LeaveOut);
    }

    [Fact]
    public async Task Save_returns_what_was_saved_and_reading_it_back_matches()
    {
        var saved = await SaveOkAsync("test-filters", new SaveFiltersRequest(7, 10_000, ["graphic_violence_or_gore", "sexual_violence"]));

        // Warnings come back in display order, not the order they were sent.
        Assert.Equal(7, saved.MinRating);
        Assert.Equal(10_000, saved.MinVotes);
        Assert.Equal(["sexual_violence", "graphic_violence_or_gore"], saved.LeaveOut);
        Assert.Equal(saved, await GetAsync("test-filters"), new MyFiltersComparer());
    }

    [Fact]
    public async Task Saving_again_replaces_everything()
    {
        await SaveOkAsync("test-filters-replace", new SaveFiltersRequest(8, 100_000, ["child_abuse", "graphic_violence_or_gore"]));

        var saved = await SaveOkAsync("test-filters-replace", new SaveFiltersRequest(null, null, ["graphic_violence_or_gore"]));

        Assert.Null(saved.MinRating);
        Assert.Null(saved.MinVotes);
        Assert.Equal(["graphic_violence_or_gore"], saved.LeaveOut);
        Assert.Equal(1, await ExclusionCount("test-filters-replace"));
    }

    [Fact]
    public async Task Saving_nothing_clears_the_defaults()
    {
        await SaveOkAsync("test-filters-clear", new SaveFiltersRequest(6, 1_000, ["child_abuse"]));

        var saved = await SaveOkAsync("test-filters-clear", new SaveFiltersRequest(null, null, []));

        Assert.Equal(new MyFiltersDto(null, null, []), saved, new MyFiltersComparer());
        Assert.Equal(0, await ExclusionCount("test-filters-clear"));
    }

    [Fact]
    public async Task Saving_the_same_thing_twice_changes_nothing()
    {
        var request = new SaveFiltersRequest(7, 1_000, ["child_abuse", "graphic_violence_or_gore", "child_abuse"]);
        var first = await SaveOkAsync("test-filters-idem", request);

        var second = await SaveOkAsync("test-filters-idem", request);

        Assert.Equal(first, second, new MyFiltersComparer());
        Assert.Equal(2, await ExclusionCount("test-filters-idem")); // the repeated slug is stored once
    }

    [Fact]
    public async Task A_missing_list_counts_as_nothing_left_out()
    {
        var saved = await SaveOkAsync("test-filters-null", new SaveFiltersRequest(6, null, null!));

        Assert.Empty(saved.LeaveOut);
    }

    [Fact]
    public async Task Concurrent_saves_for_one_person_all_succeed()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            SaveAsync("test-filters-race", new SaveFiltersRequest(7, 1_000, ["child_abuse", "graphic_violence_or_gore"]))));

        Assert.All(results, r => Assert.IsType<Ok<MyFiltersDto>>(r.Result));
        Assert.Equal(2, await ExclusionCount("test-filters-race"));
    }

    [Fact]
    public async Task People_do_not_see_each_others_filters()
    {
        await SaveOkAsync("test-filters-a", new SaveFiltersRequest(8, 1_000, ["child_abuse"]));

        var other = await GetAsync("test-filters-b");

        Assert.Equal(new MyFiltersDto(null, null, []), other, new MyFiltersComparer());
    }

    [Theory]
    [InlineData(0, null, "minRating")]
    [InlineData(null, 500, "minVotes")]
    [InlineData(10, 2_000, "minRating,minVotes")]
    public async Task A_rating_or_votes_the_filters_do_not_offer_is_rejected_and_nothing_is_written(int? rating, int? votes, string keys)
    {
        await SaveOkAsync("test-filters-bad", new SaveFiltersRequest(7, 1_000, ["child_abuse"]));

        var result = await SaveAsync("test-filters-bad", new SaveFiltersRequest(rating, votes, []));

        Assert.Equal(keys.Split(','), ErrorKeys(result));
        Assert.Equal(new MyFiltersDto(7, 1_000, ["child_abuse"]), await GetAsync("test-filters-bad"), new MyFiltersComparer());
    }

    [Fact]
    public async Task An_unknown_warning_is_rejected_and_nothing_is_written()
    {
        var result = await SaveAsync("test-filters-unknown", new SaveFiltersRequest(7, null, ["child_abuse", "not-a-warning"]));

        Assert.Equal(["leaveOut"], ErrorKeys(result));
        Assert.Equal(new MyFiltersDto(null, null, []), await GetAsync("test-filters-unknown"), new MyFiltersComparer());
    }

    [Fact]
    public async Task A_retired_warning_cannot_be_saved()
    {
        await db.ExecAsync("""
            INSERT INTO catalog.content_warning (content_warning_id, slug, label, description, sort_order, is_active)
            VALUES (10000, 'retired-warning', 'Retired', 'x', 5, false)
            """);

        var result = await SaveAsync("test-filters-retired", new SaveFiltersRequest(null, null, ["retired-warning"]));

        Assert.Equal(["leaveOut"], ErrorKeys(result));
    }

    [Fact]
    public async Task A_warning_retired_after_saving_drops_out_of_the_list_but_keeps_its_row()
    {
        await db.ExecAsync("""
            INSERT INTO catalog.content_warning (content_warning_id, slug, label, description, sort_order)
            VALUES (10001, 'soon-retired', 'Soon retired', 'x', 5)
            """);
        await SaveOkAsync("test-filters-later", new SaveFiltersRequest(null, null, ["soon-retired", "child_abuse"]));

        await db.ExecAsync("UPDATE catalog.content_warning SET is_active = false WHERE content_warning_id = 10001");

        Assert.Equal(["child_abuse"], (await GetAsync("test-filters-later")).LeaveOut);
        Assert.Equal(2, await ExclusionCount("test-filters-later"));
    }

    [Fact]
    public async Task Saving_filters_leaves_subtitles_and_home_country_alone()
    {
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('ZQ', 'Test country') ON CONFLICT DO NOTHING");
        try
        {
            await using (var ctx = NewContext())
            {
                await new AccountService(ctx).SavePreferencesAsync("test-filters-keep", new SavePreferencesRequest(Subtitles.English, "ZQ"), CancellationToken.None);
            }

            await SaveOkAsync("test-filters-keep", new SaveFiltersRequest(7, 1_000, ["child_abuse"]));

            await using var check = NewContext();
            var account = await new AccountService(check).GetAsync("test-filters-keep", CancellationToken.None);
            Assert.Equal(Subtitles.English, account.Subtitles);
            Assert.Equal("ZQ", account.HomeCountry);
            Assert.True(account.HasPreferences);
        }
        finally
        {
            await Cleanup();
            await db.ExecAsync("DELETE FROM catalog.country WHERE code = 'ZQ'");
        }
    }

    [Fact]
    public async Task Deleting_the_person_deletes_their_exclusions()
    {
        await SaveOkAsync("test-filters-gone", new SaveFiltersRequest(null, null, ["child_abuse", "graphic_violence_or_gore"]));

        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub = 'test-filters-gone'""");

        Assert.Equal(0, await ExclusionCount("test-filters-gone"));
    }

    // Records compare their arrays by reference, so compare the contents.
    private sealed class MyFiltersComparer : IEqualityComparer<MyFiltersDto>
    {
        public bool Equals(MyFiltersDto? x, MyFiltersDto? y) =>
            x is not null && y is not null
            && x.MinRating == y.MinRating
            && x.MinVotes == y.MinVotes
            && x.LeaveOut.SequenceEqual(y.LeaveOut);

        public int GetHashCode(MyFiltersDto obj) => HashCode.Combine(obj.MinRating, obj.MinVotes, obj.LeaveOut.Length);
    }
}
