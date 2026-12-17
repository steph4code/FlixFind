using FlixFind.Api.Account;
using FlixFind.Api.Common;
using FlixFind.Api.Titles;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Watchlist;

/// <summary>
/// The titles a signed-in person saved to watch later: reading them, adding one and removing one. Removing keeps the
/// row (marked deleted) so saving the title again brings it back. Knows nothing about HTTP; endpoints turn its results
/// into responses.
/// </summary>
public sealed class WatchlistService(FlixFindDbContext db)
{
    /// <summary>The longest <c>source</c> a save can carry; matches the column.</summary>
    public const int MaxSourceLength = 100;

    /// <summary>Every saved title id, newest first. Nothing is written for a person who has none.</summary>
    public async Task<MyWatchlistDto> GetAsync(string sub, CancellationToken ct)
    {
        var ids = await db.WatchlistItems.AsNoTracking()
            .Where(w => !w.IsDeleted && db.Users.Any(u => u.UserId == w.UserId && u.CognitoSub == sub))
            .OrderByDescending(w => w.AddedAt)
            .ThenBy(w => w.TitleId)
            .Select(w => w.TitleId)
            .ToArrayAsync(ct);
        return new MyWatchlistDto(ids);
    }

    /// <summary>
    /// Every saved title as a card, newest first. Active titles only. The streaming services are those in the person's
    /// home country; without one, each card has none.
    /// </summary>
    public async Task<WatchlistTitleDto[]> GetTitlesAsync(string sub, CancellationToken ct)
    {
        var saved = await db.WatchlistItems.AsNoTracking()
            .Where(w => !w.IsDeleted && db.Users.Any(u => u.UserId == w.UserId && u.CognitoSub == sub))
            .Where(w => db.Titles.Any(t => t.TitleId == w.TitleId && t.IsActive))
            .OrderByDescending(w => w.AddedAt)
            .ThenBy(w => w.TitleId)
            .Select(w => new { w.TitleId, w.AddedAt, w.Source })
            .ToArrayAsync(ct);
        if (saved.Length == 0) return [];

        var ids = saved.Select(w => w.TitleId).ToArray();
        var cards = (await db.Titles.AsNoTracking().Where(t => ids.Contains(t.TitleId)).SelectCard().ToListAsync(ct))
            .ToDictionary(c => c.TitleId);

        var country = await db.Users.AsNoTracking().Where(u => u.CognitoSub == sub).Select(u => u.HomeCountry).FirstOrDefaultAsync(ct);
        var slugs = country is null ? [] : await db.LoadServiceSlugsAsync(ids, country, ct);

        return [.. saved.Select(w => WatchlistTitleDto.From(cards[w.TitleId], slugs.GetValueOrDefault(w.TitleId, []), w.AddedAt, w.Source))];
    }

    /// <summary>
    /// Saves a title for the person. Repeating it changes nothing, and keeps the date it was first saved. Saving a
    /// title they had removed brings it back, as new. The title must exist and still be active.
    /// </summary>
    public async Task<ServiceResult<WatchlistEntryDto>> AddAsync(string sub, long titleId, string? source, CancellationToken ct)
    {
        source = string.IsNullOrWhiteSpace(source) ? null : source.Trim();
        if (source is { Length: > MaxSourceLength })
            return ServiceResult<WatchlistEntryDto>.Invalid("source", $"Use at most {MaxSourceLength} characters.");

        if (!await db.Titles.AsNoTracking().AnyAsync(t => t.TitleId == titleId && t.IsActive, ct))
            return ServiceResult<WatchlistEntryDto>.Invalid("titleId", "No such title.");

        var userId = await UserLookup.GetOrCreateUserIdAsync(db, sub, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO account.watchlist_item (user_id, title_id, source) VALUES ({userId}, {titleId}, {source})
            ON CONFLICT (user_id, title_id) DO UPDATE
                SET is_deleted = false, deleted_at = NULL, added_at = now(), source = EXCLUDED.source
                WHERE watchlist_item.is_deleted
            """, ct);
        return ServiceResult<WatchlistEntryDto>.Ok(new WatchlistEntryDto(titleId));
    }

    /// <summary>Takes a title off the person's watchlist. Does nothing when it was not there, or already removed.</summary>
    public async Task RemoveAsync(string sub, long titleId, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        await db.WatchlistItems
            .Where(w => w.TitleId == titleId && !w.IsDeleted && db.Users.Any(u => u.UserId == w.UserId && u.CognitoSub == sub))
            .ExecuteUpdateAsync(s => s
                .SetProperty(w => w.IsDeleted, true)
                .SetProperty(w => w.DeletedAt, now), ct);
    }
}
