using FlixFind.Data.Entities;

namespace FlixFind.Import.Pipeline;

public sealed class ImportContext
{
    public required Guid RunId { get; init; }

    /// <summary>Stops the import after this many titles are matched. Null means no limit. Used by the title matching step, which also shrinks its last page so it doesn't call TMDB for titles past the limit.</summary>
    public int? Limit { get; init; }

    /// <summary>
    /// Most titles that should be classified in total (already classified, or in an open batch, plus new ones). Null means
    /// the nightly cap alone applies. When set it replaces <see cref="Limit"/> as the classification cap, so a big
    /// import can still classify only its most popular titles. Embedding follows: only classified titles get embedded.
    /// </summary>
    public int? ClassifyLimit { get; init; }

    /// <summary>ISO 3166-1 country code (such as "US"). Titles with this among their origin countries are not classified, and don't count towards <see cref="ClassifyLimit"/>.</summary>
    public string? ClassifyExcludeCountry { get; init; }

    /// <summary>Download and stage the IMDb files even when they haven't changed since the last run.</summary>
    public bool ForceDownload { get; init; }

    /// <summary>Groups of steps this run skips (--skip-imdb, --skip-tmdb, --skip-classification, --skip-embedding).</summary>
    public IReadOnlySet<ImportGroup> Skip { get; init; } = new HashSet<ImportGroup>();

    /// <summary>The IMDb files this run handled, filled in by the download step and saved on the run's audit row.</summary>
    public List<ImportRunFile> Files { get; } = [];

    /// <summary>Classification batches this run submitted, saved on the run's audit row so a later run can collect them.</summary>
    public List<ClassificationBatch> ClassificationBatches { get; } = [];

    /// <summary>Per-title outcomes of the classifications this run collected, saved on the run's audit row.</summary>
    public List<ClassificationResult> ClassificationResults { get; } = [];

    public ImportStats Stats { get; } = new();
}
