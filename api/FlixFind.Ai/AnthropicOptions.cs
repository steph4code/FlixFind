using System.ComponentModel.DataAnnotations;

namespace FlixFind.Ai;

/// <summary>Settings for the Anthropic API, read from the "Anthropic" section. The key comes from user secrets in Development, and the Anthropic__ApiKey environment variable elsewhere.</summary>
public sealed class AnthropicOptions
{
    public const string SectionName = "Anthropic";

    [Required(ErrorMessage = "Anthropic:ApiKey is not set. Use user secrets in Development, or the Anthropic__ApiKey environment variable.")]
    public string ApiKey { get; set; } = "";
}
