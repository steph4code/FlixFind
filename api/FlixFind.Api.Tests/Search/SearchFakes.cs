using System.Text.Json;
using FlixFind.Ai.Embedding;
using FlixFind.Api.Search;

namespace FlixFind.Api.Tests.Search;

/// <summary>Answers every search text with the JSON it was given. Build the JSON with <see cref="Json"/>.</summary>
public sealed class FakeSearchIntentClient : ISearchIntentClient
{
    public string ReplyJson { get; set; } = Json();
    public int Calls { get; private set; }

    /// <summary>Answers for particular texts, for a search that reads more than one text. Any other text gets <see cref="ReplyJson"/>.</summary>
    public Dictionary<string, string> RepliesByText { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Task<SearchIntentReply> ParseAsync(SearchIntentPrompt prompt, string userText, CancellationToken ct)
    {
        Calls++;
        return Task.FromResult(SearchIntentReply.Success(RepliesByText.GetValueOrDefault(userText, ReplyJson)));
    }

    /// <summary>An answer with every property "not mentioned" (0, "", "any" or []), then the given properties on top.</summary>
    public static string Json(params (string Field, object? Value)[] fields)
    {
        var answer = new Dictionary<string, object?>();
        foreach (var field in SearchIntentFields.All)
            answer[field] = field switch
            {
                "kind" or "sort" or "series_finished" => "any",
                "year_min" or "year_max" or "max_runtime_minutes" or "max_seasons" or "min_imdb_rating" => 0,
                "search_text" => "",
                _ => Array.Empty<string>(),
            };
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

/// <summary>Writes "Why: {title}" for every title it is given, or fails when told to. Remembers what it was asked.</summary>
public sealed class FakeWhyClient : IWhyClient
{
    public bool Fail { get; set; }
    public List<WhyInput> Inputs { get; } = [];

    public Task<WhyReply> ExplainAsync(WhyInput input, CancellationToken ct)
    {
        Inputs.Add(input);
        if (Fail)
            return Task.FromResult(new WhyReply(WhyReply.None, new WhyCall("fake", "low", null, null, 1, "The model request failed.")));

        var whys = input.Titles.ToDictionary(t => t.TitleId, t => $"Why: {t.Title}");
        return Task.FromResult(new WhyReply(whys, new WhyCall("fake", "low", 10, 5, 1, null)));
    }
}
