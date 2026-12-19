namespace FlixFind.Data.Entities;

/// <summary>
/// A content tag that titles can carry and viewers can pick, such as the "feel_good" mood chip.
/// Maintained as content: rows are added, reordered and retired without a deploy.
/// </summary>
public sealed class Tag
{
    public short TagId { get; set; }

    /// <summary>Stable code such as "mind_bending". Clients key translations and saved choices on it.</summary>
    public required string Slug { get; set; }

    /// <summary>The group this tag belongs to (tag_category). Groups tags in pickers and in the LLM prompt.</summary>
    public short TagCategoryId { get; set; }

    /// <summary>English display name. Clients may override it with their own translation of the slug.</summary>
    public required string Label { get; set; }

    /// <summary>English guidance fed to the LLM so tags are applied consistently. Never sent to clients.</summary>
    public required string Description { get; set; }

    /// <summary>Lower comes first within a category.</summary>
    public short SortOrder { get; set; }

    /// <summary>False retires the tag: hidden from pickers, kept so existing references still resolve.</summary>
    public bool IsActive { get; set; } = true;
}
