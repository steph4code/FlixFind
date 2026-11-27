namespace FlixFind.Import.Imdb;

/// <summary>
/// Streams a dataset from https://datasets.imdbws.com/. The HttpClient's BaseAddress is set at registration.
/// </summary>
public sealed class ImdbDatasetDownloader(HttpClient http) : IDatasetDownloader
{
    // IMDb datasets are for personal, non-commercial use only.
    public async Task<Stream> OpenAsync(StagingDataset ds, CancellationToken ct)
    {
        var response = await http.GetAsync(ds.FileName, HttpCompletionOption.ResponseHeadersRead, ct);
        try
        {
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStreamAsync(ct);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }
}
