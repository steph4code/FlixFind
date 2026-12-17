namespace FlixFind.Data.Entities;

/// <summary>What a person thinks of a title. They pick one, so choosing another replaces the last.</summary>
public enum Reaction
{
    Liked,
    Okay,
    Disliked,

    /// <summary>Started it and stopped. A mild "not for me" that still lets the title show up in results.</summary>
    DidNotFinish,

    /// <summary>Never watched it and does not want to. Hides the title from results.</summary>
    DidNotWatch,
}

/// <summary>Maps <see cref="Reaction"/> to the text stored in account.user_title_reaction.reaction.</summary>
public static class ReactionColumn
{
    public static string ToDb(this Reaction value) => value switch
    {
        Reaction.Liked => "liked",
        Reaction.Okay => "okay",
        Reaction.Disliked => "disliked",
        Reaction.DidNotFinish => "did_not_finish",
        Reaction.DidNotWatch => "did_not_watch",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unmapped reaction value."),
    };

    public static Reaction FromDb(string value)
    {
        foreach (var v in Enum.GetValues<Reaction>())
            if (v.ToDb() == value) return v;
        throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown reaction in database.");
    }

    /// <summary>The SQL list for the CHECK constraint, built from the enum so the two cannot drift.</summary>
    public static string CheckList() => string.Join(",", Enum.GetValues<Reaction>().Select(r => $"'{r.ToDb()}'"));
}
