namespace FlixFind.Data.Entities;

/// <summary>
/// What one person thinks of one title. At most one row per person and title. A row always says something: a rating,
/// that they did not finish it, or both. "Haven't seen it" is no row at all.
/// </summary>
public sealed class UserTitleReaction
{
    public int UserId { get; set; }
    public long TitleId { get; set; }

    /// <summary>Null when they only said they did not finish it.</summary>
    public Rating? Rating { get; set; }

    /// <summary>Started it and stopped. A mild "not for me" that still lets the title show up in results.</summary>
    public bool DidNotFinish { get; set; }

    /// <summary>One of the few titles they love most. Only a liked title can be a favorite.</summary>
    public bool IsFavorite { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
