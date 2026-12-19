using System.ComponentModel.DataAnnotations;

namespace FlixFind.Api.Search;

/// <summary>Settings for turning search text into a <see cref="SearchIntent"/>, read from the "Search" section of appsettings.json.</summary>
public sealed class SearchOptions
{
    public const string SectionName = "Search";

    /// <summary>The model that reads the search text. A small, fast one: a person is waiting.</summary>
    [Required]
    public string Model { get; set; } = "claude-haiku-5-5";

    /// <summary>How much effort the model puts in: low, medium, high or max.</summary>
    [RegularExpression("^(low|medium|high|max)$", ErrorMessage = "Effort must be low, medium, high or max.")]
    public string Effort { get; set; } = "low";

    /// <summary>Most tokens the model may write, thinking included.</summary>
    [Range(1024, 128_000)]
    public int MaxTokens { get; set; } = 4096;

    /// <summary>How long to wait for the model before falling back to a plain text search.</summary>
    [Range(1, 60)]
    public int TimeoutSeconds { get; set; } = 5;

    /// <summary>The model that writes the one-sentence "why" under each pick. A small, fast one: it runs inside the search.</summary>
    [Required]
    public string WhyModel { get; set; } = "claude-haiku-5-5";

    /// <summary>How much effort the "why" model puts in: low, medium, high or max.</summary>
    [RegularExpression("^(low|medium|high|max)$", ErrorMessage = "Effort must be low, medium, high or max.")]
    public string WhyEffort { get; set; } = "low";

    /// <summary>Most tokens the "why" model may write, thinking included. One short sentence per title, up to a page of titles.</summary>
    [Range(1024, 128_000)]
    public int WhyMaxTokens { get; set; } = 4096;

    /// <summary>
    /// Titles per "why" call. A page is split into batches of this size that run at the same time, so the wait is about one
    /// batch however long the page is: the time of a call grows with the number of sentences it writes.
    /// </summary>
    [Range(1, 50)]
    public int WhyBatchSize { get; set; } = 10;

    /// <summary>How long to wait for the "why" model before showing the picks without it.</summary>
    [Range(1, 60)]
    public int WhyTimeoutSeconds { get; set; } = 8;

    /// <summary>Longer search text is cut to this many characters.</summary>
    [Range(20, 2000)]
    public int MaxQueryLength { get; set; } = 300;

    [Range(1, 24 * 60)]
    public int VocabularyCacheMinutes { get; set; } = 60;

    [Range(1, 24 * 60)]
    public int IntentCacheMinutes { get; set; } = 60;

    /// <summary>How much the distance to the embedded search text counts, next to the distance to the reference titles.</summary>
    [Range(0, 1)]
    public double TextWeight { get; set; } = 0.5;

    /// <summary>How much the distance to the nearest reference title counts. A title only has to be close to one of them.</summary>
    [Range(0, 1)]
    public double ReferenceWeight { get; set; } = 0.5;

    /// <summary>Subtracted from cosine distance at an IMDb rating of 10, scaled down in proportion for lower ratings. Unrated titles get none.</summary>
    [Range(0, 1)]
    public double RatingBoost { get; set; } = 0.02;

    /// <summary>
    /// How much a person's taste (what they liked, disliked or did not finish) moves the ranking. Taste closeness is
    /// a similarity difference, so this multiplies it before it is subtracted from cosine distance.
    /// </summary>
    [Range(0, 1)]
    public double TasteWeight { get; set; } = 0.15;

    /// <summary>How much a title's closeness to the nearest disliked title cancels out of its taste score.</summary>
    [Range(0, 1)]
    public double DislikePenalty { get; set; } = 0.5;

    /// <summary>How much a title's closeness to the nearest did-not-finish title cancels out of its taste score.</summary>
    [Range(0, 1)]
    public double DidNotFinishPenalty { get; set; } = 0.25;

    /// <summary>How much extra a title's closeness to the nearest favorite counts, on top of it being close to a liked title.</summary>
    [Range(0, 1)]
    public double FavoriteBonus { get; set; } = 1.0;

    /// <summary>Most the shared tags of the titles they like can subtract from the score: all of them on a title earns this much.</summary>
    [Range(0, 1)]
    public double TasteTagWeight { get; set; } = 0.12;

    /// <summary>Most the shared genres of the titles they like can subtract from the score.</summary>
    [Range(0, 1)]
    public double TasteGenreWeight { get; set; } = 0.06;

    /// <summary>Subtracted from the score of a title that shares no origin country with any favorite, to bring in titles from elsewhere.</summary>
    [Range(0, 1)]
    public double ForeignBoost { get; set; } = 0.03;

    /// <summary>Most tags kept as common ground between the titles they like.</summary>
    [Range(1, 50)]
    public int MaxSignatureTags { get; set; } = 8;

    /// <summary>Most genres kept as common ground between the titles they like.</summary>
    [Range(1, 20)]
    public int MaxSignatureGenres { get; set; } = 3;

    /// <summary>The newest this many liked, disliked and did-not-finish titles shape taste, each. Older ones are ignored.</summary>
    [Range(1, 500)]
    public int MaxTasteTitles { get; set; } = 50;

    /// <summary>
    /// With taste in play, this many of the best titles by relevance are re-ranked by taste, so a search shows at most
    /// this many results across all its pages.
    /// </summary>
    [Range(20, 1000)]
    public int TastePoolSize { get; set; } = 200;

    /// <summary>Picks from outside a person's usual taste mixed into page 1 when they have surprises on. 0 turns it off.</summary>
    [Range(0, 5)]
    public int SurpriseSlots { get; set; } = 2;

    /// <summary>A title counts as outside the person's taste when its taste closeness is at or below this. Closeness is a similarity sum, so tune it against real data.</summary>
    [Range(-2, 3)]
    public double SurpriseCloseness { get; set; } = 0.5;

    /// <summary>Where the first surprise goes on page 1 (1 is the top).</summary>
    [Range(1, 100)]
    public int SurpriseFirstPosition { get; set; } = 3;

    /// <summary>How many places apart surprises go on page 1.</summary>
    [Range(1, 100)]
    public int SurpriseSpacing { get; set; } = 3;

    /// <summary>Subtracted from cosine distance per matching include tag; a central tag counts double.</summary>
    [Range(0, 1)]
    public double TagBoost { get; set; } = 0.03;

    /// <summary>Subtracted from cosine distance per matching tag the person's own notes named, on top of <see cref="TagBoost"/>; a central tag counts double. Moods are tone, notes are what they want, so this is larger.</summary>
    [Range(0, 1)]
    public double NoteTagBoost { get; set; } = 0.09;

    /// <summary>Subtracted from cosine distance when the title is about one of the places asked for.</summary>
    [Range(0, 1)]
    public double PlaceBoost { get; set; } = 0.03;

    /// <summary>Subtracted from cosine distance when the title is about one of the subjects asked for.</summary>
    [Range(0, 1)]
    public double SubjectBoost { get; set; } = 0.03;

    /// <summary>Titles per page.</summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    /// <summary>Most "like X" titles looked up for one search.</summary>
    [Range(0, 10)]
    public int MaxReferenceTitles { get; set; } = 5;

    /// <summary>How close a title's name must be (trigram similarity) to count as the title a person named, when no name matches exactly.</summary>
    [Range(0.1, 1)]
    public double TrigramThreshold { get; set; } = 0.5;

    /// <summary>Searches one IP address may make per minute. Each one costs a model call.</summary>
    [Range(1, 10_000)]
    public int RateLimitPerMinute { get; set; } = 10;
}
