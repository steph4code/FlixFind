using System.ComponentModel.DataAnnotations;

namespace FlixFind.Import.Tmdb;

/// <summary>Settings for the TMDB API, read from the "Tmdb" section. The token comes from user secrets in Development, and the Tmdb__ReadAccessToken environment variable elsewhere.</summary>
public sealed class TmdbOptions
{
    public const string SectionName = "Tmdb";

    /// <summary>TMDB "API Read Access Token" (a bearer token). Required.</summary>
    [Required(ErrorMessage = "Tmdb:ReadAccessToken is not set. Use user secrets in Development, or the Tmdb__ReadAccessToken environment variable.")]
    public string ReadAccessToken { get; set; } = "";
}
