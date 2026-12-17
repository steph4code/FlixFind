namespace FlixFind.Import.Pipeline;

/// <summary>
/// Single entry point for one import run: builds a run context and runs every pipeline step in order.
/// Program.cs calls it, whether started by hand or by a scheduler running this program each night.
/// </summary>
public interface ICatalogImportJob
{
    /// <param name="limit">Stop after this many titles are matched. Null means no limit.</param>
    /// <param name="classifyLimit">Classify (and so embed) at most this many titles in total, most popular first. Null means no limit beyond the nightly cap.</param>
    /// <param name="classifyExcludeCountry">Leave titles from this country (ISO code) out of classification. Null means none.</param>
    /// <param name="forceDownload">Download the IMDb files again even if they haven't changed.</param>
    /// <param name="skip">Groups of steps to leave out of this run.</param>
    Task<ImportStats> RunAsync(int? limit, int? classifyLimit, string? classifyExcludeCountry, bool forceDownload, IReadOnlySet<ImportGroup> skip, CancellationToken ct);
}

public sealed class CatalogImportJob(ImportOrchestrator orchestrator) : ICatalogImportJob
{
    public async Task<ImportStats> RunAsync(int? limit, int? classifyLimit, string? classifyExcludeCountry, bool forceDownload, IReadOnlySet<ImportGroup> skip, CancellationToken ct)
    {
        var ctx = new ImportContext
        {
            RunId = Guid.NewGuid(), Limit = limit, ClassifyLimit = classifyLimit, ClassifyExcludeCountry = classifyExcludeCountry,
            ForceDownload = forceDownload, Skip = skip,
        };
        await orchestrator.RunAsync(ctx, ct);
        return ctx.Stats;
    }
}
