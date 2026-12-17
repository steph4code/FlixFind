using System.ComponentModel.DataAnnotations;

namespace FlixFind.Api.Reactions;

/// <summary>Settings for reactions, read from the "Reactions" section of appsettings.json.</summary>
public sealed class ReactionOptions
{
    public const string SectionName = "Reactions";

    /// <summary>Most titles one person can mark as a favorite.</summary>
    [Range(1, 20)]
    public int MaxFavorites { get; set; } = 3;
}
