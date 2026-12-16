using System.Net;
using FlixFind.Tests.Shared;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class ProblemDetailsTests(PostgresFixture db) : IAsyncLifetime
{
    private readonly TestApiFactory _factory = new(db);

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task An_unknown_route_answers_with_problem_json()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/no-such-route");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
