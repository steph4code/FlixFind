using FlixFind.Data.Entities;

namespace FlixFind.Import.Pipeline;

public sealed class ImportContext
{
    public required Guid RunId { get; init; }

    /// <summary>Stops the match step after this many titles are matched. Null means no limit. The step also shrinks its last page so it doesn't call TMDB for titles past the count.</summary>
    public int? MatchCount { get; init; }

    /// <summary>
    /// Most titles to send for classification in this run, never more than the per-run cap in the Classification
    /// settings. Null means that cap alone applies (the nightly run). Embedding follows on its own: only classified
    /// titles get embedded.
    /// </summary>
    public int? ClassifyCount { get; init; }

    /// <summary>Most titles to embed in this run. Null means the Voyage per-run cap.</summary>
    public int? EmbedCount { get; init; }

    /// <summary>Most titles to refresh from TMDB in this run. Null means the per-run cap in settings.</summary>
    public int? EnrichCount { get; init; }

    /// <summary>ISO 3166-1 country code (such as "US"). Titles with this among their origin countries are not classified.</summary>
    public string? ClassifyExcludeCountry { get; init; }

    /// <summary>Narrows the match and classify steps to movies or to series. Null means both.</summary>
    public Kind? Kind { get; init; }

    /// <summary>Download and stage the IMDb files even when they haven't changed since the last run.</summary>
    public bool ForceDownload { get; init; }

    /// <summary>Groups of steps this run leaves out: every group the command does not run.</summary>
    public IReadOnlySet<ImportGroup> Skip { get; init; } = new HashSet<ImportGroup>();

    /// <summary>The IMDb files this run handled, filled in by the download step and saved on the run's audit row.</summary>
    public List<ImportRunFile> Files { get; } = [];

    /// <summary>Classification batches this run submitted, saved on the run's audit row so a later run can collect them.</summary>
    public List<ClassificationBatch> ClassificationBatches { get; } = [];

    /// <summary>Per-title outcomes of the classifications this run collected, saved on the run's audit row.</summary>
    public List<ClassificationResult> ClassificationResults { get; } = [];

    public ImportStats Stats { get; } = new();
}
