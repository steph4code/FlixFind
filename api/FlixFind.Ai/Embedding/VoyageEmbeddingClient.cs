using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Embedding;

/// <summary>Calls Voyage's REST API (there is no official .NET SDK). Retries and auth are handled by the pipeline set up in AddVoyage.</summary>
public sealed class VoyageEmbeddingClient(HttpClient http, IOptions<VoyageOptions> options) : IEmbeddingClient
{
    public async Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> inputs, EmbeddingInputType type, CancellationToken ct)
    {
        if (inputs.Count == 0) return [];
        var opts = options.Value;

        var body = new EmbeddingRequest(
            inputs, opts.Model, type == EmbeddingInputType.Query ? "query" : "document", opts.Dimensions, "float");
        using var response = await http.PostAsJsonAsync("embeddings", body, ct);
        response.EnsureSuccessStatusCode();

        var parsed = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(ct)
            ?? throw new InvalidOperationException("Voyage returned an empty response.");

        // Order by index so the result lines up with the inputs whatever order the API used.
        var vectors = parsed.Data.OrderBy(d => d.Index).Select(d => d.Embedding).ToList();
        if (vectors.Count != inputs.Count || vectors.Any(v => v.Length != opts.Dimensions))
            throw new InvalidOperationException(
                $"Voyage returned {vectors.Count} vectors for {inputs.Count} inputs, or vectors of the wrong size (expected {opts.Dimensions}).");
        return vectors;
    }

    private sealed record EmbeddingRequest(
        [property: JsonPropertyName("input")] IReadOnlyList<string> Input,
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("input_type")] string InputType,
        [property: JsonPropertyName("output_dimension")] int OutputDimension,
        [property: JsonPropertyName("output_dtype")] string OutputDtype);

    private sealed record EmbeddingResponse([property: JsonPropertyName("data")] List<EmbeddingItem> Data);

    private sealed record EmbeddingItem(
        [property: JsonPropertyName("index")] int Index,
        [property: JsonPropertyName("embedding")] float[] Embedding);
}

public sealed class VoyageAuthHandler(IOptions<VoyageOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ApiKey);
        return base.SendAsync(request, ct);
    }
}
