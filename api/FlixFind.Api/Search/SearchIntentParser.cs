using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Search;

/// <summary>
/// Search text in, validated <see cref="SearchIntent"/> out: vocabulary, then prompt, then model, then mapper.
/// Never throws for a model problem; the worst case is a plain text search (<see cref="SearchIntent.IsFallback"/>).
/// </summary>
public sealed class SearchIntentParser(
    ISearchVocabularyProvider vocabularyProvider,
    ISearchIntentClient client,
    SearchIntentMapper mapper,
    IMemoryCache cache,
    IOptions<SearchOptions> options,
    ILogger<SearchIntentParser> logger)
{
    private const string PromptCacheKey = "search:prompt";

    public async Task<SearchIntent> ParseAsync(string? text, CancellationToken ct)
    {
        var opts = options.Value;
        var normalized = Normalize(text, opts.MaxQueryLength);
        if (normalized.Length == 0) return SearchIntent.Fallback("");

        var prompt = await GetPromptAsync(ct);
        var key = $"search:intent:{prompt.Version}:{normalized.ToLowerInvariant()}";
        if (cache.TryGetValue(key, out SearchIntent? cached) && cached is not null) return cached;

        var reply = await client.ParseAsync(prompt, normalized, ct);
        if (reply.Json is null)
        {
            logger.LogWarning("Search intent fell back to plain text: {Reason}", reply.FailureReason);
            return SearchIntent.Fallback(normalized);
        }

        var intent = mapper.Map(reply.Json, prompt.Vocabulary, normalized);

        // A fallback is not cached: a timeout or a bad answer should not stick for an hour.
        if (!intent.IsFallback)
            cache.Set(key, intent, TimeSpan.FromMinutes(opts.IntentCacheMinutes));

        return intent;
    }

    /// <summary>
    /// The prompt is rebuilt only when the vocabulary was reloaded. It keeps the vocabulary it was built from, so the
    /// mapper always validates against the lists the model saw.
    /// </summary>
    private async Task<SearchIntentPrompt> GetPromptAsync(CancellationToken ct)
    {
        var vocabulary = await vocabularyProvider.GetAsync(ct);
        if (cache.TryGetValue(PromptCacheKey, out SearchIntentPrompt? prompt) && ReferenceEquals(prompt?.Vocabulary, vocabulary))
            return prompt!;

        prompt = SearchIntentPromptBuilder.Build(vocabulary);
        cache.Set(PromptCacheKey, prompt, TimeSpan.FromMinutes(options.Value.VocabularyCacheMinutes));
        return prompt;
    }

    /// <summary>Trims, collapses runs of whitespace and cuts to the length limit, so "Dark  shows " and "dark shows" share a cache entry.</summary>
    public static string Normalize(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var sb = new StringBuilder(Math.Min(text.Length, maxLength));
        var pendingSpace = false;
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch) || char.IsControl(ch))
            {
                pendingSpace = sb.Length > 0;
                continue;
            }

            if (pendingSpace) sb.Append(' ');
            pendingSpace = false;
            sb.Append(ch);
            if (sb.Length >= maxLength) break;
        }

        return sb.ToString().TrimEnd();
    }
}
