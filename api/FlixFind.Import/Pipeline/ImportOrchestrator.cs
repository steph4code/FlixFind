using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Pipeline;

/// <summary>Runs the registered steps in order, and records the run (settings, outcome, files used) in catalog.import_run.</summary>
public sealed class ImportOrchestrator(
    IEnumerable<IImportStep> steps,
    IServiceScopeFactory scopes,
    IOptions<CatalogImportOptions> options,
    ILogger<ImportOrchestrator> logger,
    TimeProvider time)
{
    public async Task RunAsync(ImportContext ctx, CancellationToken ct)
    {
        var start = time.GetTimestamp();
        logger.LogInformation("[{RunId}] Import run started", ctx.RunId);

        // The row has to exist before any step runs: new titles point at it.
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
            db.ImportRuns.Add(new ImportRun
            {
                RunId = ctx.RunId,
                StartedAt = time.GetUtcNow(),
                Status = ImportRun.Statuses.Running,
                RowLimit = ctx.MatchCount,
                MinVotes = options.Value.MinVotes,
            });
            await db.SaveChangesAsync(ct);
        }

        try
        {
            foreach (var step in steps)
            {
                ct.ThrowIfCancellationRequested();
                await step.ExecuteAsync(ctx, ct);
            }
        }
        catch (Exception ex)
        {
            var message = ex is OperationCanceledException ? "Cancelled." : ex.Message;
            await FinishRunAsync(ctx, ImportRun.Statuses.Failed, message);
            throw;
        }

        await FinishRunAsync(ctx, ImportRun.Statuses.Succeeded, null);
        logger.LogInformation("[{RunId}] Import run finished in {Elapsed}\n{Stats}",
            ctx.RunId, time.GetElapsedTime(start), ctx.Stats.Describe());
    }

    /// <summary>Saves the outcome. Not cancellable: a cancelled run still records that it was cancelled.</summary>
    private async Task FinishRunAsync(ImportContext ctx, string status, string? error)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
            var run = await db.ImportRuns.FindAsync(ctx.RunId);
            if (run is null) return;

            run.FinishedAt = time.GetUtcNow();
            run.Status = status;
            run.ErrorMessage = error;
            run.Matched = ctx.Stats.Matched;
            run.NotFound = ctx.Stats.NotFound;
            run.Errors = ctx.Stats.Errors;
            run.Inserted = ctx.Stats.Inserted;
            run.Updated = ctx.Stats.Updated;
            run.Classified = ctx.Stats.Classified;
            run.ClassificationFailed = ctx.Stats.ClassificationFailed;
            run.Embedded = ctx.Stats.Embedded;
            run.Files.Clear();
            run.Files.AddRange(ctx.Files);
            run.ClassificationBatches.Clear();
            run.ClassificationBatches.AddRange(ctx.ClassificationBatches);
            run.ClassificationResults.Clear();
            run.ClassificationResults.AddRange(ctx.ClassificationResults);
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Don't hide the run's own error (or turn a finished import into a failure) because the audit row couldn't be saved.
            logger.LogError(ex, "[{RunId}] Couldn't save the run's outcome to catalog.import_run", ctx.RunId);
        }
    }
}
