using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FlixFind.Api.Search;
using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace FlixFind.Api.Tests.Search;

[Collection(PostgresCollection.Name)]
public sealed class SearchEndpointTests(PostgresFixture db) : IAsyncLifetime
{
    private const string Sub = "test-search-endpoint";
    private const int TmdbId = 9_190_001;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly TestApiFactory _factory = new(db);

    public async Task InitializeAsync()
    {
        await Cleanup();
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('KR', 'South Korea') ON CONFLICT DO NOTHING");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('ko', 'Korean') ON CONFLICT DO NOTHING");
        await db.ExecAsync($"""
            INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language, origin_countries, status, format_id, imdb_votes)
            VALUES ('tv', {TmdbId}, 'tt{TmdbId}', 'Endpoint test show', 'Endpoint test show', 'ko', ARRAY['KR'], 'ended',
                    (SELECT format_id FROM catalog.format LIMIT 1), 100)
            """);
    }

    public async Task DisposeAsync()
    {
        await Cleanup();
        await _factory.DisposeAsync();
    }

    private async Task Cleanup()
    {
        await db.ExecAsync($"DELETE FROM catalog.title WHERE tmdb_id = {TmdbId}");
        await db.ExecAsync($"""DELETE FROM account."user" WHERE cognito_sub = '{Sub}'""");
    }

    private static StringContent Body(string text) =>
        new(JsonSerializer.Serialize(new { text }), System.Text.Encoding.UTF8, "application/json");

    private HttpClient SignedInClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.CreateToken(sub: Sub));
        return client;
    }

    [Fact]
    public async Task Search_WithoutToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync("/api/search", Body("korean shows"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_signed_in_person_can_search()
    {
        _factory.IntentClient.ReplyJson = FakeSearchIntentClient.Json(("origin_countries", new[] { "KR" }));
        using var client = SignedInClient();

        var response = await client.PostAsync("/api/search", Body("korean shows"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<SearchResponseDto>(Json))!;
        Assert.Contains("Endpoint test show", result.Titles.Select(t => t.Title));
        Assert.Equal(["KR"], result.Intent.OriginCountries);
        Assert.Equal(1, result.Page);
    }

    [Fact]
    public async Task A_signed_in_persons_saved_defaults_apply()
    {
        _factory.IntentClient.ReplyJson = FakeSearchIntentClient.Json();
        using var client = SignedInClient();
        // The account is created by its first call. A minimum of 9 stars hides the test title, which has no rating.
        await client.GetAsync("/api/account");

        var before = await (await client.PostAsync("/api/search", Body("anything"))).Content.ReadFromJsonAsync<SearchResponseDto>(Json);
        await db.ExecAsync($"""UPDATE account."user" SET default_min_rating = 9 WHERE cognito_sub = '{Sub}'""");
        var after = await (await client.PostAsync("/api/search", Body("anything"))).Content.ReadFromJsonAsync<SearchResponseDto>(Json);

        Assert.Contains("Endpoint test show", before!.Titles.Select(t => t.Title));
        Assert.DoesNotContain("Endpoint test show", after!.Titles.Select(t => t.Title));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_text_is_a_400_problem_naming_the_field(string text)
    {
        using var client = SignedInClient();

        var response = await client.PostAsync("/api/search", Body(text));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"text\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Too_many_searches_from_one_person_get_a_429()
    {
        _factory.IntentClient.ReplyJson = FakeSearchIntentClient.Json();
        await using var limited = new TestApiFactory(db);
        using var client = limited.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
            c.AddInMemoryCollection(new Dictionary<string, string?> { ["Search:RateLimitPerMinute"] = "2" }))).CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", limited.CreateToken(sub: Sub));

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++) statuses.Add((await client.PostAsync("/api/search", Body("dark"))).StatusCode);

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
    }

    [Fact]
    public async Task The_endpoint_is_in_the_OpenAPI_document_as_SearchTitles()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetStringAsync("/openapi/v1.json");

        Assert.Contains("\"operationId\": \"SearchTitles\"", document);
    }
}
