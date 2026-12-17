using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Import.Classification;

/// <summary>A batch that is still open, and the run that submitted it.</summary>
public sealed record OpenBatch(Guid RunId, string ExternalId, string Model, string? PromptVersion, long[] TitleIds, string Kind);

/// <summary>A classified title with warnings its classification left unknown, and which ones.</summary>
public sealed record WarningCandidate(long TitleId, string[] UnknownSlugs);

/// <summary>How a title has fared so far: how many attempts failed, and whether the latest one was a refusal.</summary>
public sealed record FailureHistory(long TitleId, int Failures, bool LastWasRefusal);

/// <summary>
/// Reads and writes the classification tracking that lives on <c>catalog.import_run</c> (jsonb lists). The
/// orchestrator only saves a run's lists when the run finishes, so the steps save them here as they go: a run that
/// dies after creating a batch must not lose the batch's id, or the batch is paid for and never collected.
/// </summary>
public sealed class ClassificationAudit(IServiceScopeFactory scopes)
{
    /// <summary>Saves this run's batches and results onto its own row.</summary>
    public async Task SaveRunAsync(ImportContext ctx, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
        var run = await db.ImportRuns.FindAsync([ctx.RunId], ct);
        if (run is null) return;

        run.ClassificationBatches.Clear();
        run.ClassificationBatches.AddRange(ctx.ClassificationBatches);
        run.ClassificationResults.Clear();
        run.ClassificationResults.AddRange(ctx.ClassificationResults);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Every batch, from any run, that has not been collected yet. Oldest first.</summary>
    public async Task<List<OpenBatch>> OpenBatchesAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();

        var runs = await db.ImportRuns.AsNoTracking()
            .Where(r => r.ClassificationBatches.Any(b => b.Status == ClassificationBatch.Statuses.Open))
            .OrderBy(r => r.StartedAt)
            .ToListAsync(ct);

        return runs
            .SelectMany(r => r.ClassificationBatches
                .Where(b => b.Status == ClassificationBatch.Statuses.Open)
                .Select(b => new OpenBatch(r.RunId, b.ExternalId, b.Model, b.PromptVersion, b.TitleIds, b.Kind ?? ClassificationBatch.Kinds.Classification)))
            .ToList();
    }

    /// <summary>Marks a batch as collected on the run that submitted it.</summary>
    public async Task MarkEndedAsync(OpenBatch batch, DateTimeOffset now, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
        var run = await db.ImportRuns.FindAsync([batch.RunId], ct);
        var entry = run?.ClassificationBatches.FirstOrDefault(b => b.ExternalId == batch.ExternalId);
        if (entry is null) return;

        entry.Status = ClassificationBatch.Statuses.Ended;
        entry.EndedAt = now;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Titles that already have a result from this batch, so collecting it again skips them.</summary>
    public async Task<HashSet<long>> HandledTitlesAsync(string batchId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
        var ids = await db.Database.SqlQuery<long>($"""
            SELECT (e.value->>'titleId')::bigint AS "Value"
            FROM catalog.import_run r
            CROSS JOIN LATERAL jsonb_array_elements(r.classification_results) AS e(value)
            WHERE e.value->>'batchId' = {batchId}
            """).ToListAsync(ct);
        return ids.ToHashSet();
    }

    /// <summary>
    /// One row per title with at least one failed attempt, across all runs. The failure list is small (most titles
    /// succeed), so it is read whole and filtered in memory by the submit step.
    /// </summary>
    public Task<Dictionary<long, FailureHistory>> FailureHistoryAsync(CancellationToken ct) =>
        FailureHistoryAsync(ClassificationBatch.Kinds.Classification, ct);

    /// <summary>Failed attempts of one kind. A failed web search never counts against a title's classification attempts, or the other way round.</summary>
    public async Task<Dictionary<long, FailureHistory>> FailureHistoryAsync(string kind, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
        var rows = await db.Database.SqlQuery<FailureRow>($"""
            SELECT f.title_id AS "TitleId",
                   count(*)::int AS "Failures",
                   (array_agg(f.refused ORDER BY f.started_at DESC, f.position DESC))[1] AS "LastWasRefusal"
            FROM (
                SELECT (e.value->>'titleId')::bigint AS title_id,
                       (e.value->>'refusalCategory') IS NOT NULL AS refused,
                       r.started_at,
                       e.position
                FROM catalog.import_run r
                CROSS JOIN LATERAL jsonb_array_elements(r.classification_results) WITH ORDINALITY AS e(value, position)
                WHERE e.value->>'status' = 'failed'
                  AND coalesce(e.value->>'kind', 'classification') = {kind}
            ) f
            GROUP BY f.title_id
            """).ToListAsync(ct);
        return rows.ToDictionary(r => r.TitleId, r => new FailureHistory(r.TitleId, r.Failures, r.LastWasRefusal));
    }

    /// <summary>
    /// Titles whose latest successful classification left a warning "unknown" and that no successful warning check
    /// has looked at since. Classifying a title again puts it back in line.
    /// </summary>
    public async Task<List<WarningCandidate>> WarningCandidatesAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
        var rows = await db.Database.SqlQuery<WarningCandidateRow>($"""
            WITH results AS (
                SELECT (e.value->>'titleId')::bigint AS title_id,
                       coalesce(e.value->>'kind', 'classification') AS kind,
                       e.value->>'status' AS status,
                       -- The nested list has no explicit JSON name, so EF stores it as "Warnings".
                       CASE WHEN jsonb_typeof(coalesce(e.value->'Warnings', e.value->'warnings')) = 'array'
                            THEN coalesce(e.value->'Warnings', e.value->'warnings') ELSE '[]'::jsonb END AS warnings,
                       r.started_at,
                       e.position
                FROM catalog.import_run r
                CROSS JOIN LATERAL jsonb_array_elements(r.classification_results) WITH ORDINALITY AS e(value, position)
            )
            SELECT c.title_id AS "TitleId",
                   ARRAY(SELECT w->>'slug' FROM jsonb_array_elements(c.warnings) AS w WHERE w->>'status' = 'unknown') AS "UnknownSlugs"
            FROM (
                SELECT DISTINCT ON (title_id) *
                FROM results
                WHERE kind = 'classification' AND status = 'succeeded'
                ORDER BY title_id, started_at DESC, position DESC
            ) c
            WHERE EXISTS (SELECT 1 FROM jsonb_array_elements(c.warnings) AS w WHERE w->>'status' = 'unknown')
              AND NOT EXISTS (
                  SELECT 1 FROM results x
                  WHERE x.title_id = c.title_id AND x.kind = 'warnings' AND x.status = 'succeeded'
                    AND (x.started_at, x.position) > (c.started_at, c.position))
            """).ToListAsync(ct);
        return rows.Select(r => new WarningCandidate(r.TitleId, r.UnknownSlugs)).ToList();
    }

    private sealed record WarningCandidateRow(long TitleId, string[] UnknownSlugs);

    private sealed record FailureRow(long TitleId, int Failures, bool LastWasRefusal);
}
