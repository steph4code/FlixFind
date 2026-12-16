using System.Runtime.CompilerServices;
using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Anthropic.Models.Messages.Batches;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Classification;

/// <summary>
/// <see cref="IClassificationClient"/> on the Anthropic SDK. Sends only what a batch may carry: no thinking block
/// (the model runs adaptive on its own), no temperature, top_p or top_k, no forced tool choice, no prefill, and no
/// fallbacks, which batches reject. The system prompt is cached for an hour, so requests in a batch can share it.
/// </summary>
public sealed class AnthropicClassificationClient(
    IAnthropicClient client, IOptions<ClassificationOptions> options) : IClassificationClient
{
    public async Task<string> CreateBatchAsync(
        ClassificationPrompt prompt, string model, IReadOnlyList<ClassificationRequest> requests, CancellationToken ct)
    {
        var opts = options.Value;
        var schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(prompt.SchemaJson)
            ?? throw new InvalidOperationException("The classification schema is empty.");

        var batch = await client.Messages.Batches.Create(new BatchCreateParams
        {
            Requests = requests.Select(r => new Request
            {
                CustomID = r.TitleId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Params = BuildParams(prompt, model, schema, r.UserMessage, opts),
            }).ToList(),
        }, ct);
        return batch.ID;
    }

    private static Params BuildParams(
        ClassificationPrompt prompt, string model, Dictionary<string, JsonElement> schema, string userMessage, ClassificationOptions opts)
    {
        var p = new Params
        {
            Model = model,
            MaxTokens = opts.MaxTokens,
            System = new List<TextBlockParam>
            {
                new()
                {
                    Text = prompt.SystemPrompt,
                    CacheControl = new CacheControlEphemeral { Ttl = Ttl.Ttl1h },
                },
            },
            Messages = [new UserMessageParam { Content = userMessage }],
            OutputConfig = new OutputConfig
            {
                Effort = ParseEffort(opts.Effort),
                Format = new JsonOutputFormat { Schema = schema },
            },
        };

        if (opts.WebSearch.Enabled)
            p = p with { Tools = [new WebSearchTool20250305 { MaxUses = opts.WebSearch.MaxUses }] };

        return p;
    }

    private static Effort ParseEffort(string effort) => effort switch
    {
        "low" => Effort.Low,
        "medium" => Effort.Medium,
        "high" => Effort.High,
        "max" => Effort.Max,
        _ => throw new InvalidOperationException($"Unknown effort '{effort}'."),
    };

    public async Task<BatchState> GetBatchStateAsync(string batchId, CancellationToken ct)
    {
        try
        {
            var batch = await client.Messages.Batches.Retrieve(batchId, cancellationToken: ct);
            return batch.ProcessingStatus == ProcessingStatus.Ended ? BatchState.Ended : BatchState.InProgress;
        }
        catch (AnthropicNotFoundException)
        {
            return BatchState.Missing;
        }
    }

    public async IAsyncEnumerable<BatchItem> StreamResultsAsync(string batchId, [EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var item in client.Messages.Batches.ResultsStreaming(batchId, cancellationToken: ct))
        {
            if (!long.TryParse(item.CustomID, out var titleId)) continue;

            if (item.Result.TryPickSucceeded(out var ok))
                yield return ToItem(titleId, ok.Message);
            else if (item.Result.TryPickErrored(out var errored))
                yield return new BatchItem(titleId, BatchItemKind.Errored, Error: DescribeError(errored));
            else if (item.Result.TryPickExpired(out _))
                yield return new BatchItem(titleId, BatchItemKind.Expired, Error: "The batch expired before this request ran.");
            else
                yield return new BatchItem(titleId, BatchItemKind.Canceled, Error: "The request was canceled.");
        }
    }

    private static BatchItem ToItem(long titleId, Message message)
    {
        var stop = message.StopReason?.Raw();
        // With web search the answer is the last text block: earlier ones are the model narrating its searches.
        string? text = null;
        foreach (var block in message.Content)
            if (block.TryPickText(out var t)) text = t.Text;

        string? category = null;
        try
        {
            category = message.StopDetails?.Category.Raw();
        }
        catch (AnthropicInvalidDataException)
        {
            // A refusal without a category: still a refusal.
        }

        return new BatchItem(titleId, BatchItemKind.Succeeded, stop, text, category);
    }

    private static string DescribeError(MessageBatchErroredResult errored) =>
        errored.Error.RawData.TryGetValue("error", out var e) ? e.ToString() : "Unknown error.";
}
