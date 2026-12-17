namespace FlixFind.Data.Entities;

/// <summary>
/// A rating one country publishes ("TV-MA" in US, "15" in GB) and the minimum age it means.
/// Seeded by a migration, then grown by the import as TMDB shows ratings we haven't seen.
/// </summary>
public sealed class AgeRating
{
    public int AgeRatingId { get; set; }

    /// <summary>ISO 3166-1 alpha-2 code.</summary>
    public required string Country { get; set; }

    /// <summary>The rating exactly as TMDB publishes it.</summary>
    public required string Rating { get; set; }

    /// <summary>Null when the rating carries no age, such as "NR", or when nobody has decided yet.</summary>
    public short? MinAge { get; set; }
}

/// <summary>A title carries an age rating. The rating row says which country it is for and what age it means.</summary>
public sealed class TitleAgeRating
{
    public long TitleId { get; set; }
    public int AgeRatingId { get; set; }
}

/// <summary>A streaming service that carries a title in one country.</summary>
public sealed class TitleProvider
{
    public long TitleId { get; set; }

    /// <summary>ISO 3166-1 alpha-2 code.</summary>
    public required string Country { get; set; }

    public short ServiceId { get; set; }

    /// <summary>The first day an import saw it available.</summary>
    public DateOnly FirstSeen { get; set; }
}
