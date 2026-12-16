using System.Text;

namespace FlixFind.Import.Classification;

/// <summary>Splits requests into batches that stay inside the Message Batches limits.</summary>
public static class ClassificationBatchPlanner
{
    public const int MaxRequestsPerBatch = 100_000;
    public const long MaxBytesPerBatch = 256L * 1024 * 1024;

    /// <summary>JSON wrapping around each request: ids, keys, the model name and the output settings.</summary>
    private const int RequestOverheadBytes = 1024;

    /// <summary>
    /// Every request repeats the system prompt and the schema, so a batch holds far fewer than 100,000 requests
    /// once the vocabulary is rendered. The size is counted, not guessed, and kept under the limit.
    /// </summary>
    public static List<List<ClassificationRequest>> Split(
        IReadOnlyList<ClassificationRequest> requests, ClassificationPrompt prompt,
        int maxRequests = MaxRequestsPerBatch, long maxBytes = MaxBytesPerBatch)
    {
        var shared = Encoding.UTF8.GetByteCount(prompt.SystemPrompt) + Encoding.UTF8.GetByteCount(prompt.SchemaJson) + RequestOverheadBytes;
        var batches = new List<List<ClassificationRequest>>();
        var current = new List<ClassificationRequest>();
        long bytes = 0;

        foreach (var request in requests)
        {
            var size = shared + Encoding.UTF8.GetByteCount(request.UserMessage);
            if (current.Count > 0 && (current.Count >= maxRequests || bytes + size > maxBytes))
            {
                batches.Add(current);
                current = [];
                bytes = 0;
            }

            current.Add(request);
            bytes += size;
        }

        if (current.Count > 0) batches.Add(current);
        return batches;
    }
}
