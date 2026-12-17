using FlixFind.Api.Common;
using FlixFind.Api.FilterOptions;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Account;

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
    public async Task<ServiceResult<AccountDto>> SavePreferencesAsync(string sub, SavePreferencesRequest request, CancellationToken ct)
    {
        var homeCountry = NormalizeCountry(request.HomeCountry);

        var errors = new Dictionary<string, string[]>();
        if (!Enum.IsDefined(request.Subtitles))
            errors["subtitles"] = [$"Use one of: {string.Join(", ", Enum.GetValues<Subtitles>().Select(s => s.ToDb()))}."];
        if (homeCountry is not null && !await CountryExistsAsync(homeCountry, ct))
            errors["homeCountry"] = [$"Not a known country code: {homeCountry}."];

        if (errors.Count > 0) return ServiceResult<AccountDto>.Invalid(errors);

        var userId = await GetOrCreateUserIdAsync(sub, ct);

        // One row, one statement: overlapping saves just take turns, and repeating a save changes nothing.
        var now = DateTimeOffset.UtcNow;
        await db.Users.Where(u => u.UserId == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.Subtitles, request.Subtitles)
                .SetProperty(u => u.HomeCountry, homeCountry)
                .SetProperty(u => u.PreferencesSavedAt, now)
                .SetProperty(u => u.UpdatedAt, now), ct);

        return ServiceResult<AccountDto>.Ok(await LoadAsync(userId, ct));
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
    public async Task<ServiceResult<MyServicesDto>> SaveServicesAsync(string sub, SaveServicesRequest request, CancellationToken ct)
    {
        var homeCountry = NormalizeCountry(request.HomeCountry);
        var wanted = (request.ServiceIds ?? []).Distinct().ToArray();

        var errors = new Dictionary<string, string[]>();
        if (homeCountry is null || !await CountryExistsAsync(homeCountry, ct))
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

        if (errors.Count > 0) return ServiceResult<MyServicesDto>.Invalid(errors);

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

        return ServiceResult<MyServicesDto>.Ok(new MyServicesDto(wanted.Order().ToArray()));
    }

    /// <summary>Returns the person's default filters. Warnings that have since been retired are left out.</summary>
    public async Task<MyFiltersDto> GetFiltersAsync(string sub, CancellationToken ct)
    {
        var userId = await GetOrCreateUserIdAsync(sub, ct);

        var limits = await db.Users.AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => new { u.DefaultMinRating, u.DefaultMinVotes })
            .SingleAsync(ct);
        var leaveOut = await db.UserDefaultExclusions.AsNoTracking()
            .Where(e => e.UserId == userId)
            .Join(db.ContentWarnings.Where(w => w.IsActive), e => e.ContentWarningId, w => w.Id, (e, w) => w)
            .OrderBy(w => w.SortOrder)
            .ThenBy(w => w.Id)
            .Select(w => w.Slug)
            .ToArrayAsync(ct);

        return new MyFiltersDto(limits.DefaultMinRating, limits.DefaultMinVotes, leaveOut);
    }

    /// <summary>
    /// Validates, then replaces the person's default filters completely. Every warning must be an active
    /// content warning, and the rating and votes must be ones the filters offer. Nothing is written when
    /// validation fails. Leaves subtitles and home country alone.
    /// </summary>
    public async Task<ServiceResult<MyFiltersDto>> SaveFiltersAsync(string sub, SaveFiltersRequest request, CancellationToken ct)
    {
        var wanted = (request.LeaveOut ?? []).Distinct().ToArray();

        var errors = new Dictionary<string, string[]>();
        if (request.MinRating is { } rating && !FilterLimits.MinRatings.Contains(rating))
            errors["minRating"] = [$"Use one of: {string.Join(", ", FilterLimits.MinRatings)}."];
        if (request.MinVotes is { } votes && !FilterLimits.MinVotes.Contains(votes))
            errors["minVotes"] = [$"Use one of: {string.Join(", ", FilterLimits.MinVotes)}."];

        var warnings = await db.ContentWarnings.AsNoTracking()
            .Where(w => w.IsActive && wanted.Contains(w.Slug))
            .Select(w => new { w.Id, w.Slug })
            .ToListAsync(ct);
        var unknown = wanted.Except(warnings.Select(w => w.Slug)).ToArray();
        if (unknown.Length > 0)
            errors["leaveOut"] = [$"Not a content warning: {string.Join(", ", unknown)}."];

        if (errors.Count > 0) return ServiceResult<MyFiltersDto>.Invalid(errors);

        var userId = await GetOrCreateUserIdAsync(sub, ct);
        var ids = warnings.Select(w => w.Id).ToArray();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Lock the person's row so overlapping saves take turns instead of fighting over the same keys.
        await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM account."user" WHERE user_id = {userId} FOR UPDATE""", ct);

        await db.UserDefaultExclusions.Where(e => e.UserId == userId).ExecuteDeleteAsync(ct);
        // Raw insert, so the context never tracks these rows and a later save on the same context can't collide.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO account.user_default_exclusion (user_id, content_warning_id) SELECT {userId}, unnest({ids}::smallint[])""", ct);

        short? minRating = request.MinRating is { } r ? (short)r : null;
        var now = DateTimeOffset.UtcNow;
        await db.Users.Where(u => u.UserId == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.DefaultMinRating, minRating)
                .SetProperty(u => u.DefaultMinVotes, request.MinVotes)
                .SetProperty(u => u.UpdatedAt, now), ct);
        await tx.CommitAsync(ct);

        return ServiceResult<MyFiltersDto>.Ok(await GetFiltersAsync(sub, ct));
    }

    /// <summary>Returns the person's recommendation settings, creating their account record on the first call.</summary>
    public async Task<RecommendationSettingsDto> GetRecommendationSettingsAsync(string sub, CancellationToken ct)
    {
        var userId = await GetOrCreateUserIdAsync(sub, ct);
        return await LoadRecommendationSettingsAsync(userId, ct);
    }

    /// <summary>
    /// Validates, then replaces the four recommendation settings completely. Nothing is written when validation fails.
    /// Leaves home country, services and filters alone.
    /// </summary>
    public async Task<ServiceResult<RecommendationSettingsDto>> SaveRecommendationSettingsAsync(
        string sub, RecommendationSettingsDto request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Subtitles))
        {
            return ServiceResult<RecommendationSettingsDto>.Invalid(new Dictionary<string, string[]>
            {
                ["subtitles"] = [$"Use one of: {string.Join(", ", Enum.GetValues<Subtitles>().Select(s => s.ToDb()))}."],
            });
        }

        var userId = await GetOrCreateUserIdAsync(sub, ct);
        var now = DateTimeOffset.UtcNow;
        await db.Users.Where(u => u.UserId == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.Subtitles, request.Subtitles)
                .SetProperty(u => u.IncludeSeen, request.IncludeSeen)
                .SetProperty(u => u.IncludeWatchlist, request.IncludeWatchlist)
                .SetProperty(u => u.IncludeSurprises, request.IncludeSurprises)
                .SetProperty(u => u.UpdatedAt, now), ct);

        return ServiceResult<RecommendationSettingsDto>.Ok(await LoadRecommendationSettingsAsync(userId, ct));
    }

    /// <summary>
    /// Deletes the person's account and everything that hangs off it (the tables cascade). Their past search runs
    /// stay, no longer linked to them. Does nothing when there is no account, so repeating it is safe.
    /// </summary>
    public async Task DeleteAsync(string sub, CancellationToken ct) =>
        await db.Users.Where(u => u.CognitoSub == sub).ExecuteDeleteAsync(ct);

    private async Task<RecommendationSettingsDto> LoadRecommendationSettingsAsync(int userId, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => new RecommendationSettingsDto(u.Subtitles, u.IncludeSeen, u.IncludeWatchlist, u.IncludeSurprises))
            .SingleAsync(ct);

    /// <summary>Trims and upper-cases a country code. Null when nothing was given.
    private static string? NormalizeCountry(string? code) =>
        string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();

    private Task<bool> CountryExistsAsync(string code, CancellationToken ct) =>
        db.Countries.AsNoTracking().AnyAsync(c => c.Code == code, ct);

    private Task<int> GetOrCreateUserIdAsync(string sub, CancellationToken ct) =>
        UserLookup.GetOrCreateUserIdAsync(db, sub, ct);

    private async Task<AccountDto> LoadAsync(int userId, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => new AccountDto(u.Subtitles, u.HomeCountry, u.PreferencesSavedAt != null))
            .SingleAsync(ct);
}
