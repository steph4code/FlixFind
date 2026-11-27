namespace FlixFind.Import.Imdb;

/// <param name="FileName">File on the IMDb server, e.g. title.basics.tsv.gz.</param>
/// <param name="Table">Schema-qualified staging table, e.g. staging.title_basics.</param>
/// <param name="Columns">Column names in file order.</param>
public sealed record StagingDataset(string FileName, string Table, string[] Columns);

public interface IDatasetDownloader
{
    Task<Stream> OpenAsync(StagingDataset ds, CancellationToken ct);
}

public interface IStagingLoader
{
    /// <summary>Recreates the staging table empty, loads the gzipped TSV, and returns the staged row count.</summary>
    Task<long> LoadAsync(StagingDataset ds, Stream gzipped, CancellationToken ct);
}
