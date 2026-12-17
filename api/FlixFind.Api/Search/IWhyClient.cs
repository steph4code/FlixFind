namespace FlixFind.Api.Search;

/// <summary>One title to explain, with what the model may say about it.</summary>
/// <param name="ClosestLiked">The title the person liked that this one is nearest to, or null when they have no taste yet.</param>
public sealed record WhyTitle(
    long TitleId, string Title, int? Year, string Kind, string? About, string[] Genres, string[] Themes, string? ClosestLiked,
    string[]? SharedTaste = null);

/// <summary>Everything the model is told: what the person asked for, what they like, and the titles to explain.</summary>
public sealed record WhyInput(
    string SearchText,
    IReadOnlyDictionary<string, string[]> Understood,
    string[] ReferenceTitles,
    string[] LikedTitles,
    IReadOnlyList<WhyTitle> Titles);

/// <summary>What one "why" call did. Saved with the search for debugging.</summary>
/// <param name="Calls">How many model calls the page took. Tokens are summed, the duration is the slowest call, the error joins the failures.</param>
public sealed record WhyCall(string Model, string Effort, long? InputTokens, long? OutputTokens, int DurationMs, string? Error, int Calls = 1)
{
    /// <summary>One call standing for several that ran at the same time.</summary>
    public static WhyCall Combine(IReadOnlyList<WhyCall> calls)
    {
        var first = calls[0];
        var errors = calls.Select(c => c.Error).Where(e => e is not null).Distinct().ToArray();
        return first with
        {
            InputTokens = calls.Sum(c => c.InputTokens ?? 0),
            OutputTokens = calls.Sum(c => c.OutputTokens ?? 0),
            DurationMs = calls.Max(c => c.DurationMs),
            Error = errors.Length == 0 ? null : string.Join(" ", errors),
            Calls = calls.Count,
        };
    }
}

/// <summary>The model's one-sentence reasons by title id (empty on failure) and how the call went.</summary>
public sealed record WhyReply(IReadOnlyDictionary<long, string> Whys, WhyCall Call)
{
    public static readonly IReadOnlyDictionary<long, string> None = new Dictionary<long, string>();
}

/// <summary>Asks the model why each title fits. Never throws for a model problem: a timeout, refusal or error is a reply with no reasons.</summary>
public interface IWhyClient
{
    Task<WhyReply> ExplainAsync(WhyInput input, CancellationToken ct);
}
