using System.Text.Json;
using FlixFind.Ai.Embedding;
using FlixFind.Api.Search;

namespace FlixFind.Api.Tests.Search;

/// <summary>Answers every search text with the JSON it was given. Build the JSON with <see cref="Json"/>.</summary>
public sealed class FakeSearchIntentClient : ISearchIntentClient
{
    public string ReplyJson { get; set; } = Json();
    public int Calls { get; private set; }

    public Task<SearchIntentReply> ParseAsync(SearchIntentPrompt prompt, string userText, CancellationToken ct)
    {
        Calls++;
        return Task.FromResult(SearchIntentReply.Success(ReplyJson));
    }

    /// <summary>An answer with every property "not mentioned", then the given properties on top.</summary>
    public static string Json(params (string Field, object? Value)[] fields)
    {
        var answer = new Dictionary<string, object?>();
        foreach (var field in SearchIntentFields.All)
            answer[field] = field is "kind" or "year_min" or "year_max" or "max_runtime_minutes" or "max_seasons"
                or "series_finished" or "min_imdb_rating" or "sort" or "search_text"
                ? null
                : Array.Empty<string>();
        foreach (var (name, value) in fields) answer[name] = value;
        return JsonSerializer.Serialize(answer);
    }
}

/// <summary>Returns the vector it was given for each text, or fails when told to.</summary>
public sealed class FakeEmbeddingClient : IEmbeddingClient
{
    public Dictionary<string, float[]> Vectors { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool Fail { get; set; }
    public int Calls { get; private set; }
    public List<EmbeddingInputType> Types { get; } = [];

    public Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> inputs, EmbeddingInputType type, CancellationToken ct)
    {
        Calls++;
        Types.Add(type);
        if (Fail) throw new HttpRequestException("Voyage is down.");
        return Task.FromResult<IReadOnlyList<float[]>>([.. inputs.Select(i => Vectors[i])]);
    }
}
