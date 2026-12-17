using System.ComponentModel.DataAnnotations;

namespace FlixFind.Import.Classification;

/// <summary>Settings for the Anthropic API, read from the "Anthropic" section. The key comes from user secrets in Development, and the Anthropic__ApiKey environment variable elsewhere.</summary>
public sealed class AnthropicOptions
{
    public const string SectionName = "Anthropic";

    [Required(ErrorMessage = "Anthropic:ApiKey is not set. Use user secrets in Development, or the Anthropic__ApiKey environment variable.")]
    public string ApiKey { get; set; } = "";
}

/// <summary>Settings for classifying titles with the Message Batches API, read from the "Classification" section of appsettings.json.</summary>
public sealed class ClassificationOptions
{
    public const string SectionName = "Classification";

    /// <summary>The model that classifies titles.</summary>
    [Required]
    public string Model { get; set; } = "claude-sonnet-5-5";

    /// <summary>Used instead of <see cref="Model"/> for a title whose last attempt was refused.</summary>
    [Required]
    public string FallbackModel { get; set; } = "claude-sonnet-5";

    /// <summary>How much effort the model puts in: low, medium, high or max.</summary>
    [RegularExpression("^(low|medium|high|max)$", ErrorMessage = "Effort must be low, medium, high or max.")]
    public string Effort { get; set; } = "medium";

    /// <summary>Most tokens the model may write per title, thinking included.</summary>
    [Range(1024, 128_000)]
    public int MaxTokens { get; set; } = 16_000;

    /// <summary>A label kept on each result, so you can tell which wording of the instructions produced it. Change it when you change the prompt by hand.</summary>
    public string PromptVersion { get; set; } = "";

    public WebSearchOptions WebSearch { get; set; } = new();

    /// <summary>Most titles submitted in one run. Keeps a night's spend predictable while the backlog is worked off.</summary>
    [Range(0, int.MaxValue)]
    public int MaxTitlesPerRun { get; set; } = 1000;

    /// <summary>A title that failed this many times is left alone. Raise it, or clear its failures, to try again.</summary>
    [Range(1, int.MaxValue)]
    public int MaxAttempts { get; set; } = 3;
}

public sealed class WebSearchOptions
{
    /// <summary>
    /// Run the second pass: a separate batch that searches the web for the content warnings classification left
    /// "unknown". Search is never part of the classification request itself, because the search tool plus the full
    /// output schema is too large for the API to compile. A search turn can also pause, and a batch cannot resume
    /// it, so some titles fail and are retried on a later run. Try it on a small run first.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>Most searches the model may make per title.</summary>
    [Range(1, 20)]
    public int MaxUses { get; set; } = 5;

    /// <summary>Most titles sent to the warning check in one run. Search costs more than classification alone, so this is kept lower.</summary>
    [Range(0, int.MaxValue)]
    public int MaxTitlesPerRun { get; set; } = 250;
}
