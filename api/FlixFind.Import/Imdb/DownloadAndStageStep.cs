using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Import.Imdb;

/// <summary>
/// Copies the IMDb dataset files into the staging tables. A file is skipped when its ETag matches the one
/// from the last run that staged it and the staging table still has the same number of rows.
/// </summary>
public sealed class DownloadAndStageStep(
    ImdbDatasets datasets,
    IDatasetDownloader downloader,
    IStagingLoader loader,
    IServiceScopeFactory scopes,
    TimeProvider time,
    ILogger<DownloadAndStageStep> logger) : IImportStep
{
    /// <summary>How many past runs to look through for the last time a file was staged.</summary>
    private const int RunsToSearch = 10;

    public string Name => "Download and stage";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var previousRuns = await ReadPreviousFilesAsync(ctx.RunId, ct);

        foreach (var ds in datasets.All)
        {
            var start = time.GetTimestamp();
            var etag = await downloader.GetEtagAsync(ds, ct);
            var previous = previousRuns.Select(files => files.FirstOrDefault(f => f.File == ds.FileName))
                .FirstOrDefault(f => f is not null);

            var rows = await TryReuseAsync(ds, etag, previous, ctx.ForceDownload, ct);
            var action = ImportRunFile.Actions.Skipped;
            if (rows is null)
            {
                await using var stream = await downloader.OpenAsync(ds, ct);
                rows = await loader.LoadAsync(ds, stream, ct);
                action = ImportRunFile.Actions.Loaded;
            }
            else
            {
                logger.LogInformation("{File} is unchanged since the last run: skipped, kept {Rows:N0} staged rows", ds.FileName, rows);
                ctx.Stats.StagedSkipped.Add(ds.Table);
            }

            ctx.Files.Add(new ImportRunFile { File = ds.FileName, Etag = etag, Action = action, Rows = rows.Value });
            ctx.Stats.StagedRows[ds.Table] = rows.Value;
            ctx.Stats.StagedElapsed[ds.Table] = time.GetElapsedTime(start);
        }
    }

    /// <summary>The staged row count if the staged copy can be reused as is; otherwise null.</summary>
    private async Task<long?> TryReuseAsync(
        StagingDataset ds, string? etag, ImportRunFile? previous, bool force, CancellationToken ct)
    {
        if (force || etag is null || previous?.Etag != etag) return null;

        // Guards against a staging table that was truncated, dropped or only half loaded since then.
        var staged = await loader.CountAsync(ds, ct);
        return staged > 0 && staged == previous.Rows ? staged : null;
    }

    /// <summary>The files lists of the most recent runs, newest first.</summary>
    private async Task<List<List<ImportRunFile>>> ReadPreviousFilesAsync(Guid currentRunId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();
        var runs = await db.ImportRuns.AsNoTracking()
            .Where(r => r.RunId != currentRunId)
            .OrderByDescending(r => r.StartedAt)
            .Take(RunsToSearch)
            .ToListAsync(ct);
        return runs.Select(r => r.Files).ToList();
    }
}
