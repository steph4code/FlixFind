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

    /// <summary>Returns the ids of the services the person has picked.</summary>
    public async Task<MyServicesDto> GetServicesAsync(string sub, CancellationToken ct)
    {
        var userId = await GetOrCreateUserIdAsync(sub, ct);
        var ids = await db.UserServices.AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderBy(s => s.ServiceId)
            .Select(s => s.ServiceId)
            .ToArrayAsync(ct);
        return new MyServicesDto(ids);
    }

    /// <summary>
    /// Validates, then replaces the person's home country and services together. Every service must be
    /// offered in that country. Nothing is written when validation fails.
    /// </summary>
    public async Task<SaveServicesResult> SaveServicesAsync(string sub, SaveServicesRequest request, CancellationToken ct)
    {
        var homeCountry = request.HomeCountry?.Trim().ToUpperInvariant();
        var wanted = (request.ServiceIds ?? []).Distinct().ToArray();

        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrEmpty(homeCountry) || !await db.Countries.AsNoTracking().AnyAsync(c => c.Code == homeCountry, ct))
        {
            errors["homeCountry"] = [$"Not a known country code: {request.HomeCountry}."];
        }
        else if (wanted.Length > 0)
        {
            var offered = await db.StreamingServices.AsNoTracking()
                .Where(s => wanted.Contains(s.ServiceId) && s.CountryCodes.Contains(homeCountry))
                .Select(s => s.ServiceId)
                .ToListAsync(ct);
            var unavailable = wanted.Except(offered).ToArray();
            if (unavailable.Length > 0)
                errors["serviceIds"] = [$"Not offered in {homeCountry}: {string.Join(", ", unavailable)}."];
        }

        if (errors.Count > 0) return SaveServicesResult.Invalid(errors);

        var userId = await GetOrCreateUserIdAsync(sub, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Lock the person's row so overlapping saves take turns instead of fighting over the same keys.
        await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM account."user" WHERE user_id = {userId} FOR UPDATE""", ct);

        await db.UserServices.Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
        // Raw insert, so the context never tracks these rows and a later save on the same context can't collide.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO account.user_service (user_id, service_id) SELECT {userId}, unnest({wanted}::smallint[])""", ct);

        var now = DateTimeOffset.UtcNow;
        await db.Users.Where(u => u.UserId == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.HomeCountry, homeCountry)
                .SetProperty(u => u.UpdatedAt, now), ct);
        await tx.CommitAsync(ct);

        return SaveServicesResult.Saved(new MyServicesDto(wanted.Order().ToArray()));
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

/// <summary>Either the saved services or the field errors that stopped the save.</summary>
public sealed record SaveServicesResult(MyServicesDto? Services, Dictionary<string, string[]>? Errors)
{
    public static SaveServicesResult Saved(MyServicesDto services) => new(services, null);
    public static SaveServicesResult Invalid(Dictionary<string, string[]> errors) => new(null, errors);
}

/// <summary>Either the saved profile or the field errors that stopped the save.</summary>
public sealed record SavePreferencesResult(AccountDto? Account, Dictionary<string, string[]>? Errors)
{
    public static SavePreferencesResult Saved(AccountDto account) => new(account, null);
    public static SavePreferencesResult Invalid(Dictionary<string, string[]> errors) => new(null, errors);
}
