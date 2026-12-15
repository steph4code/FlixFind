namespace FlixFind.Data.Entities;

/// <summary>
/// A signed-in person. Cognito owns identity (email, name, password), so only its stable
/// <c>sub</c> is kept here, for every sign-in method including Google.
/// </summary>
public sealed class User
{
    public int UserId { get; set; }

    /// <summary>The Cognito <c>sub</c> claim. Unique.</summary>
    public required string CognitoSub { get; set; }

    /// <summary>Default for recommendations. A single run can override it.</summary>
    public Subtitles Subtitles { get; set; } = Subtitles.Any;

    /// <summary>ISO 3166-1 alpha-2 code of the country whose streaming services to show. Null until chosen.</summary>
    public string? HomeCountry { get; set; }

    /// <summary>When the person last saved their preferences. Null until they first do.</summary>
    public DateTimeOffset? PreferencesSavedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
