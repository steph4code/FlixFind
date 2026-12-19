using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Classification;

/// <summary>
/// The second pass. Sends classified titles that still have "unknown" content warnings to Anthropic as a batch with
/// web search on and a schema for the warnings alone. Search is kept out of the classification request because the
/// search tool plus the full schema is too large for the API to compile. Does nothing unless web search is enabled.
/// </summary>
public sealed class SubmitWarningCheckStep(
    IClassificationClient client,
    ClassificationAudit audit,
    IServiceScopeFactory scopes,
    IOptions<ClassificationOptions> options,
    ILogger<SubmitWarningCheckStep> logger) : IImportStep
{
    public string Name => "Submit warning checks";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var opts = options.Value;
        if (!opts.WebSearch.Enabled) return;

        var cap = ctx.ClassifyCount is { } count ? Math.Min(opts.WebSearch.MaxTitlesPerRun, count) : opts.WebSearch.MaxTitlesPerRun;
        if (cap <= 0) return;

        var open = await audit.OpenBatchesAsync(ct);
        var failures = await audit.FailureHistoryAsync(ClassificationBatch.Kinds.Warnings, ct);

        var skip = new HashSet<long>(open.SelectMany(b => b.TitleIds));
        skip.UnionWith(failures.Values.Where(f => f.Failures >= opts.MaxAttempts).Select(f => f.TitleId));

        var candidates = (await audit.WarningCandidatesAsync(ct)).Where(c => !skip.Contains(c.TitleId)).ToDictionary(c => c.TitleId);
        if (candidates.Count == 0)
        {
            logger.LogInformation("No titles are waiting for a warning check");
            return;
        }

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();

        var prompt = await scope.ServiceProvider.GetRequiredService<ClassificationPromptBuilder>().BuildWarningCheckAsync(ct);
        var active = prompt.Vocabulary.Warnings.Select(w => w.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var candidateIds = candidates.Keys.ToArray();
        var titles = await db.Titles.AsNoTracking()
            .Where(t => t.IsActive && t.FormatId != null && candidateIds.Contains(t.TitleId))
            .OrderByDescending(t => t.ImdbVotes ?? 0).ThenBy(t => t.TitleId)
            .Take(cap)
            .ToListAsync(ct);
        if (titles.Count == 0) return;

        var ids = titles.Select(t => t.TitleId).ToArray();
        var credits = (await (
                from c in db.TitleCredits.AsNoTracking()
                join p in db.People.AsNoTracking() on c.PersonId equals p.PersonId
                where ids.Contains(c.TitleId)
                select new { c.TitleId, Credit = new CreditName(c.Role, p.Name, c.BillingOrder) })
            .ToListAsync(ct))
            .ToLookup(x => x.TitleId, x => x.Credit);

        // Ask only about warnings that are still in the vocabulary, in vocabulary order so the message is stable.
        var requests = new List<ClassificationRequest>();
        foreach (var t in titles)
        {
            var unknown = candidates[t.TitleId].UnknownSlugs.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var slugs = prompt.Vocabulary.Warnings.Select(w => w.Slug).Where(unknown.Contains).ToList();
            if (slugs.Count > 0)
                requests.Add(new ClassificationRequest(t.TitleId, ClassificationUserMessage.Build(t, credits[t.TitleId].ToList(), slugs)));
        }

        if (requests.Count == 0) return;

        var promptVersion = string.IsNullOrWhiteSpace(opts.PromptVersion) ? prompt.Version : $"{opts.PromptVersion.Trim()} {prompt.Version}";

        foreach (var chunk in ClassificationBatchPlanner.Split(requests, prompt))
        {
            ct.ThrowIfCancellationRequested();
            var batchId = await client.CreateBatchAsync(prompt, opts.Model, chunk, ct);

            ctx.ClassificationBatches.Add(new ClassificationBatch
            {
                ExternalId = batchId,
                Kind = ClassificationBatch.Kinds.Warnings,
                Model = opts.Model,
                PromptVersion = promptVersion,
                TitleIds = chunk.Select(r => r.TitleId).ToArray(),
                Status = ClassificationBatch.Statuses.Open,
            });
            ctx.Stats.WarningChecksSubmitted += chunk.Count;

            // Save at once: if the process dies now, the next run can still collect this batch.
            await audit.SaveRunAsync(ctx, ct);
            logger.LogInformation("Submitted warning-check batch {BatchId}: {Count} titles on {Model}", batchId, chunk.Count, opts.Model);
        }
    }
}
