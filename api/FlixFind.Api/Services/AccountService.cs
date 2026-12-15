using FlixFind.Api.Account;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Services;

/// <summary>
/// The signed-in person's account: just-in-time provisioning, reading the profile and saving preferences.
/// Knows nothing about HTTP; endpoints turn its results into responses.
/// </summary>
public sealed class AccountService(FlixFindDbContext db)
{
    /// <summary>Returns the person's profile, creating their account record on the first call.</summary>
    public async Task<AccountDto> GetAsync(string sub, CancellationToken ct)
    {
        var userId = await GetOrCreateUserIdAsync(sub, ct);
        return await LoadAsync(userId, ct);
    }

    /// <summary>Validates, then replaces the person's preferences completely. Nothing is written when validation fails.</summary>
    public async Task<SavePreferencesResult> SavePreferencesAsync(string sub, SavePreferencesRequest request, CancellationToken ct)
    {
        var homeCountry = string.IsNullOrWhiteSpace(request.HomeCountry) ? null : request.HomeCountry.Trim().ToUpperInvariant();

        var errors = new Dictionary<string, string[]>();
        if (!Enum.IsDefined(request.Subtitles))
            errors["subtitles"] = [$"Use one of: {string.Join(", ", Enum.GetValues<Subtitles>().Select(s => s.ToDb()))}."];
        if (homeCountry is not null && !await db.Countries.AsNoTracking().AnyAsync(c => c.Code == homeCountry, ct))
            errors["homeCountry"] = [$"Not a known country code: {homeCountry}."];

        if (errors.Count > 0) return SavePreferencesResult.Invalid(errors);

        var userId = await GetOrCreateUserIdAsync(sub, ct);

        // One row, one statement: overlapping saves just take turns, and repeating a save changes nothing.
        var now = DateTimeOffset.UtcNow;
        await db.Users.Where(u => u.UserId == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.Subtitles, request.Subtitles)
                .SetProperty(u => u.HomeCountry, homeCountry)
                .SetProperty(u => u.PreferencesSavedAt, now)
                .SetProperty(u => u.UpdatedAt, now), ct);

        return SavePreferencesResult.Saved(await LoadAsync(userId, ct));
    }

    /// <summary>
    /// Returns the user id for a Cognito sub, creating the row if needed. Safe under concurrency:
    /// the unique index on cognito_sub decides, and the loser of a race just reads the winner's row.
    /// </summary>
    private async Task<int> GetOrCreateUserIdAsync(string sub, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO account."user" (cognito_sub) VALUES ({sub}) ON CONFLICT (cognito_sub) DO NOTHING""", ct);

        return await db.Users.AsNoTracking()
            .Where(u => u.CognitoSub == sub)
            .Select(u => u.UserId)
            .SingleAsync(ct);
    }

    private async Task<AccountDto> LoadAsync(int userId, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => new AccountDto(u.Subtitles, u.HomeCountry, u.PreferencesSavedAt != null))
            .SingleAsync(ct);
}

/// <summary>Either the saved profile or the field errors that stopped the save.</summary>
public sealed record SavePreferencesResult(AccountDto? Account, Dictionary<string, string[]>? Errors)
{
    public static SavePreferencesResult Saved(AccountDto account) => new(account, null);
    public static SavePreferencesResult Invalid(Dictionary<string, string[]> errors) => new(null, errors);
}
