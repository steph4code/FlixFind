namespace FlixFind.Data.Entities;

/// <summary>
/// One row of a small closed vocabulary the LLM picks from, such as a format or an ending. Maintained as
/// content: rows are added, reordered and retired without a deploy. Each vocabulary is its own table so
/// foreign keys keep a title's values valid.
/// </summary>
public abstract class LookupEntry
{
    /// <summary>Assigned by hand, never generated.</summary>
    public short Id { get; set; }

    /// <summary>Stable code such as "sci_fi" or "1980s". The LLM returns it; clients key translations on it.</summary>
    public required string Slug { get; set; }

    /// <summary>English display name. Clients may override it with their own translation of the slug.</summary>
    public required string Label { get; set; }

    /// <summary>English guidance fed to the LLM so values are applied consistently. Never sent to clients.</summary>
    public required string Description { get; set; }

    /// <summary>Lower comes first.</summary>
    public short SortOrder { get; set; }

    /// <summary>False retires the row: hidden from pickers, kept so existing references still resolve.</summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>What a title is made of: live action, anime, documentary and so on.</summary>
public sealed class Format : LookupEntry;

/// <summary>Who a title is made for: preschool to adult.</summary>
public sealed class Audience : LookupEntry;

/// <summary>What a title is adapted from: a book, a true story, an earlier film.</summary>
public sealed class BasedOn : LookupEntry;

/// <summary>How old the main characters are.</summary>
public sealed class ProtagonistAge : LookupEntry;

/// <summary>How the story ends: happy, bittersweet, open and so on.</summary>
public sealed class Ending : LookupEntry;

/// <summary>When the story is set (not when it was made). Sort order is chronological.</summary>
public sealed class TimePeriod : LookupEntry;

/// <summary>A genre a title can have, several per title.</summary>
public sealed class Genre : LookupEntry;

/// <summary>Something a viewer may want to avoid, such as graphic violence or flashing lights.</summary>
public sealed class ContentWarning : LookupEntry
{
    /// <summary>English guidance on what does not count as this warning, fed to the LLM next to <see cref="LookupEntry.Description"/>. Never sent to clients.</summary>
    public string? DoesNotCount { get; set; }
}

/// <summary>A group of tags, such as "themes" or "settings". Groups tags in pickers and in the LLM prompt.</summary>
public sealed class TagCategory : LookupEntry;
