namespace FlixFind.Data.Entities;

/// <summary>
/// What a tag is about. Code branches on these (mood chips, "avoid" chips, what "why" text may mention),
/// so adding one means adding code, and the compiler flags every exhaustive switch that misses it.
/// </summary>
public enum TagType
{
    /// <summary>Shown as a mood chip.</summary>
    Mood,
    Theme,
    Setting,
    Era,
    Pace,

    /// <summary>Shown as an "avoid" chip; never mentioned in "why" text.</summary>
    ContentWarning,
    Format,
    Reception,
}

/// <summary>Maps <see cref="TagType"/> to the snake_case text stored in catalog.tag.tag_type.</summary>
public static class TagTypeColumn
{
    public static string ToDb(this TagType type) => type switch
    {
        TagType.Mood => "mood",
        TagType.Theme => "theme",
        TagType.Setting => "setting",
        TagType.Era => "era",
        TagType.Pace => "pace",
        TagType.ContentWarning => "content_warning",
        TagType.Format => "format",
        TagType.Reception => "reception",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unmapped tag type."),
    };

    public static TagType FromDb(string value)
    {
        foreach (var type in Enum.GetValues<TagType>())
            if (type.ToDb() == value) return type;
        throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown tag_type in database.");
    }

    /// <summary>The SQL list for the CHECK constraint, built from the enum so the two cannot drift.</summary>
    public static string CheckList() => string.Join(",", Enum.GetValues<TagType>().Select(t => $"'{t.ToDb()}'"));
}
