using Microsoft.Extensions.Logging;

namespace FlixFind.Import.Pipeline;

/// <summary>Runs the registered steps in order.</summary>
public sealed class ImportOrchestrator(
    IEnumerable<IImportStep> steps,
    ILogger<ImportOrchestrator> logger,
    TimeProvider time)
{
    public async Task RunAsync(ImportContext ctx, CancellationToken ct)
    {
        var start = time.GetTimestamp();
        logger.LogInformation("[{RunId}] Import run started", ctx.RunId);
        foreach (var step in steps)
        {
            ct.ThrowIfCancellationRequested();
            await step.ExecuteAsync(ctx, ct);
        }

        logger.LogInformation("[{RunId}] Import run finished in {Elapsed}\n{Stats}",
            ctx.RunId, time.GetElapsedTime(start), ctx.Stats.Describe());
    }
}
