using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Classification;

/// <summary>
/// Sends the most-voted titles that are not classified yet to Anthropic as batches. Runs after the collect step,
/// so each night collects first and then submits. A later run collects what this one sends.
/// </summary>
public sealed class SubmitClassificationStep(
    IClassificationClient client,
    ClassificationAudit audit,
    IServiceScopeFactory scopes,
    IOptions<ClassificationOptions> options,
    TimeProvider time,
    ILogger<SubmitClassificationStep> logger) : IImportStep
{
    public string Name => "Submit classifications";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var opts = options.Value;
        var open = await audit.OpenBatchesAsync(ct);
        var failures = await audit.FailureHistoryAsync(ct);

        var skip = new HashSet<long>(open.SelectMany(b => b.TitleIds));
        skip.UnionWith(failures.Values.Where(f => f.Failures >= opts.MaxAttempts).Select(f => f.TitleId));

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();

        // Titles this run may classify. With an excluded country, a title that lists it among its origin countries is out,
        // and it doesn't count towards the target either.
        var eligible = db.Titles.AsNoTracking().Where(t => t.IsActive);
        if (ctx.ClassifyExcludeCountry is { } excluded)
            eligible = eligible.Where(t => !t.OriginCountries.Contains(excluded));

        int cap;
        if (ctx.ClassifyLimit is { } target)
        {
            // A total, not a per-run count: titles already classified or waiting in an open batch count towards it,
            // so running the same command again doesn't classify more.
            var classified = await eligible.CountAsync(t => t.FormatId != null, ct);
            var inFlightIds = open.Where(b => b.Kind == ClassificationBatch.Kinds.Classification).SelectMany(b => b.TitleIds).ToArray();
            var inFlight = await eligible.CountAsync(t => inFlightIds.Contains(t.TitleId), ct);
            cap = Math.Min(opts.MaxTitlesPerRun, target - classified - inFlight);
        }
        else
        {
            cap = ctx.Limit is { } limit ? Math.Min(opts.MaxTitlesPerRun, limit) : opts.MaxTitlesPerRun;
        }

        if (cap <= 0) return;

        var skipIds = skip.ToArray();
        var titles = await eligible
            .Where(t => t.FormatId == null && !skipIds.Contains(t.TitleId))
            .OrderByDescending(t => t.ImdbVotes ?? 0).ThenBy(t => t.TitleId)
            .Take(cap)
            .ToListAsync(ct);
        if (titles.Count == 0)
        {
            logger.LogInformation("No titles are waiting to be classified");
            return;
        }

        var ids = titles.Select(t => t.TitleId).ToArray();
        var credits = (await (
                from c in db.TitleCredits.AsNoTracking()
                join p in db.People.AsNoTracking() on c.PersonId equals p.PersonId
                where ids.Contains(c.TitleId)
                select new { c.TitleId, Credit = new CreditName(c.Role, p.Name, c.BillingOrder) })
            .ToListAsync(ct))
            .ToLookup(x => x.TitleId, x => x.Credit);

        var prompt = await scope.ServiceProvider.GetRequiredService<ClassificationPromptBuilder>()
            .BuildAsync(new ClassificationPromptOptions(WebSearch: false), ct);
        var promptVersion = string.IsNullOrWhiteSpace(opts.PromptVersion) ? prompt.Version : $"{opts.PromptVersion.Trim()} {prompt.Version}";

        // A title whose last attempt was refused goes to the fallback model, in its own batch.
        var groups = titles
            .GroupBy(t => failures.TryGetValue(t.TitleId, out var f) && f.LastWasRefusal ? opts.FallbackModel : opts.Model)
            .OrderBy(g => g.Key == opts.Model ? 0 : 1);

        foreach (var group in groups)
        {
            var requests = group
                .Select(t => new ClassificationRequest(t.TitleId, ClassificationUserMessage.Build(t, credits[t.TitleId].ToList())))
                .ToList();

            foreach (var chunk in ClassificationBatchPlanner.Split(requests, prompt))
            {
                ct.ThrowIfCancellationRequested();
                var batchId = await client.CreateBatchAsync(prompt, group.Key, chunk, ct);

                ctx.ClassificationBatches.Add(new ClassificationBatch
                {
                    ExternalId = batchId,
                    Kind = ClassificationBatch.Kinds.Classification,
                    Model = group.Key,
                    PromptVersion = promptVersion,
                    TitleIds = chunk.Select(r => r.TitleId).ToArray(),
                    Status = ClassificationBatch.Statuses.Open,
                });
                ctx.Stats.ClassificationSubmitted += chunk.Count;

                // Save at once: if the process dies now, the next run can still collect this batch.
                await audit.SaveRunAsync(ctx, ct);
                logger.LogInformation("Submitted classification batch {BatchId}: {Count} titles on {Model}", batchId, chunk.Count, group.Key);
            }
        }
    }
}
