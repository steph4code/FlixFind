namespace FlixFind.Import.Pipeline;

/// <summary>
/// Single entry point for one import run: builds a run context and runs the steps of the request's command in order.
/// Program.cs calls it, whether started by hand or by a scheduler running this program each night.
/// </summary>
public interface ICatalogImportJob
{
    Task<ImportStats> RunAsync(ImportRequest request, CancellationToken ct);
}

public sealed class CatalogImportJob(ImportOrchestrator orchestrator) : ICatalogImportJob
{
    public async Task<ImportStats> RunAsync(ImportRequest request, CancellationToken ct)
    {
        var ctx = new ImportContext
        {
            RunId = Guid.NewGuid(), MatchCount = request.MatchCount, ClassifyCount = request.ClassifyCount,
            EmbedCount = request.EmbedCount, EnrichCount = request.EnrichCount, ClassifyExcludeCountry = request.ExcludeCountry,
            Kind = request.Kind, ForceDownload = request.ForceDownload, Skip = request.Skip,
        };
        await orchestrator.RunAsync(ctx, ct);
        return ctx.Stats;
    }
}
