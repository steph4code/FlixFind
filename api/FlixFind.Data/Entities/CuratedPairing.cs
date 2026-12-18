namespace FlixFind.Data.Entities;

/// <summary>
/// A hand-picked "if you liked this, try that" pair: a well-known title and a title from another country that gives the
/// same feeling. Loaded from api/FlixFind.Import/Data/curated-pairings.json. At most one row per pair.
/// </summary>
public sealed class CuratedPairing
{
    public int PairingId { get; set; }

    /// <summary>The popular title people already love.</summary>
    public long LikedTitleId { get; set; }

    /// <summary>The title we suggest next.</summary>
    public long RecommendedTitleId { get; set; }

    /// <summary>One sentence naming the shared feeling, shown to the user.</summary>
    public required string Reason { get; set; }

    /// <summary>False once the pair is no longer in the data file (or one of its titles left the catalog). The row is kept.</summary>
    public bool IsActive { get; set; } = true;
}
