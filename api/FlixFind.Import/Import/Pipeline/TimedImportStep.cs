using Microsoft.Extensions.Logging;

namespace FlixFind.Import.Pipeline;

/// <summary>Decorator that logs start, end, elapsed time and stats for any step.</summary>
public sealed class TimedImportStep(IImportStep inner, ILogger<TimedImportStep> logger, TimeProvider time) : IImportStep
{
    public string Name => inner.Name;

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        logger.LogInformation("[{RunId}] Step {Step} started", ctx.RunId, Name);
        var start = time.GetTimestamp();
        try
        {
            await inner.ExecuteAsync(ctx, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("[{RunId}] Step {Step} failed after {Elapsed}", ctx.RunId, Name, time.GetElapsedTime(start));
            throw;
        }

        logger.LogInformation("[{RunId}] Step {Step} finished in {Elapsed}\n{Stats}",
            ctx.RunId, Name, time.GetElapsedTime(start), ctx.Stats.Describe());
    }
}
