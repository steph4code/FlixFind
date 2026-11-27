namespace FlixFind.Data.Entities;

/// <summary>An IMDb title we could not match on TMDB. The matcher skips it until RetryDays has passed; matched titles live in catalog.title.</summary>
public sealed class TmdbMatchFailure
{
    public required string ImdbId { get; set; }
    public DateTimeOffset AttemptedAt { get; set; }
    public string? Error { get; set; }
}
