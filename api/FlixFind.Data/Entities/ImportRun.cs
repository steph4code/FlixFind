namespace FlixFind.Data.Entities;

/// <summary>One run of the catalog import: when it ran, its settings, what it did, and which IMDb files it used.</summary>
public sealed class ImportRun
{
    public static class Statuses
    {
        public const string Running = "running";
        public const string Succeeded = "succeeded";
        public const string Failed = "failed";
    }

    public Guid RunId { get; set; }
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>Null while the run is going (or if the process was killed before it could record the end).</summary>
    public DateTimeOffset? FinishedAt { get; set; }

    public required string Status { get; set; }

    /// <summary>The --limit the run was started with; null means no limit.</summary>
    public int? RowLimit { get; set; }

    public int MinVotes { get; set; }
    public long Matched { get; set; }
    public long NotFound { get; set; }
    public long Errors { get; set; }
    public long Inserted { get; set; }
    public long Updated { get; set; }
    public string? ErrorMessage { get; set; }

    /// <summary>One entry per IMDb file the run handled. Stored as a jsonb column.</summary>
    public List<ImportRunFile> Files { get; set; } = [];
}

/// <summary>What a run did with one IMDb dataset file.</summary>
public sealed class ImportRunFile
{
    public static class Actions
    {
        /// <summary>Downloaded and copied into staging.</summary>
        public const string Loaded = "loaded";

        /// <summary>The file hadn't changed since the last run, so the staged copy was reused.</summary>
        public const string Skipped = "skipped";
    }

    public required string File { get; set; }

    /// <summary>The server's ETag for the file; null if it sent none.</summary>
    public string? Etag { get; set; }

    public required string Action { get; set; }
    public long Rows { get; set; }
}
