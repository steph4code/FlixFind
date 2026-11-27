namespace FlixFind.Import.Pipeline;

/// <summary>
/// Single entry point for one import run: builds a run context and runs every pipeline step in order.
/// Program.cs calls it, whether started by hand or by a scheduler running this program each night.
/// </summary>
public interface ICatalogImportJob
{
    /// <param name="limit">Stop after this many titles are matched. Null means no limit.</param>
    Task<ImportStats> RunAsync(int? limit, CancellationToken ct);
}

public sealed class CatalogImportJob(ImportOrchestrator orchestrator) : ICatalogImportJob
{
    public async Task<ImportStats> RunAsync(int? limit, CancellationToken ct)
    {
        var ctx = new ImportContext { RunId = Guid.NewGuid(), Limit = limit };
        await orchestrator.RunAsync(ctx, ct);
        return ctx.Stats;
    }
}
