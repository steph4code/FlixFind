using FlixFind.Data.Entities;

namespace FlixFind.Api.Search;

public enum SearchSort
{
    Relevance,
    Rating,
    Newest,
    Popular,
}

/// <summary>A title the person named as an example ("like Gossip Girl").</summary>
public sealed record ReferenceTitle(string Title, int? Year);

/// <summary>
/// What a person's search text means, checked against the vocabulary. Empty lists and null mean "not mentioned".
/// Countries, regions and languages are codes and names as stored; everything else with a lookup is its id.
/// </summary>
public sealed record SearchIntent
{
    public Kind? Kind { get; init; }
    public IReadOnlyList<string> OriginCountries { get; init; } = [];
    public IReadOnlyList<string> ExcludeOriginCountries { get; init; } = [];
    public IReadOnlyList<string> OriginRegions { get; init; } = [];
    public IReadOnlyList<string> OriginalLanguages { get; init; } = [];
    public int? YearMin { get; init; }
    public int? YearMax { get; init; }
    public int? MaxRuntimeMinutes { get; init; }
    public int? MaxSeasons { get; init; }
    public bool? SeriesFinished { get; init; }
    public IReadOnlyList<short> FormatIds { get; init; } = [];
    public IReadOnlyList<short> AudienceIds { get; init; } = [];
    public IReadOnlyList<short> BasedOnIds { get; init; } = [];
    public IReadOnlyList<short> ProtagonistAgeIds { get; init; } = [];
    public IReadOnlyList<short> EndingIds { get; init; } = [];
    public IReadOnlyList<short> TimePeriodIds { get; init; } = [];
    public IReadOnlyList<short> IncludeGenreIds { get; init; } = [];
    public IReadOnlyList<short> ExcludeGenreIds { get; init; } = [];
    public IReadOnlyList<short> IncludeTagIds { get; init; } = [];
    /// <summary>The tags the person's own notes named, apart from their mood labels. They are boosted more than <see cref="IncludeTagIds"/> alone.</summary>
    public IReadOnlyList<short> NoteTagIds { get; init; } = [];
    public IReadOnlyList<short> ExcludeTagIds { get; init; } = [];
    public IReadOnlyList<short> ExcludeContentWarningIds { get; init; } = [];
    public IReadOnlyList<string> People { get; init; } = [];
    public IReadOnlyList<string> Events { get; init; } = [];
    public IReadOnlyList<string> Places { get; init; } = [];
    public IReadOnlyList<string> Subjects { get; init; } = [];
    public IReadOnlyList<string> Credits { get; init; } = [];
    public IReadOnlyList<short> StreamingServiceIds { get; init; } = [];
    public double? MinImdbRating { get; init; }
    public SearchSort? Sort { get; init; }
    public IReadOnlyList<ReferenceTitle> ReferenceTitles { get; init; } = [];
    public string? SearchText { get; init; }

    /// <summary>True when the model could not be used and the whole text is searched as plain text.</summary>
    public bool IsFallback { get; init; }

    /// <summary>The intent used when the answer cannot be trusted: the raw text, nothing else.</summary>
    public static SearchIntent Fallback(string rawText) => new()
    {
        SearchText = string.IsNullOrWhiteSpace(rawText) ? null : rawText.Trim(),
        IsFallback = true,
    };
}
