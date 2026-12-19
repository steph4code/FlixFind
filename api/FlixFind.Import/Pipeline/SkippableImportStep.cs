using Microsoft.Extensions.Logging;

namespace FlixFind.Import.Pipeline;

/// <summary>Decorator that does nothing when this run's command does not include the step's group.</summary>
public sealed class SkippableImportStep(IImportStep inner, ImportGroup group, ILogger<SkippableImportStep> logger) : IImportStep
{
    public string Name => inner.Name;

    public Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        if (!ctx.Skip.Contains(group))
            return inner.ExecuteAsync(ctx, ct);

        logger.LogInformation("[{RunId}] Step {Step} skipped (not part of this command: {Group})", ctx.RunId, Name, ImportGroups.Label(group));
        return Task.CompletedTask;
    }
}
