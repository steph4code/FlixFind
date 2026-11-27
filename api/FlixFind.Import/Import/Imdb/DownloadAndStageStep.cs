using FlixFind.Import.Pipeline;

namespace FlixFind.Import.Imdb;

public sealed class DownloadAndStageStep(
    ImdbDatasets datasets,
    IDatasetDownloader downloader,
    IStagingLoader loader,
    TimeProvider time) : IImportStep
{
    public string Name => "Download and stage";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        foreach (var ds in datasets.All)
        {
            var start = time.GetTimestamp();
            await using var stream = await downloader.OpenAsync(ds, ct);
            ctx.Stats.StagedRows[ds.Table] = await loader.LoadAsync(ds, stream, ct);
            ctx.Stats.StagedElapsed[ds.Table] = time.GetElapsedTime(start);
        }
    }
}
