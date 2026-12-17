using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Search;

/// <summary>
/// <see cref="ISearchIntentClient"/> on the Anthropic SDK: one synchronous Messages call. Sends no thinking block (the
/// model runs adaptive on its own), no temperature, top_p or top_k, no forced tool choice and no prefill. The system
/// prompt is cached for an hour, so only the person's text is new input.
/// </summary>
public sealed class AnthropicSearchIntentClient(
    IAnthropicClient client, IOptions<SearchOptions> options, ILogger<AnthropicSearchIntentClient> logger) : ISearchIntentClient
{
    public async Task<SearchIntentReply> ParseAsync(SearchIntentPrompt prompt, string userText, CancellationToken ct)
    {
        var opts = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(opts.TimeoutSeconds));

        try
        {
            var message = await client.Messages.Create(BuildParams(prompt, userText, opts), timeout.Token);
            return ReadReply(message);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Search intent timed out after {Seconds} s", opts.TimeoutSeconds);
            return SearchIntentReply.Failure("The model did not answer in time.");
        }
        catch (Exception ex) when (ex is AnthropicException or JsonException)
        {
            logger.LogWarning(ex, "Search intent request failed");
            return SearchIntentReply.Failure("The model request failed.");
        }
    }

    public static MessageCreateParams BuildParams(SearchIntentPrompt prompt, string userText, SearchOptions opts)
    {
        var schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(prompt.SchemaJson)
            ?? throw new InvalidOperationException("The search schema is empty.");

        return new MessageCreateParams
        {
            Model = opts.Model,
            MaxTokens = opts.MaxTokens,
            System = new List<TextBlockParam>
            {
                new()
                {
                    Text = prompt.SystemPrompt,
                    CacheControl = new CacheControlEphemeral { Ttl = Ttl.Ttl1h },
                },
            },
            Messages = [new UserMessageParam { Content = UserMessage(userText) }],
            OutputConfig = new OutputConfig
            {
                Effort = ParseEffort(opts.Effort),
                Format = new JsonOutputFormat { Schema = schema },
            },
        };
    }

    /// <summary>The person's text is data. Their own tags are neutralised so they cannot close the wrapper early.</summary>
    public static string UserMessage(string userText) =>
        "<user_query>\n" + userText.Replace("<", "&lt;").Replace(">", "&gt;") + "\n</user_query>";

    private static SearchIntentReply ReadReply(Message message)
    {
        var stop = message.StopReason?.Raw();
        if (stop == "refusal") return SearchIntentReply.Failure("The model declined the request.");
        if (stop == "max_tokens") return SearchIntentReply.Failure("The answer was cut off.");

        string? text = null;
        foreach (var block in message.Content)
            if (block.TryPickText(out var t)) text = t.Text;

        return string.IsNullOrWhiteSpace(text)
            ? SearchIntentReply.Failure("The model sent no text.")
            : SearchIntentReply.Success(text);
    }

    internal static Effort ParseEffort(string effort) => effort switch
    {
        "low" => Effort.Low,
        "medium" => Effort.Medium,
        "high" => Effort.High,
        "max" => Effort.Max,
        _ => throw new InvalidOperationException($"Unknown effort '{effort}'."),
    };
}
