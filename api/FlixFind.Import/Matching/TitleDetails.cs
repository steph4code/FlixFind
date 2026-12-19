using FlixFind.Data.Entities;
using FlixFind.Import.Tmdb;

namespace FlixFind.Import.Matching;

/// <summary>What TMDB says about a title, in a shape that doesn't depend on the movie or tv endpoint it came from.</summary>
public sealed record TitleDetails
{
    public required Kind Kind { get; init; }
    public required int TmdbId { get; init; }
    public string? DisplayTitle { get; init; }
    public string? OriginalTitle { get; init; }
    public required string OriginalLanguage { get; init; }
    public string? Overview { get; init; }
    public string? PosterPath { get; init; }
    public string? BackdropPath { get; init; }

    /// <summary>Movie release date, or the first air date for a tv show.</summary>
    public DateOnly? ReleaseDate { get; init; }
    public DateOnly? LastAirDate { get; init; }

    /// <summary>TMDB's own status text, for example "Released" or "Returning Series".</summary>
    public string? Status { get; init; }

    /// <summary>TMDB order; the first entry is the primary country. Never empty on a matched title.</summary>
    public required string[] OriginCountries { get; init; }
    public int? RuntimeMinutes { get; init; }
    public int? SeasonCount { get; init; }
    public int? EpisodeCount { get; init; }

    /// <summary>The ratings TMDB lists for this title, one per country at most.</summary>
    public IReadOnlyList<AgeRatingKey> AgeRatings { get; init; } = [];

    /// <summary>Who is in it and where it streams, from the same TMDB request as everything above.</summary>
    public TitleEnrichment Enrichment { get; init; } = TitleEnrichment.Empty;
}
