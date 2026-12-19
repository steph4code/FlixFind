namespace FlixFind.Import.Pipeline;

/// <summary>A set of steps that an import command runs (or leaves out) together.</summary>
public enum ImportGroup
{
    /// <summary>Download the IMDb files and rebuild the candidates.</summary>
    Stage,

    /// <summary>Match candidates on TMDB (and refresh the reference data and streaming availability that matching needs).</summary>
    Match,

    /// <summary>Collect finished classification batches. Never sends anything.</summary>
    Collect,

    /// <summary>Send titles to be classified (this costs money).</summary>
    Classification,

    /// <summary>Embed classified titles (this costs money).</summary>
    Embedding,

    Pairings,

    /// <summary>Refresh cast, crew and streaming availability from TMDB for titles that are classified and embedded. Calls only TMDB.</summary>
    Enrich,
}

public static class ImportGroups
{
    /// <summary>The group's name as it appears in logs.</summary>
    public static string Label(ImportGroup group) => group.ToString().ToLowerInvariant();

    /// <summary>Every group.</summary>
    public static IReadOnlySet<ImportGroup> All { get; } = Enum.GetValues<ImportGroup>().ToHashSet();
}
