using FlixFind.Data.Entities;

namespace FlixFind.Api.Account;

/// <summary>The signed-in person's saved profile.</summary>
/// <param name="Subtitles">Subtitle choice. "any" until preferences are saved.</param>
/// <param name="HomeCountry">ISO 3166-1 alpha-2 code of the country whose streaming services to show, or null.</param>
/// <param name="HasPreferences">False until the person has saved preferences at least once.</param>
public sealed record AccountDto(Subtitles Subtitles, string? HomeCountry, bool HasPreferences);

/// <summary>The streaming services the person has picked.</summary>
/// <param name="ServiceIds">Ids from the streaming services list. Empty when they have none.</param>
public sealed record MyServicesDto(short[] ServiceIds);

/// <summary>Where the person watches. Saving replaces both fields completely and leaves subtitles alone.</summary>
/// <param name="HomeCountry">ISO 3166-1 alpha-2 code, such as "GB".</param>
/// <param name="ServiceIds">Services offered in that country. May be empty (the person skipped the step).</param>
public sealed record SaveServicesRequest(string HomeCountry, short[] ServiceIds);

/// <summary>The person's default filters. A single run can adjust them.</summary>
/// <param name="MinRating">Lowest IMDb rating (out of 10), or null for no limit.</param>
/// <param name="MinVotes">Fewest IMDb votes a title needs, or null for no limit.</param>
/// <param name="LeaveOut">Slugs of the content warnings to leave out. Empty when there are none.</param>
public sealed record MyFiltersDto(int? MinRating, int? MinVotes, string[] LeaveOut);

/// <summary>The person's default filters. Saving replaces all three completely.</summary>
/// <param name="MinRating">One of the offered ratings, or null for no limit.</param>
/// <param name="MinVotes">One of the offered vote counts, or null for no limit.</param>
/// <param name="LeaveOut">Slugs of active content warnings. May be empty.</param>
public sealed record SaveFiltersRequest(int? MinRating, int? MinVotes, string[] LeaveOut);

/// <summary>The person's standing preferences. Saving replaces them completely.</summary>
/// <param name="Subtitles">"any" or "english".</param>
/// <param name="HomeCountry">Optional ISO 3166-1 alpha-2 code, such as "GB". Null or blank clears it.</param>
public sealed record SavePreferencesRequest(Subtitles Subtitles, string? HomeCountry = null);

/// <summary>
/// The person's standing recommendation settings, applied to every search. Also the body of the save request,
/// which replaces all four completely.
/// </summary>
/// <param name="Subtitles">"any" or "english". English keeps titles originally made in English (no dubbing data yet).</param>
/// <param name="IncludeSeen">Recommend titles the person has already rated. Off by default.</param>
/// <param name="IncludeWatchlist">Recommend titles that are on their watchlist. On by default.</param>
/// <param name="IncludeSurprises">Mix a few picks from outside their usual taste into the first page. On by default.</param>
public sealed record RecommendationSettingsDto(Subtitles Subtitles, bool IncludeSeen, bool IncludeWatchlist, bool IncludeSurprises);
