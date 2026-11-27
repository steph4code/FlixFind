namespace FlixFind.Import.Pipeline;

public sealed class ImportContext
{
    public required Guid RunId { get; init; }

    /// <summary>Stops the import after this many titles are matched. Null means no limit. Parsed now; used by the TMDB matching step (request 2).</summary>
    public int? Limit { get; init; }

    public ImportStats Stats { get; } = new();
}
