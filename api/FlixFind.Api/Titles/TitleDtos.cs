using FlixFind.Data.Entities;

namespace FlixFind.Api.Titles;

/// <summary>The few facts needed to show a title as a poster or a list row.</summary>
/// <param name="Kind">"movie" or "tv".</param>
/// <param name="Name">The title in English.</param>
/// <param name="Year">Release year, or null when unknown.</param>
/// <param name="OriginCountry">ISO 3166-1 alpha-2 code of the main country it comes from.</param>
/// <param name="PosterPath">TMDB image path, or null.</param>
public sealed record TitleSummaryDto(long TitleId, Kind Kind, string Name, int? Year, string OriginCountry, string? PosterPath);
