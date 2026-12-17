namespace FlixFind.Data.Entities;

/// <summary>What a person thought of a title they watched. They pick one, so choosing another replaces the last.</summary>
public enum Rating
{
    Liked,
    Okay,
    Disliked,
}

/// <summary>Maps <see cref="Rating"/> to the text stored in account.user_title_reaction.rating.</summary>
public static class RatingColumn
{
    public static string ToDb(this Rating value) => value switch
    {
        Rating.Liked => "liked",
        Rating.Okay => "okay",
        Rating.Disliked => "disliked",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unmapped rating value."),
    };

    public static Rating FromDb(string value)
    {
        foreach (var v in Enum.GetValues<Rating>())
            if (v.ToDb() == value) return v;
        throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown rating in database.");
    }

    /// <summary>The SQL list for the CHECK constraint, built from the enum so the two cannot drift.</summary>
    public static string CheckList() => string.Join(",", Enum.GetValues<Rating>().Select(r => $"'{r.ToDb()}'"));
}
