using System.Net;
using FlixFind.Tests.Shared;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class HealthCheckTests(PostgresFixture db) : IAsyncLifetime
{
    private readonly TestApiFactory _factory = new(db);

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Healthz_answers_200_without_signing_in()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/healthz");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Healthz_is_not_in_the_openapi_document()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetStringAsync("/openapi/v1.json");

        Assert.DoesNotContain("healthz", document);
    }
}
