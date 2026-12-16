namespace FlixFind.Import.Imdb;

/// <summary>
/// Streams a dataset from https://datasets.imdbws.com/. The HttpClient's BaseAddress is set at registration.
/// </summary>
public sealed class ImdbDatasetDownloader(HttpClient http) : IDatasetDownloader
{
    // IMDb datasets are for personal, non-commercial use only.

    /// <summary>A HEAD request: reads the headers only, so nothing is downloaded.</summary>
    public async Task<string?> GetEtagAsync(StagingDataset ds, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Head, ds.FileName);
        using var response = await http.SendAsync(request, ct);
        return response.IsSuccessStatusCode ? response.Headers.ETag?.Tag : null;
    }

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
