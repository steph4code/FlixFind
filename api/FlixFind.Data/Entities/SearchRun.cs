namespace FlixFind.Data.Entities;

/// <summary>
/// One search, saved for debugging: what the person typed, what was understood, what steered the ranking, what came
/// back and why each title was said to fit. Read it with SQL when a result looks wrong; nothing in the app reads it.
/// The JSON columns hold plain JSON so their shape can change without a migration.
/// </summary>
public sealed class SearchRun
{
    public Guid RunId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The signed-in person's id, or null for a visitor (or after their account is deleted). No email or name is stored.</summary>
    public int? UserId { get; set; }

    /// <summary>The country whose streaming services were used, when there was one.</summary>
    public string? Country { get; set; }

    public int Page { get; set; }

    /// <summary>The text exactly as it reached the search.</summary>
    public required string SearchText { get; set; }

    /// <summary>How long the whole search took, the "why" call included.</summary>
    public int DurationMs { get; set; }

    /// <summary>What the search text was understood to mean (<c>SearchIntentDto</c>).</summary>
    public required string Intent { get; set; }

    /// <summary>The "like X" titles that were found: [{"titleId":1,"title":"...","year":2010}].</summary>
    public required string References { get; set; }

    /// <summary>The titles that shaped taste: {"liked":[{"titleId":1,"title":"..."}],"favorites":[...]}. Null when taste was not used.</summary>
    public string? Taste { get; set; }

    /// <summary>The page, best first: [{"rank":1,"titleId":1,"title":"...","why":"...","similarTo":"..."}].</summary>
    public required string Results { get; set; }

    /// <summary>The "why" model call: its model, effort, token counts, how long it took, and the error when it failed. Null when it was not made.</summary>
    public string? WhyCall { get; set; }
}
