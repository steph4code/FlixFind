namespace FlixFind.Data.Entities;

/// <summary>Which subtitle languages a person is happy to watch with.</summary>
public enum Subtitles
{
    /// <summary>Any language, with subtitles.</summary>
    Any,

    /// <summary>English only (dubbed or original).</summary>
    English,
}

/// <summary>Maps <see cref="Subtitles"/> to the text stored in account.user.subtitles.</summary>
public static class SubtitlesColumn
{
    public static string ToDb(this Subtitles value) => value switch
    {
        Subtitles.Any => "any",
        Subtitles.English => "english",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unmapped subtitles value."),
    };

    public static Subtitles FromDb(string value)
    {
        foreach (var v in Enum.GetValues<Subtitles>())
            if (v.ToDb() == value) return v;
        throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown subtitles in database.");
    }

    /// <summary>The SQL list for the CHECK constraint, built from the enum so the two cannot drift.</summary>
    public static string CheckList() => string.Join(",", Enum.GetValues<Subtitles>().Select(s => $"'{s.ToDb()}'"));
}
