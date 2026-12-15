using FlixFind.Data.Entities;

namespace FlixFind.Api.Catalog;

/// <summary>A country a person can pick as their own.</summary>
/// <param name="Code">ISO 3166-1 alpha-2 code, such as "GB".</param>
/// <param name="Name">English name; clients may translate it from the code.</param>
public sealed record CountryDto(string Code, string Name);

/// <summary>A streaming service offered in one country.</summary>
/// <param name="Slug">Stable code such as "prime-video". Key translations on this.</param>
/// <param name="Name">The service's name.</param>
/// <param name="AccessModel">How it is watched, such as "subscription" or "freeWithAds".</param>
/// <param name="LogoPath">TMDB image path, or null.</param>
public sealed record StreamingServiceDto(short ServiceId, string Slug, string Name, AccessModel AccessModel, string? LogoPath);
