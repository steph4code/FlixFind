namespace FlixFind.Import.Pipeline;

/// <summary>A set of steps that can be skipped together from the command line (--skip-imdb and so on).</summary>
public enum ImportGroup
{
    Imdb,
    Tmdb,
    Classification,
    Embedding,
    Pairings,
}

public static class ImportGroups
{
    /// <summary>The command-line flag that skips a group.</summary>
    public static string Flag(ImportGroup group) => $"--skip-{group.ToString().ToLowerInvariant()}";
}
