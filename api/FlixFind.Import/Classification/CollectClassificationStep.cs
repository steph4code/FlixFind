using FlixFind.Ai.Classification;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Classification;

/// <summary>
/// Collects the batches earlier runs submitted. For each one that has ended, reads its results (in any order),
/// saves the answers to the titles, and records every outcome on this run. Collecting a batch twice changes
/// nothing: a title's rows are replaced, and titles that already have a result from the batch are skipped.
/// </summary>
public sealed class CollectClassificationStep(
    IClassificationClient client,
    ClassificationAudit audit,
    IServiceScopeFactory scopes,
    IOptions<CatalogImportOptions> importOptions,
    TimeProvider time,
    ILogger<CollectClassificationStep> logger) : IImportStep
{
    public string Name => "Collect classifications";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var open = await audit.OpenBatchesAsync(ct);
        if (open.Count == 0) return;

        await using var scope = scopes.CreateAsyncScope();
        var vocabulary = await ClassificationVocabulary.LoadAsync(
            scope.ServiceProvider.GetRequiredService<FlixFindDbContext>(), ct);
        var mapper = scope.ServiceProvider.GetRequiredService<ClassificationResultMapper>();

        foreach (var batch in open)
        {
            ct.ThrowIfCancellationRequested();
            var state = await client.GetBatchStateAsync(batch.ExternalId, ct);
            switch (state)
            {
                case BatchState.InProgress:
                    logger.LogInformation("Classification batch {BatchId} is still processing", batch.ExternalId);
                    continue;

                case BatchState.Missing:
                    logger.LogWarning("Classification batch {BatchId} no longer exists at Anthropic", batch.ExternalId);
                    foreach (var titleId in batch.TitleIds)
                    {
                        if (batch.Kind == ClassificationBatch.Kinds.Warnings)
                            RecordWarningFailure(ctx, batch, titleId, "The batch no longer exists at Anthropic.");
                        else
                            Record(ctx, batch, titleId, null, "The batch no longer exists at Anthropic.");
                    }
                    break;

                default:
                    if (batch.Kind == ClassificationBatch.Kinds.Warnings)
                        await CollectWarningsAsync(ctx, batch, vocabulary, mapper, ct);
                    else
                        await CollectAsync(ctx, batch, vocabulary, mapper, ct);
                    break;
            }

            await audit.SaveRunAsync(ctx, ct);
            await audit.MarkEndedAsync(batch, time.GetUtcNow(), ct);
        }
    }

    private async Task CollectAsync(
        ImportContext ctx, OpenBatch batch, ClassificationVocabulary vocabulary, ClassificationResultMapper mapper, CancellationToken ct)
    {
        var handled = await audit.HandledTitlesAsync(batch.ExternalId, ct);
        var seen = new HashSet<long>(handled);
        var page = new List<(BatchItem Item, ClassifiedTitle? Title, string? Failure)>();

        await foreach (var item in client.StreamResultsAsync(batch.ExternalId, ct))
        {
            if (!seen.Add(item.TitleId)) continue;

            var (title, failure) = Interpret(item, vocabulary, mapper);
            page.Add((item, title, failure));
            if (page.Count >= importOptions.Value.BatchSize)
                await FlushAsync(ctx, batch, page, ct);
        }

        // Anything the batch was meant to cover but never returned counts as a failed attempt.
        foreach (var titleId in batch.TitleIds.Where(id => !seen.Contains(id)))
            page.Add((new BatchItem(titleId, BatchItemKind.Errored), null, "The batch returned no result for this title."));

        await FlushAsync(ctx, batch, page, ct);
    }

    /// <summary>Collects a warning-check batch: adds the warnings the search found, never removes or changes anything else.</summary>
    private async Task CollectWarningsAsync(
        ImportContext ctx, OpenBatch batch, ClassificationVocabulary vocabulary, ClassificationResultMapper mapper, CancellationToken ct)
    {
        var seen = new HashSet<long>(await audit.HandledTitlesAsync(batch.ExternalId, ct));
        var asked = (await audit.WarningCandidatesAsync(ct)).ToDictionary(c => c.TitleId, c => c.UnknownSlugs);
        var page = new List<(BatchItem Item, WarningCheck? Check, string? Failure)>();

        await foreach (var item in client.StreamResultsAsync(batch.ExternalId, ct))
        {
            if (!seen.Add(item.TitleId)) continue;

            page.Add(asked.TryGetValue(item.TitleId, out var slugs)
                ? InterpretWarnings(item, slugs, vocabulary, mapper)
                : (item, null, "The title no longer has unknown warnings."));
            if (page.Count >= importOptions.Value.BatchSize)
                await FlushWarningsAsync(ctx, batch, page, ct);
        }

        foreach (var titleId in batch.TitleIds.Where(id => !seen.Contains(id)))
            page.Add((new BatchItem(titleId, BatchItemKind.Errored), null, "The batch returned no result for this title."));

        await FlushWarningsAsync(ctx, batch, page, ct);
    }

    private static (BatchItem Item, WarningCheck? Check, string? Failure) InterpretWarnings(
        BatchItem item, string[] requested, ClassificationVocabulary vocabulary, ClassificationResultMapper mapper)
    {
        if (item.Kind != BatchItemKind.Succeeded)
            return (item, null, item.Error ?? item.Kind.ToString());

        switch (item.StopReason)
        {
            case "end_turn":
                if (string.IsNullOrWhiteSpace(item.Text))
                    return (item, null, "The model finished without any text.");
                var outcome = mapper.MapWarnings(item.Text, vocabulary, requested, item.TitleId);
                return outcome.Succeeded ? (item, outcome.Check, null) : (item, null, outcome.FailureReason);
            case "refusal":
                return (item, null, "The model refused.");
            case "pause_turn":
                return (item, null, "The search turn paused, and a batch cannot resume it.");
            default:
                return (item, null, $"The model stopped early ({item.StopReason ?? "no reason given"}).");
        }
    }

    private async Task FlushWarningsAsync(
        ImportContext ctx, OpenBatch batch, List<(BatchItem Item, WarningCheck? Check, string? Failure)> page, CancellationToken ct)
    {
        if (page.Count == 0) return;

        var saved = await SaveWarningsAsync(page.Where(p => p.Check is not null).Select(p => (p.Item.TitleId, p.Check!)).ToList(), ct);

        foreach (var (item, check, failure) in page)
        {
            if (check is not null && saved.Contains(item.TitleId))
            {
                ctx.Stats.WarningChecksCollected++;
                ctx.Stats.WarningsFound += check.FoundIds.Count;
                ctx.ClassificationResults.Add(new ClassificationResult
                {
                    TitleId = item.TitleId,
                    Kind = ClassificationBatch.Kinds.Warnings,
                    BatchId = batch.ExternalId,
                    Status = ClassificationResult.Statuses.Succeeded,
                    Model = batch.Model,
                    PromptVersion = batch.PromptVersion,
                    Issues = check.Issues.ToArray(),
                    Warnings = check.Audit
                        .Select(w => new ClassificationWarningAudit { Slug = w.Slug, Status = w.Status, Note = w.Note, Source = w.Source })
                        .ToList(),
                });
            }
            else
            {
                RecordWarningFailure(ctx, batch, item.TitleId, failure ?? "The title no longer exists.",
                    item.RefusalCategory ?? (item.StopReason == "refusal" ? "unknown" : null));
            }
        }

        page.Clear();
        await audit.SaveRunAsync(ctx, ct);
    }

    /// <summary>Failed warning checks are kept apart from classification failures, in the stats and in the attempt count.</summary>
    private static void RecordWarningFailure(ImportContext ctx, OpenBatch batch, long titleId, string error, string? refusalCategory = null) =>
        ctx.ClassificationResults.Add(new ClassificationResult
        {
            TitleId = titleId,
            Kind = ClassificationBatch.Kinds.Warnings,
            BatchId = batch.ExternalId,
            Status = ClassificationResult.Statuses.Failed,
            Model = batch.Model,
            PromptVersion = batch.PromptVersion,
            Error = error,
            RefusalCategory = refusalCategory,
        });

    /// <summary>Adds the found warnings a title does not have yet. Never deletes a row, so a re-run gives the same rows.</summary>
    private async Task<HashSet<long>> SaveWarningsAsync(List<(long TitleId, WarningCheck Check)> answers, CancellationToken ct)
    {
        if (answers.Count == 0) return [];

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
        var ids = answers.Select(a => a.TitleId).ToArray();

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var existing = (await db.Titles.Where(t => ids.Contains(t.TitleId)).Select(t => t.TitleId).ToListAsync(ct)).ToHashSet();
        var have = (await db.TitleContentWarnings.Where(x => ids.Contains(x.TitleId))
                .Select(x => new { x.TitleId, x.ContentWarningId }).ToListAsync(ct))
            .Select(x => (x.TitleId, x.ContentWarningId)).ToHashSet();

        foreach (var (titleId, check) in answers)
        {
            if (!existing.Contains(titleId)) continue;
            foreach (var warningId in check.FoundIds.Distinct().Where(w => !have.Contains((titleId, w))))
                db.TitleContentWarnings.Add(new TitleContentWarning { TitleId = titleId, ContentWarningId = warningId });
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return existing;
    }

    private static (ClassifiedTitle? Title, string? Failure) Interpret(
        BatchItem item, ClassificationVocabulary vocabulary, ClassificationResultMapper mapper)
    {
        if (item.Kind != BatchItemKind.Succeeded)
            return (null, item.Error ?? item.Kind.ToString());

        switch (item.StopReason)
        {
            case "end_turn":
                if (string.IsNullOrWhiteSpace(item.Text))
                    return (null, "The model finished without any text.");
                var outcome = mapper.Map(item.Text, vocabulary, item.TitleId);
                return outcome.Succeeded ? (outcome.Title, null) : (null, outcome.FailureReason);
            case "refusal":
                return (null, "The model refused.");
            default:
                return (null, $"The model stopped early ({item.StopReason ?? "no reason given"}).");
        }
    }

    /// <summary>Saves a page's successes in one transaction, then records every outcome and the run's audit rows.</summary>
    private async Task FlushAsync(
        ImportContext ctx, OpenBatch batch,
        List<(BatchItem Item, ClassifiedTitle? Title, string? Failure)> page, CancellationToken ct)
    {
        if (page.Count == 0) return;

        var saved = await SaveTitlesAsync(page.Where(p => p.Title is not null).Select(p => (p.Item.TitleId, p.Title!)).ToList(), ct);

        foreach (var (item, title, failure) in page)
        {
            if (title is not null && saved.Contains(item.TitleId))
                Record(ctx, batch, item.TitleId, title, null);
            else
                Record(ctx, batch, item.TitleId, null, failure ?? "The title no longer exists.", item.RefusalCategory
                    ?? (item.StopReason == "refusal" ? "unknown" : null));
        }

        page.Clear();
        await audit.SaveRunAsync(ctx, ct);
    }

    private async Task<HashSet<long>> SaveTitlesAsync(List<(long TitleId, ClassifiedTitle Result)> answers, CancellationToken ct)
    {
        if (answers.Count == 0) return [];

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
        var ids = answers.Select(a => a.TitleId).ToArray();
        var now = time.GetUtcNow();

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var titles = await db.Titles.Where(t => ids.Contains(t.TitleId)).ToDictionaryAsync(t => t.TitleId, ct);

        // Replace, never append, so applying a batch again gives the same rows.
        await db.TitleGenres.Where(x => ids.Contains(x.TitleId)).ExecuteDeleteAsync(ct);
        await db.TitleTags.Where(x => ids.Contains(x.TitleId)).ExecuteDeleteAsync(ct);
        await db.TitleContentWarnings.Where(x => ids.Contains(x.TitleId)).ExecuteDeleteAsync(ct);

        foreach (var (titleId, r) in answers)
        {
            if (!titles.TryGetValue(titleId, out var title)) continue;

            title.FormatId = r.FormatId;
            title.AudienceId = r.AudienceId;
            title.BasedOnId = r.BasedOnId;
            title.ProtagonistAgeId = r.ProtagonistAgeId;
            title.EndingId = r.EndingId;
            title.TimePeriodId = r.TimePeriodId;
            title.StoryElements = r.StoryElements;
            title.AboutPeople = r.People;
            title.AboutEvents = r.Events;
            title.AboutPlaces = r.Places;
            title.AboutSubjects = r.Subjects;
            // The TMDB overview (title.Overview) is what users see and is never replaced.
            title.SearchOverview = r.Overview;
            title.Tagline = r.Tagline;
            // The embedding was made from the old text. Clear both columns together (ck_title_embedding_model).
            title.Embedding = null;
            title.EmbeddingModel = null;
            title.UpdatedAt = now;

            db.TitleGenres.AddRange(r.Genres.Select(g => new TitleGenre { TitleId = titleId, GenreId = g.Id, IsCentral = g.IsCentral }));
            db.TitleTags.AddRange(r.Tags.Select(t => new TitleTag { TitleId = titleId, TagId = t.Id, IsCentral = t.IsCentral }));
            db.TitleContentWarnings.AddRange(r.PresentWarningIds.Distinct().Select(w => new TitleContentWarning { TitleId = titleId, ContentWarningId = w }));
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return titles.Keys.ToHashSet();
    }

    private void Record(
        ImportContext ctx, OpenBatch batch, long titleId, ClassifiedTitle? title, string? error, string? refusalCategory = null)
    {
        var result = new ClassificationResult
        {
            TitleId = titleId,
            Kind = ClassificationBatch.Kinds.Classification,
            BatchId = batch.ExternalId,
            Status = title is not null ? ClassificationResult.Statuses.Succeeded : ClassificationResult.Statuses.Failed,
            Model = batch.Model,
            PromptVersion = batch.PromptVersion,
            Error = error,
            RefusalCategory = refusalCategory,
        };

        if (title is not null)
        {
            result.Knowledge = title.Knowledge;
            result.MissingVocabulary = title.MissingVocabulary;
            result.Uncertain = title.Uncertain;
            result.Issues = title.Issues.ToArray();
            result.Warnings = title.WarningAudit
                .Select(w => new ClassificationWarningAudit { Slug = w.Slug, Status = w.Status, Note = w.Note, Source = w.Source })
                .ToList();
            ctx.Stats.Classified++;
        }
        else
        {
            ctx.Stats.ClassificationFailed++;
            if (refusalCategory is not null) ctx.Stats.ClassificationRefused++;
        }

        ctx.ClassificationResults.Add(result);
    }
}
