namespace FlixFind.Import.Pairings;

/// <summary>One line of Data/curated-pairings.json. Titles are named, never numbered: the importer finds them in the catalog.</summary>
public sealed record PairingEntry(
    string LikedFlickName,
    int LikedYear,
    string LikedKind,
    string RecommendedFlickName,
    int RecommendedYear,
    string RecommendedKind,
    string RecommendedCountry,
    string ReasonWhy);

/// <summary>Where the pairings file is. Registered once so tests can point the step at a temp file.</summary>
public sealed record CuratedPairingsFile(string Path)
{
    public static CuratedPairingsFile Default { get; } =
        new(System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "curated-pairings.json"));
}

public enum PairingIssueKind
{
    /// <summary>A required field is missing or malformed, or the pair names the same title twice.</summary>
    Invalid,

    /// <summary>The same liked and recommended titles appear on more than one line.</summary>
    Duplicate,

    /// <summary>No active title has that name, kind and a release year within one of the given year.</summary>
    NotFound,

    /// <summary>More than one title fits equally well, so the importer will not guess.</summary>
    Ambiguous,

    /// <summary>The recommended title was found, but none of its origin countries is the one in the file.</summary>
    CountryMismatch,
}

/// <summary>Something in the pairings file the importer could not use. Printed at the end of the run.</summary>
public sealed record PairingIssue(PairingIssueKind Kind, string Entry, string Detail)
{
    public override string ToString() => $"{Kind}: {Entry}: {Detail}";
}
