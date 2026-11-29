using FlixFind.Data.Entities;

namespace FlixFind.Import.Pipeline;

public sealed class ImportContext
{
    public required Guid RunId { get; init; }

    /// <summary>Stops the import after this many titles are matched. Null means no limit. Used by the title matching step, which also shrinks its last page so it doesn't call TMDB for titles past the limit.</summary>
    public int? Limit { get; init; }

    /// <summary>Download and stage the IMDb files even when they haven't changed since the last run.</summary>
    public bool ForceDownload { get; init; }

    /// <summary>The IMDb files this run handled, filled in by the download step and saved on the run's audit row.</summary>
    public List<ImportRunFile> Files { get; } = [];

    public ImportStats Stats { get; } = new();
}
