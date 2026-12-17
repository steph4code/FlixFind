namespace FlixFind.Data.Entities;

/// <summary>A title one person saved to watch later. At most one row per person and title.</summary>
public sealed class WatchlistItem
{
    public int UserId { get; set; }
    public long TitleId { get; set; }

    /// <summary>When they saved it. The watchlist lists newest first.</summary>
    public DateTimeOffset AddedAt { get; set; }
}
