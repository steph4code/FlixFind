namespace FlixFind.Data.Entities;

/// <summary>A country, keyed by ISO 3166-1 alpha-2 code ("GB", not "UK").</summary>
public sealed class Country
{
    public required string Code { get; set; }
    public required string Name { get; set; }

    /// <summary>Region chip label such as "Nordics". Null until assigned.</summary>
    public string? Region { get; set; }
}
