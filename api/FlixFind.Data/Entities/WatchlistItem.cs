namespace FlixFind.Data.Entities;

/// <summary>A title one person saved to watch later. At most one row per person and title.</summary>
public sealed class WatchlistItem
{
    public int UserId { get; set; }
    public long TitleId { get; set; }

    /// <summary>When they saved it. The watchlist lists newest first.</summary>
    public DateTimeOffset AddedAt { get; set; }

    /// <summary>True once they took it off the list. The row is kept; the watchlist only lists rows where this is false.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>When they took it off the list. Null while it is on the list.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>
    /// Where the save came from, as a short code the client translates: <c>liked:&lt;titleId&gt;</c>,
    /// <c>mood:&lt;slug&gt;</c>, <c>country:&lt;code&gt;</c> or <c>picks</c>. Plain text, at most 100 characters; null when unknown.
    /// </summary>
    public string? Source { get; set; }
}
