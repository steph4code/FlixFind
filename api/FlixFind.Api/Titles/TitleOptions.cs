using System.ComponentModel.DataAnnotations;

namespace FlixFind.Api.Titles;

/// <summary>Settings for finding titles by name and for the titles offered for rating, read from the "Titles" section of appsettings.json.</summary>
public sealed class TitleOptions
{
    public const string SectionName = "Titles";

    /// <summary>Most matches a name lookup returns, however many are asked for.</summary>
    [Range(1, 50)]
    public int MaxLookupResults { get; set; } = 10;

    /// <summary>How many titles are offered to rate.</summary>
    [Range(1, 50)]
    public int SuggestionCount { get; set; } = 8;

    /// <summary>The most-voted titles the offered ones are picked from, so the choice stays well known.</summary>
    [Range(10, 2000)]
    public int SuggestionPoolSize { get; set; } = 200;

    /// <summary>How long the offered titles are remembered, so everyone sees the same ones.</summary>
    [Range(1, 24 * 60)]
    public int SuggestionCacheMinutes { get; set; } = 60;
}
