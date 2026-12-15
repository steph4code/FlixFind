using FlixFind.Data.Entities;

namespace FlixFind.Api.Account;

/// <summary>The signed-in person's saved profile.</summary>
/// <param name="Subtitles">Subtitle choice. "any" until preferences are saved.</param>
/// <param name="HomeCountry">ISO 3166-1 alpha-2 code of the country whose streaming services to show, or null.</param>
/// <param name="HasPreferences">False until the person has saved preferences at least once.</param>
public sealed record AccountDto(Subtitles Subtitles, string? HomeCountry, bool HasPreferences);

/// <summary>The person's standing preferences. Saving replaces them completely.</summary>
/// <param name="Subtitles">"any" or "english".</param>
/// <param name="HomeCountry">Optional ISO 3166-1 alpha-2 code, such as "GB". Null or blank clears it.</param>
public sealed record SavePreferencesRequest(Subtitles Subtitles, string? HomeCountry = null);
