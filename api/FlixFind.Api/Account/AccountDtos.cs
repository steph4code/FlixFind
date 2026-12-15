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

/// <summary>The person's standing preferences. Saving replaces them completely.</summary>
/// <param name="Subtitles">"any" or "english".</param>
/// <param name="HomeCountry">Optional ISO 3166-1 alpha-2 code, such as "GB". Null or blank clears it.</param>
public sealed record SavePreferencesRequest(Subtitles Subtitles, string? HomeCountry = null);
