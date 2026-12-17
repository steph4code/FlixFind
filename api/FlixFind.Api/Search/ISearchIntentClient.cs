namespace FlixFind.Api.Search;

/// <summary>The model's answer to one search text. Exactly one of the two is set.</summary>
public sealed record SearchIntentReply(string? Json, string? FailureReason)
{
    public static SearchIntentReply Success(string json) => new(json, null);
    public static SearchIntentReply Failure(string reason) => new(null, reason);
}

/// <summary>Asks the model what a search text means. Never throws for a model problem: a timeout, refusal or error is a failure reply.</summary>
public interface ISearchIntentClient
{
    Task<SearchIntentReply> ParseAsync(SearchIntentPrompt prompt, string userText, CancellationToken ct);
}
