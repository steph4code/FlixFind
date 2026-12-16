namespace FlixFind.Data.Entities;

/// <summary>A person credited on titles (director, creator, writer or cast), from TMDB.</summary>
public sealed class Person
{
    public long PersonId { get; set; }
    public int TmdbPersonId { get; set; }
    public required string Name { get; set; }
    public string? KnownForDepartment { get; set; }

    /// <summary>TMDB headshot path.</summary>
    public string? ProfilePath { get; set; }
}

/// <summary>One person's role on one title. A person can hold several roles on the same title.</summary>
public sealed class TitleCredit
{
    public static class Roles
    {
        public const string Director = "director";
        public const string Creator = "creator";
        public const string Writer = "writer";
        public const string Cast = "cast";

        public static readonly string[] All = [Director, Creator, Writer, Cast];
    }

    public long TitleId { get; set; }
    public long PersonId { get; set; }
    public required string Role { get; set; }

    /// <summary>The character played, for cast.</summary>
    public string? Character { get; set; }

    /// <summary>Cast billing position; keep only the top ones (below 10).</summary>
    public short? BillingOrder { get; set; }
}
