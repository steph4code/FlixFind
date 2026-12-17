using System.Net;
using System.Text;
using System.Text.Json;
using FlixFind.Import.Embedding;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tests.Embedding;

public sealed class VoyageEmbeddingClientTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, string?, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, string? Body)> Seen { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            Seen.Add((request, body));
            return respond(request, body);
        }
    }

    private static VoyageEmbeddingClient Client(StubHandler handler, int dimensions = 4) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.voyageai.com/v1/") },
            Options.Create(new VoyageOptions { ApiKey = "k", Model = "voyage-4", Dimensions = dimensions }));

    private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task Sends_model_input_type_and_dimension_and_returns_vectors_in_input_order()
    {
        // The API answers out of order; the client puts them back by index.
        var handler = new StubHandler((_, _) => Json("""
            {"data":[{"index":1,"embedding":[0,1,0,0]},{"index":0,"embedding":[1,0,0,0]}]}
            """));

        var vectors = await Client(handler).EmbedAsync(["a", "b"], EmbeddingInputType.Document, default);

        Assert.Equal([1f, 0, 0, 0], vectors[0]);
        Assert.Equal([0f, 1, 0, 0], vectors[1]);

        var (request, body) = Assert.Single(handler.Seen);
        Assert.Equal("https://api.voyageai.com/v1/embeddings", request.RequestUri!.ToString());
        using var json = JsonDocument.Parse(body!);
        Assert.Equal("voyage-4", json.RootElement.GetProperty("model").GetString());
        Assert.Equal("document", json.RootElement.GetProperty("input_type").GetString());
        Assert.Equal(4, json.RootElement.GetProperty("output_dimension").GetInt32());
        Assert.Equal(2, json.RootElement.GetProperty("input").GetArrayLength());
    }

    [Fact]
    public async Task A_query_is_sent_as_a_query()
    {
        var handler = new StubHandler((_, _) => Json("""{"data":[{"index":0,"embedding":[1,0,0,0]}]}"""));
        await Client(handler).EmbedAsync(["love in space"], EmbeddingInputType.Query, default);

        using var json = JsonDocument.Parse(handler.Seen[0].Body!);
        Assert.Equal("query", json.RootElement.GetProperty("input_type").GetString());
    }

    [Fact]
    public async Task No_inputs_makes_no_request()
    {
        var handler = new StubHandler((_, _) => throw new InvalidOperationException("should not be called"));
        Assert.Empty(await Client(handler).EmbedAsync([], EmbeddingInputType.Document, default));
        Assert.Empty(handler.Seen);
    }

    [Fact]
    public async Task An_error_status_throws()
    {
        var handler = new StubHandler((_, _) => Json("{}", HttpStatusCode.Unauthorized));
        await Assert.ThrowsAsync<HttpRequestException>(() => Client(handler).EmbedAsync(["a"], EmbeddingInputType.Document, default));
    }

    [Fact]
    public async Task A_wrong_count_or_size_throws()
    {
        var wrongCount = new StubHandler((_, _) => Json("""{"data":[{"index":0,"embedding":[1,0,0,0]}]}"""));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Client(wrongCount).EmbedAsync(["a", "b"], EmbeddingInputType.Document, default));

        var wrongSize = new StubHandler((_, _) => Json("""{"data":[{"index":0,"embedding":[1,0]}]}"""));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Client(wrongSize).EmbedAsync(["a"], EmbeddingInputType.Document, default));
    }

    [Fact]
    public async Task The_auth_handler_adds_the_bearer_key()
    {
        var inner = new StubHandler((_, _) => Json("""{"data":[{"index":0,"embedding":[1,0,0,0]}]}"""));
        var auth = new VoyageAuthHandler(Options.Create(new VoyageOptions { ApiKey = "secret" })) { InnerHandler = inner };
        var client = new VoyageEmbeddingClient(
            new HttpClient(auth) { BaseAddress = new Uri("https://api.voyageai.com/v1/") },
            Options.Create(new VoyageOptions { ApiKey = "secret", Dimensions = 4 }));

        await client.EmbedAsync(["a"], EmbeddingInputType.Document, default);

        Assert.Equal("Bearer secret", inner.Seen[0].Request.Headers.Authorization!.ToString());
    }
}
