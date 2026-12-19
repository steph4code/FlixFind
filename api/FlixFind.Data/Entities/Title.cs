using Pgvector;

namespace FlixFind.Data.Entities;

/// <summary>A movie or tv show in the catalog. Never hard-deleted: IsActive goes false when TMDB drops it.</summary>
public sealed class Title
{
    public static class Statuses
    {
        public const string Released = "released";
        public const string Ongoing = "ongoing";
        public const string Ended = "ended";
        public const string Canceled = "canceled";
    }

    public long TitleId { get; set; }
    public Kind Kind { get; set; }
    public int TmdbId { get; set; }
    public required string ImdbId { get; set; }
    public string? WikidataId { get; set; }
    public required string DisplayTitle { get; set; }
    public required string OriginalTitle { get; set; }
    public required string OriginalLanguage { get; set; }

    /// <summary>TMDB order; the first entry is the primary country.</summary>
    public required string[] OriginCountries { get; set; }

    /// <summary>TMDB's overview, shown to users and given to the classifier. Never replaced by the classifier.</summary>
    public string? Overview { get; set; }

    /// <summary>The classifier's spoiler-free overview, written for search. This is the text that gets embedded. Null until classified, or when the model gave none.</summary>
    public string? SearchOverview { get; set; }

    /// <summary>A spoiler-free hook of under 15 words that makes someone curious: the premise plus how it feels to watch. Written by the classifier from the TMDB overview. Null until classified, or when the model gave none.</summary>
    public string? Tagline { get; set; }
    public required string Status { get; set; }
    public bool IsLimitedSeries { get; set; }
    public DateOnly? ReleaseDate { get; set; }
    public DateOnly? LastAirDate { get; set; }
    public int? RuntimeMinutes { get; set; }
    public short? SeasonCount { get; set; }
    public int? EpisodeCount { get; set; }
    public string? PosterPath { get; set; }
    public string? BackdropPath { get; set; }
    public decimal? ImdbRating { get; set; }
    public int? ImdbVotes { get; set; }
    public bool IsActive { get; set; } = true;

    // Classification from the LLM. Null until the title has been classified.
    public short? FormatId { get; set; }
    public short? AudienceId { get; set; }
    public short? BasedOnId { get; set; }
    public short? ProtagonistAgeId { get; set; }
    public short? EndingId { get; set; }
    public short? TimePeriodId { get; set; }

    // Facts the LLM extracts, kept as arrays rather than tables. All are embedded. Search filters on the four
    // about_* arrays (GIN-indexed, use && or @>); StoryElements is only read.
    public string[] StoryElements { get; set; } = [];
    public string[] AboutPeople { get; set; } = [];
    public string[] AboutEvents { get; set; } = [];
    public string[] AboutPlaces { get; set; } = [];
    public string[] AboutSubjects { get; set; } = [];

    /// <summary>Embedding of the overview, subjects, places, people and events. Null until generated.</summary>
    public HalfVector? Embedding { get; set; }

    /// <summary>Model and size that made <see cref="Embedding"/>, such as "voyage-4@1024". Set exactly when Embedding is.</summary>
    public string? EmbeddingModel { get; set; }

    /// <summary>When the import last saved this title's cast, crew and streaming availability from TMDB. Null until it has.</summary>
    public DateTimeOffset? TmdbEnrichedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>The import run that added this title. Null for titles added before runs were recorded.</summary>
    public Guid? CreatedByRunId { get; set; }
}
