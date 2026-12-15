namespace FlixFind.Data.Entities;

/// <summary>What a person picks as "where I watch": Netflix, Max, Prime Video. Populated by hand, like tags.</summary>
public sealed class StreamingService
{
    public short ServiceId { get; set; }

    /// <summary>Stable code such as "prime-video". Key translations and saved choices on this.</summary>
    public required string Slug { get; set; }

    public required string Name { get; set; }

    public AccessModel AccessModel { get; set; }

    /// <summary>TMDB image path. Null until the import fills it.</summary>
    public string? LogoPath { get; set; }

    /// <summary>Every TMDB provider id that counts as this service (Netflix plus "Netflix basic with Ads").</summary>
    public required int[] TmdbProviderIds { get; set; }

    /// <summary>ISO 3166-1 alpha-2 codes of the countries where it streams. Filled by the import.</summary>
    public required string[] CountryCodes { get; set; }

    /// <summary>Display order, lowest first. Numbered in tens so a service can be slotted in.</summary>
    public short SortOrder { get; set; }
}
