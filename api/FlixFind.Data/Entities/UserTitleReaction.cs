namespace FlixFind.Data.Entities;

/// <summary>What one person thinks of one title. At most one row per person and title.</summary>
public sealed class UserTitleReaction
{
    public int UserId { get; set; }
    public long TitleId { get; set; }
    public Reaction Reaction { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
