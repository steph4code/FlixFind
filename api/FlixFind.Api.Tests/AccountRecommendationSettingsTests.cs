using FlixFind.Tests.Shared;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class AccountRecommendationSettingsTests(PostgresFixture db) : IAsyncLifetime
{
    private const int TmdbId = 9_200_001;
    private readonly TestApiFactory _factory = new(db);

    public Task InitializeAsync() => Cleanup();

    public async Task DisposeAsync()
    {
        await Cleanup();
        await _factory.DisposeAsync();
    }

    private async Task Cleanup()
    {
        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub LIKE 'test-%'""");
        await db.ExecAsync($"DELETE FROM catalog.search_run WHERE search_text = 'settings test'");
        await db.ExecAsync($"DELETE FROM catalog.title WHERE tmdb_id = {TmdbId}");
    }

    private HttpClient ClientFor(string? sub)
    {
        var client = _factory.CreateClient();
        if (sub is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.CreateToken(sub: sub));
        return client;
    }

    private static JsonElement Json(string body) => JsonDocument.Parse(body).RootElement;

    [Fact]
    public async Task A_new_person_gets_the_defaults_and_an_account_record()
    {
        using var client = ClientFor("test-settings-new");

        var response = await client.GetAsync("/api/account/recommendation-settings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = Json(await response.Content.ReadAsStringAsync());
        Assert.Equal("any", body.GetProperty("subtitles").GetString());
        Assert.False(body.GetProperty("includeSeen").GetBoolean());
        Assert.True(body.GetProperty("includeWatchlist").GetBoolean());
        Assert.True(body.GetProperty("includeSurprises").GetBoolean());
        Assert.Equal(1, await db.ScalarAsync<long>("""SELECT count(*) FROM account."user" WHERE cognito_sub = 'test-settings-new'"""));
    }

    [Fact]
    public async Task Saving_replaces_all_four_and_reading_it_back_matches()
    {
        using var client = ClientFor("test-settings-save");
        var settings = new { subtitles = "english", includeSeen = true, includeWatchlist = false, includeSurprises = false };

        var saved = await client.PutAsJsonAsync("/api/account/recommendation-settings", settings);
        var read = await client.GetAsync("/api/account/recommendation-settings");

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var expected = JsonSerializer.Serialize(settings);
        Assert.True(JsonElement.DeepEquals(Json(expected), Json(await saved.Content.ReadAsStringAsync())));
        Assert.True(JsonElement.DeepEquals(Json(expected), Json(await read.Content.ReadAsStringAsync())));
    }

    [Fact]
    public async Task An_unknown_subtitles_value_is_a_validation_error_and_saves_nothing()
    {
        await using var ctx = new FlixFindDbContext(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);
        var accounts = new Account.AccountService(ctx);
        await accounts.GetRecommendationSettingsAsync("test-settings-bad", CancellationToken.None);

        var result = await accounts.SaveRecommendationSettingsAsync(
            "test-settings-bad", new Account.RecommendationSettingsDto((Subtitles)99, true, true, true), CancellationToken.None);

        Assert.Contains("subtitles", result.Errors!.Keys);
        Assert.False(await db.ScalarAsync<bool>("""SELECT include_seen FROM account."user" WHERE cognito_sub = 'test-settings-bad'"""));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Without_a_token_it_is_unauthorized(string method)
    {
        using var client = ClientFor(null);
        var path = method == "DELETE" ? "/api/account" : "/api/account/recommendation-settings";
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method == "PUT")
            request.Content = JsonContent.Create(new { subtitles = "any", includeSeen = false, includeWatchlist = true, includeSurprises = true });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Saving_leaves_home_country_and_default_filters_alone()
    {
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('GB', 'United Kingdom') ON CONFLICT DO NOTHING");
        using var client = ClientFor("test-settings-keep");
        await client.PutAsJsonAsync("/api/account/services", new { homeCountry = "GB", serviceIds = Array.Empty<short>() });
        await client.PutAsJsonAsync("/api/account/filters", new { minRating = 7, minVotes = 10_000, leaveOut = Array.Empty<string>() });

        var response = await client.PutAsJsonAsync("/api/account/recommendation-settings",
            new { subtitles = "english", includeSeen = true, includeWatchlist = true, includeSurprises = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("GB", await db.ScalarAsync<string>("""SELECT home_country FROM account."user" WHERE cognito_sub = 'test-settings-keep'"""));
        Assert.Equal(7, await db.ScalarAsync<short>("""SELECT default_min_rating FROM account."user" WHERE cognito_sub = 'test-settings-keep'"""));
        Assert.Equal(10_000, await db.ScalarAsync<int>("""SELECT default_min_votes FROM account."user" WHERE cognito_sub = 'test-settings-keep'"""));
    }

    // ----- Deleting the account -----

    private async Task<int> SeedAccountAsync(string sub, long titleId)
    {
        await db.ExecAsync($"""INSERT INTO account."user" (cognito_sub) VALUES ('{sub}')""");
        await db.ExecAsync($"""
            INSERT INTO account.user_service (user_id, service_id)
            SELECT u.user_id, (SELECT min(service_id) FROM avail.streaming_service) FROM account."user" u WHERE u.cognito_sub = '{sub}'
            """);
        await db.ExecAsync($"""
            INSERT INTO account.user_default_exclusion (user_id, content_warning_id)
            SELECT u.user_id, (SELECT min(content_warning_id) FROM catalog.content_warning) FROM account."user" u WHERE u.cognito_sub = '{sub}'
            """);
        await db.ExecAsync($"""
            INSERT INTO account.user_title_reaction (user_id, title_id, rating)
            SELECT user_id, {titleId}, 'liked' FROM account."user" WHERE cognito_sub = '{sub}'
            """);
        await db.ExecAsync($"""
            INSERT INTO account.watchlist_item (user_id, title_id)
            SELECT user_id, {titleId} FROM account."user" WHERE cognito_sub = '{sub}'
            """);
        await db.ExecAsync($"""
            INSERT INTO catalog.search_run (run_id, created_at, user_id, search_text, page, duration_ms, intent, reference_titles, results)
            SELECT gen_random_uuid(), now(), user_id, 'settings test', 1, 1, jsonb_build_object(), jsonb_build_array(), jsonb_build_array() FROM account."user" WHERE cognito_sub = '{sub}'
            """);
        return await db.ScalarAsync<int>($"""SELECT user_id FROM account."user" WHERE cognito_sub = '{sub}'""");
    }

    private async Task<long> AddTitleAsync()
    {
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('US', 'United States') ON CONFLICT DO NOTHING");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
        await using var ctx = new FlixFindDbContext(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);
        var title = new Title
        {
            Kind = Kind.Movie, TmdbId = TmdbId, ImdbId = $"tt{TmdbId}", DisplayTitle = "Settings test", OriginalTitle = "Settings test",
            OriginalLanguage = "en", OriginCountries = ["US"], Status = Title.Statuses.Released,
        };
        ctx.Titles.Add(title);
        await ctx.SaveChangesAsync();
        return title.TitleId;
    }

    private Task<long> Count(string table, int userId) =>
        db.ScalarAsync<long>($"SELECT count(*) FROM {table} WHERE user_id = {userId}");

    [Fact]
    public async Task Deleting_removes_the_person_and_everything_they_saved_but_keeps_search_runs_unlinked()
    {
        var titleId = await AddTitleAsync();
        var gone = await SeedAccountAsync("test-delete-me", titleId);
        var kept = await SeedAccountAsync("test-delete-other", titleId);
        using var client = ClientFor("test-delete-me");

        var response = await client.DeleteAsync("/api/account");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, await db.ScalarAsync<long>("""SELECT count(*) FROM account."user" WHERE cognito_sub = 'test-delete-me'"""));
        foreach (var table in new[] { "account.user_service", "account.user_default_exclusion", "account.user_title_reaction", "account.watchlist_item" })
        {
            Assert.Equal(0, await Count(table, gone));
            Assert.Equal(1, await Count(table, kept));
        }
        Assert.Equal(1, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.search_run WHERE search_text = 'settings test' AND user_id IS NULL"));
        Assert.Equal(1, await db.ScalarAsync<long>($"SELECT count(*) FROM catalog.search_run WHERE user_id = {kept}"));
    }

    [Fact]
    public async Task Deleting_again_still_succeeds()
    {
        using var client = ClientFor("test-delete-twice");
        await client.GetAsync("/api/account");

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/account")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/account")).StatusCode);
    }
}
