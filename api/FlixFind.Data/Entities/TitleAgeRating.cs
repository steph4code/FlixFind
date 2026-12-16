namespace FlixFind.Data.Entities;

/// <summary>A title's age rating in one country, as published ("TV-MA", "15") and as a minimum age.</summary>
public sealed class TitleAgeRating
{
    public long TitleId { get; set; }

    /// <summary>ISO 3166-1 alpha-2 code.</summary>
    public required string Country { get; set; }

    public required string RawRating { get; set; }

    /// <summary>Null when the rating carries no age, such as "NR".</summary>
    public short? MinAge { get; set; }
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
