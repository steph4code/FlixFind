using System.ComponentModel.DataAnnotations;

namespace FlixFind.Ai.Embedding;

/// <summary>Settings for Voyage AI embeddings, read from the "Voyage" section. The key comes from user secrets in Development, and the Voyage__ApiKey environment variable elsewhere.</summary>
public sealed class VoyageOptions
{
    public const string SectionName = "Voyage";

    [Required(ErrorMessage = "Voyage:ApiKey is not set. Use user secrets in Development, or the Voyage__ApiKey environment variable.")]
    public string ApiKey { get; set; } = "";

    /// <summary>The embedding model. Search queries must be embedded with the same model as the titles.</summary>
    [Required]
    public string Model { get; set; } = "voyage-4";

    /// <summary>Vector size. Fixed at 1024 because catalog.title.embedding is halfvec(1024); changing it needs a migration.</summary>
    [AllowedValues(1024, ErrorMessage = "Dimensions must be 1024 to match the halfvec(1024) column.")]
    public int Dimensions { get; set; } = 1024;

    /// <summary>Titles sent to Voyage in one request. Voyage accepts up to 1000.</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; } = 128;

    /// <summary>Most titles embedded in one run.</summary>
    [Range(0, int.MaxValue)]
    public int MaxTitlesPerRun { get; set; } = 5000;

    /// <summary>How many times to retry a failed Voyage request (a 408, 429 or 5xx) before giving up. 0 means no retries.</summary>
    [Range(0, int.MaxValue)]
    public int MaxRetries { get; set; } = 4;

    /// <summary>Seconds to wait before the first retry. Each later retry waits longer.</summary>
    [Range(0, int.MaxValue)]
    public int RetrySeconds { get; set; } = 1;

    /// <summary>What gets stored in title.embedding_model, such as "voyage-4@1024".</summary>
    public string StoredModel => $"{Model}@{Dimensions}";
}
