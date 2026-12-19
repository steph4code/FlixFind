using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace FlixFind.Import;

/// <summary>Settings for the catalog import, read from the "CatalogImport" section of appsettings.json.</summary>
public sealed class CatalogImportOptions
{
    public const string SectionName = "CatalogImport";

    // TMDB says its upper limit is "somewhere in the 40 requests per second range" and may change.
    // https://developer.themoviedb.org/docs/rate-limiting
    private const int TmdbMaxRequestsPerSecond = 40;

    /// <summary>
    /// Fewest IMDb votes a title needs to become a candidate. Filters out obscure titles so the
    /// import doesn't spend TMDB requests on them. Raise it for a smaller catalog, lower it for a bigger one.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int MinVotes { get; set; } = 100;

    /// <summary>
    /// Days to wait before trying again on an IMDb title that TMDB couldn't match. Until then the
    /// matcher skips it, so the same misses aren't re-requested on every run.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int RetryDays { get; set; } = 30;

    /// <summary>
    /// How many TMDB requests the import sends per second, across all workers. Capped at TMDB's
    /// documented limit; keep it a bit under so a busy moment doesn't trigger a 429 response.
    /// </summary>
    [Range(1, TmdbMaxRequestsPerSecond)]
    public int RequestsPerSecond { get; set; } = 30;

    /// <summary>How many TMDB requests can be in flight at the same time. The rate above still applies.</summary>
    [Range(1, int.MaxValue)]
    public int MaxConcurrency { get; set; } = 4;

    /// <summary>How many times to retry a failed TMDB request (a 429 or a network error) before giving up on that title. 0 means no retries.</summary>
    [Range(0, int.MaxValue)]
    public int MaxRetries { get; set; } = 4;

    /// <summary>Seconds to wait before the first retry of a failed TMDB request. Each later retry waits longer.</summary>
    [Range(0, int.MaxValue)]
    public int RetrySeconds { get; set; } = 1;

    /// <summary>How many rows to read, match or save at a time. Bigger batches mean fewer database round trips but more memory per batch.</summary>
    [Range(1, int.MaxValue)]
    public int BatchSize { get; set; } = 500;

    /// <summary>Days before the enrich step fetches a title's cast and streaming availability from TMDB again.</summary>
    [Range(1, int.MaxValue)]
    public int EnrichRefreshDays { get; set; } = 7;

    /// <summary>Most titles the enrich step refreshes in one run. Each one is a single TMDB request.</summary>
    [Range(1, int.MaxValue)]
    public int EnrichMaxTitlesPerRun { get; set; } = 5000;

    /// <summary>Time of day (UTC, 24-hour "HH:mm") when the nightly import runs.</summary>
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "ScheduleUtc must look like 03:00.")]
    public string ScheduleUtc { get; set; } = "03:00";
}
