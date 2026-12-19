using FlixFind.Tests.Shared;
using System.Text.Json;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class OpenApiDocumentTests(PostgresFixture db) : IAsyncLifetime
{
    private readonly TestApiFactory _factory = new(db);

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<JsonElement> DocumentAsync()
    {
        using var client = _factory.CreateClient();
        return JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json")).RootElement;
    }

    [Fact]
    public async Task The_document_declares_an_http_bearer_jwt_scheme()
    {
        var scheme = (await DocumentAsync()).GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");

        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        Assert.Equal("JWT", scheme.GetProperty("bearerFormat").GetString());
    }

    [Fact]
    public async Task Only_the_me_operations_require_the_scheme()
    {
        var paths = (await DocumentAsync()).GetProperty("paths");
        var secured = new List<string>();
        var open = new List<string>();
        foreach (var path in paths.EnumerateObject())
            foreach (var op in path.Value.EnumerateObject())
                (op.Value.TryGetProperty("security", out var s) && s.GetArrayLength() > 0 ? secured : open)
                    .Add($"{op.Name.ToUpperInvariant()} {path.Name}");

        Assert.Equal(
        [
            "DELETE /api/account", "DELETE /api/account/reactions/{titleId}", "DELETE /api/account/watchlist/{titleId}", "GET /api/account", "GET /api/account/favorites", "GET /api/account/filters",
            "GET /api/account/reactions", "GET /api/account/recommendation-settings", "GET /api/account/services", "GET /api/account/watchlist", "GET /api/account/watchlist/titles", "GET /api/pairings", "GET /api/titles/lookup", "GET /api/titles/taste-suggestions",
            "POST /api/search", "PUT /api/account/filters", "PUT /api/account/preferences", "PUT /api/account/reactions/{titleId}", "PUT /api/account/recommendation-settings", "PUT /api/account/services",
            "PUT /api/account/watchlist/{titleId}",
        ], secured.Order());
        Assert.Equal(["GET /api/countries", "GET /api/filter-options", "GET /api/pairings/featured", "GET /api/streaming-services", "GET /api/tags"], open.Order());
    }

    [Fact]
    public async Task SearchTitles_requires_the_scheme_and_documents_a_401()
    {
        var search = (await DocumentAsync()).GetProperty("paths").GetProperty("/api/search").GetProperty("post");

        Assert.True(search.GetProperty("security")[0].TryGetProperty("Bearer", out _));
        Assert.True(search.GetProperty("responses").TryGetProperty("401", out _));
    }

    [Fact]
    public async Task SearchRequest_has_the_structured_filters()
    {
        var properties = (await DocumentAsync()).GetProperty("components").GetProperty("schemas")
            .GetProperty("SearchRequest").GetProperty("properties");

        foreach (var name in new[] { "kind", "youngestViewer", "minEpisodes", "subtitles" })
            Assert.True(properties.TryGetProperty(name, out _), name);
    }

    [Fact]
    public async Task Me_operations_document_a_401()
    {
        var paths = (await DocumentAsync()).GetProperty("paths");

        Assert.True(paths.GetProperty("/api/account").GetProperty("get").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/account/preferences").GetProperty("put").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/account/services").GetProperty("get").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/account/services").GetProperty("put").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/account/filters").GetProperty("get").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/account/filters").GetProperty("put").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/account/favorites").GetProperty("get").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/titles/lookup").GetProperty("get").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/titles/taste-suggestions").GetProperty("get").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/account/reactions").GetProperty("get").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/account/reactions/{titleId}").GetProperty("put").GetProperty("responses").TryGetProperty("401", out _));
        Assert.True(paths.GetProperty("/api/account/reactions/{titleId}").GetProperty("delete").GetProperty("responses").TryGetProperty("401", out _));
    }
}
