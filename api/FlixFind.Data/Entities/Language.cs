namespace FlixFind.Data.Entities;

/// <summary>A language, seeded from TMDB /configuration/languages. Code is the TMDB code, mostly ISO 639-1.</summary>
public sealed class Language
{
    public required string Code { get; set; }
    public required string EnglishName { get; set; }
}
