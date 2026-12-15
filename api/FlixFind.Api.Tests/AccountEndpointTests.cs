using FlixFind.Tests.Shared;
using System.Security.Claims;
using FlixFind.Api.Account;
using FlixFind.Api.Services;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class AccountEndpointTests(PostgresFixture db) : IAsyncLifetime
{
    // Tests add their own country row (code ZQ) and remove it after, because other test classes reset catalog.country.
    public Task InitializeAsync() => Cleanup();
    public Task DisposeAsync() => Cleanup();

    private async Task Cleanup()
    {
        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub LIKE 'test-%'""");
        await db.ExecAsync("DELETE FROM catalog.country WHERE code = 'ZQ'");
    }

    private FlixFindDbContext NewContext() =>
        new(new DbContextOptionsBuilder<FlixFindDbContext>().UseNpgsql(db.DataSource).Options);

    private static ClaimsPrincipal Principal(string sub) =>
        new(new ClaimsIdentity([new Claim("sub", sub)], "test"));

    private async Task<AccountDto> GetAsync(string sub)
    {
        await using var ctx = NewContext();
        return (await AccountEndpoints.GetAccount(Principal(sub), new AccountService(ctx), CancellationToken.None)).Value!;
    }

    private async Task<Results<Ok<AccountDto>, ValidationProblem>> SaveAsync(string sub, SavePreferencesRequest request)
    {
        await using var ctx = NewContext();
        return await AccountEndpoints.SavePreferences(request, Principal(sub), new AccountService(ctx), CancellationToken.None);
    }

    private static void AssertSame(AccountDto expected, AccountDto actual)
    {
        Assert.Equal(expected.Subtitles, actual.Subtitles);
        Assert.Equal(expected.HomeCountry, actual.HomeCountry);
        Assert.Equal(expected.HasPreferences, actual.HasPreferences);
    }

    private Task<long> UserCount(string sub) =>
        db.ScalarAsync<long>($"""SELECT count(*) FROM account."user" WHERE cognito_sub = '{sub}'""");

    [Fact]
    public async Task First_call_creates_the_user_with_no_preferences()
    {
        var account = await GetAsync("test-first");

        Assert.False(account.HasPreferences);
        Assert.Equal(Subtitles.Any, account.Subtitles);
        Assert.Null(account.HomeCountry);
        Assert.Equal(1, await UserCount("test-first"));
    }

    [Fact]
    public async Task Second_call_does_not_create_a_duplicate()
    {
        await GetAsync("test-twice");
        await GetAsync("test-twice");

        Assert.Equal(1, await UserCount("test-twice"));
    }

    [Fact]
    public async Task Concurrent_first_calls_create_one_user()
    {
        await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => GetAsync("test-race")));

        Assert.Equal(1, await UserCount("test-race"));
    }

    private Task AddCountry() =>
        db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('ZQ', 'Test country') ON CONFLICT DO NOTHING");

    [Fact]
    public async Task Concurrent_saves_for_one_person_all_succeed()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            SaveAsync("test-race-save", new SavePreferencesRequest(Subtitles.English))));

        Assert.All(results, r => Assert.IsType<Ok<AccountDto>>(r.Result));
        Assert.Equal(1, await UserCount("test-race-save"));
        Assert.Equal(Subtitles.English, (await GetAsync("test-race-save")).Subtitles);
    }

    [Fact]
    public async Task Save_provisions_the_user_and_returns_what_was_saved()
    {
        await AddCountry();

        var result = await SaveAsync("test-save", new SavePreferencesRequest(Subtitles.English, " zq "));

        var saved = Assert.IsType<Ok<AccountDto>>(result.Result).Value!;
        Assert.True(saved.HasPreferences);
        Assert.Equal(Subtitles.English, saved.Subtitles);
        Assert.Equal("ZQ", saved.HomeCountry); // trimmed and upper-cased
        AssertSame(saved, await GetAsync("test-save"));
    }

    [Fact]
    public async Task Saving_again_replaces_everything()
    {
        await AddCountry();
        await SaveAsync("test-replace", new SavePreferencesRequest(Subtitles.English, "ZQ"));

        await SaveAsync("test-replace", new SavePreferencesRequest(Subtitles.Any));

        var account = await GetAsync("test-replace");
        Assert.Equal(Subtitles.Any, account.Subtitles);
        Assert.Null(account.HomeCountry);
        Assert.True(account.HasPreferences);
    }

    [Fact]
    public async Task Saving_the_same_thing_twice_changes_nothing()
    {
        await AddCountry();
        var request = new SavePreferencesRequest(Subtitles.English, "ZQ");
        await SaveAsync("test-idem", request);
        var first = await GetAsync("test-idem");

        await SaveAsync("test-idem", request);

        AssertSame(first, await GetAsync("test-idem"));
    }

    [Fact]
    public async Task People_do_not_see_each_others_preferences()
    {
        await SaveAsync("test-a", new SavePreferencesRequest(Subtitles.English));

        var other = await GetAsync("test-b");

        Assert.False(other.HasPreferences);
        Assert.Equal(Subtitles.Any, other.Subtitles);
    }

    [Fact]
    public async Task A_blank_home_country_is_stored_as_null()
    {
        var result = await SaveAsync("test-blank", new SavePreferencesRequest(Subtitles.Any, "   "));

        Assert.Null(Assert.IsType<Ok<AccountDto>>(result.Result).Value!.HomeCountry);
    }

    private async Task<Dictionary<string, string[]>> ErrorsAsync(SavePreferencesRequest request, string sub = "test-invalid")
    {
        var problem = Assert.IsType<ValidationProblem>((await SaveAsync(sub, request)).Result);
        return problem.ProblemDetails.Errors.ToDictionary(e => e.Key, e => e.Value);
    }

    [Fact]
    public async Task An_unknown_home_country_is_a_validation_problem()
    {
        var errors = await ErrorsAsync(new SavePreferencesRequest(Subtitles.Any, "QQ"));

        Assert.Contains("QQ", Assert.Single(errors["homeCountry"]));
    }

    [Fact]
    public async Task An_undefined_subtitles_value_is_a_validation_problem()
    {
        Assert.Contains("subtitles", (await ErrorsAsync(new SavePreferencesRequest((Subtitles)99))).Keys);
    }

    [Fact]
    public async Task A_failed_save_keeps_what_was_saved_before()
    {
        await SaveAsync("test-keep", new SavePreferencesRequest(Subtitles.English));

        await SaveAsync("test-keep", new SavePreferencesRequest(Subtitles.Any, "QQ"));

        Assert.Equal(Subtitles.English, (await GetAsync("test-keep")).Subtitles);
    }
}
