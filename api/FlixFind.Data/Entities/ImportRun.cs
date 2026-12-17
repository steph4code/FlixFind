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

    /// <summary>Titles whose classification was collected and saved in this run.</summary>
    public long Classified { get; set; }

    /// <summary>Titles whose classification failed when collected in this run.</summary>
    public long ClassificationFailed { get; set; }

    /// <summary>Titles that got an embedding in this run.</summary>
    public long Embedded { get; set; }

    public string? ErrorMessage { get; set; }

    /// <summary>One entry per IMDb file the run handled. Stored as a jsonb column.</summary>
    public List<ImportRunFile> Files { get; set; } = [];

    /// <summary>One entry per classification batch this run submitted. Stored as a jsonb column.</summary>
    public List<ClassificationBatch> ClassificationBatches { get; set; } = [];

    /// <summary>One entry per title whose classification this run collected. Stored as a jsonb column.</summary>
    public List<ClassificationResult> ClassificationResults { get; set; } = [];
}

/// <summary>A Message Batches API batch a run submitted. It is collected by a later run, because the process exits in between.</summary>
public sealed class ClassificationBatch
{
    public static class Statuses
    {
        public const string Open = "open";
        public const string Ended = "ended";
    }

    public static class Kinds
    {
        /// <summary>Classifies titles with the full schema and no web search. Also what a missing kind means.</summary>
        public const string Classification = "classification";

        /// <summary>Searches the web for the content warnings a classification left unknown.</summary>
        public const string Warnings = "warnings";
    }

    /// <summary>The Anthropic batch id.</summary>
    public required string ExternalId { get; set; }

    /// <summary>One of <see cref="Kinds"/>. Null on batches saved before the warning check existed: those are classification batches.</summary>
    public string? Kind { get; set; }

    public required string Model { get; set; }
    public long[] TitleIds { get; set; } = [];

    /// <summary>The prompt label and hash the requests were built from, copied onto each result.</summary>
    public string? PromptVersion { get; set; }

    public required string Status { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
}

/// <summary>What happened to one title when its classification was collected.</summary>
public sealed class ClassificationResult
{
    public static class Statuses
    {
        public const string Succeeded = "succeeded";
        public const string Failed = "failed";
    }

    public long TitleId { get; set; }

    /// <summary>One of <see cref="ClassificationBatch.Kinds"/>. Null on results saved before the warning check existed: those are classification results.</summary>
    public string? Kind { get; set; }

    /// <summary>The Anthropic batch the result came from. Lets a batch that is collected twice skip titles it already handled.</summary>
    public string? BatchId { get; set; }

    public required string Status { get; set; }
    public required string Model { get; set; }
    public string? Error { get; set; }
    public string? RefusalCategory { get; set; }

    /// <summary>Concepts the model wanted to tag but the vocabulary lacks.</summary>
    public string[] MissingVocabulary { get; set; } = [];

    /// <summary>Fields where the model hesitated between two values.</summary>
    public string[] Uncertain { get; set; } = [];

    /// <summary>How much the model said it knew the title: well_known, partly_known or overview_only. Null for failures.</summary>
    public string? Knowledge { get; set; }

    /// <summary>Hash of the prompt and schema the request was built from.</summary>
    public string? PromptVersion { get; set; }

    /// <summary>Things the mapper dropped or fixed, such as unknown slugs.</summary>
    public string[] Issues { get; set; } = [];

    /// <summary>What the model said about every content warning. Only the "present" ones become title rows.</summary>
    public List<ClassificationWarningAudit> Warnings { get; set; } = [];
}

/// <summary>The model's answer for one content warning on one title.</summary>
public sealed class ClassificationWarningAudit
{
    public required string Slug { get; set; }
    public required string Status { get; set; }
    public string Note { get; set; } = "";
    public string Source { get; set; } = "";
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
