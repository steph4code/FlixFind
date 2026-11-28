namespace FlixFind.Import.Matching;

/// <summary>One row of staging.candidate: an IMDb title the import will try to match on TMDB.</summary>
public sealed record Candidate(
    string ImdbId,
    string TitleType,
    string PrimaryTitle,
    string? OriginalTitle,
    int? StartYear,
    int? EndYear,
    int? RuntimeMinutes,
    decimal? ImdbRating,
    int? ImdbVotes,
    int? SeasonCount,
    int? EpisodeCount);
