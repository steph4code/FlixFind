namespace FlixFind.Import.Classification;

/// <summary>One title to classify: its id (sent as the request's <c>custom_id</c>) and the facts to show the model.</summary>
public sealed record ClassificationRequest(long TitleId, string UserMessage);

public enum BatchState
{
    /// <summary>Still being processed.</summary>
    InProgress,

    /// <summary>Finished; results can be read.</summary>
    Ended,

    /// <summary>Anthropic has no such batch (for example, its results were deleted).</summary>
    Missing,
}

public enum BatchItemKind
{
    /// <summary>The model answered. See <see cref="BatchItem.StopReason"/>.</summary>
    Succeeded,
    Errored,
    Expired,
    Canceled,
}

/// <summary>One finished request in a batch, without any SDK types.</summary>
/// <param name="StopReason">Why the model stopped, such as "end_turn", "refusal", "max_tokens" or "pause_turn". Only for succeeded items.</param>
/// <param name="Text">The text of the last text block. Only for succeeded items that ended normally.</param>
public sealed record BatchItem(
    long TitleId,
    BatchItemKind Kind,
    string? StopReason = null,
    string? Text = null,
    string? RefusalCategory = null,
    string? Error = null);

/// <summary>The Message Batches API as the import uses it. Keeps SDK types out of the steps, and lets tests fake Anthropic.</summary>
public interface IClassificationClient
{
    /// <summary>Submits one batch and returns its id. Every request shares the prompt, schema and model.</summary>
    Task<string> CreateBatchAsync(
        ClassificationPrompt prompt, string model, IReadOnlyList<ClassificationRequest> requests, CancellationToken ct);

    Task<BatchState> GetBatchStateAsync(string batchId, CancellationToken ct);

    /// <summary>The results of an ended batch, in any order.</summary>
    IAsyncEnumerable<BatchItem> StreamResultsAsync(string batchId, CancellationToken ct);
}
