using FlixFind.Api.Account;
using FlixFind.Api.Common;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Watchlist;

/// <summary>
/// The titles a signed-in person saved to watch later: reading them, adding one and removing one. Knows nothing about
/// HTTP; endpoints turn its results into responses.
/// </summary>
public sealed class WatchlistService(FlixFindDbContext db)
{
    /// <summary>Every saved title id, newest first. Nothing is written for a person who has none.</summary>
    public async Task<MyWatchlistDto> GetAsync(string sub, CancellationToken ct)
    {
        var ids = await db.WatchlistItems.AsNoTracking()
            .Where(w => db.Users.Any(u => u.UserId == w.UserId && u.CognitoSub == sub))
            .OrderByDescending(w => w.AddedAt)
            .ThenBy(w => w.TitleId)
            .Select(w => w.TitleId)
            .ToArrayAsync(ct);
        return new MyWatchlistDto(ids);
    }

    /// <summary>
    /// Saves a title for the person. Repeating it changes nothing, and keeps the date it was first saved.
    /// The title must exist and still be active.
    /// </summary>
    public async Task<ServiceResult<WatchlistEntryDto>> AddAsync(string sub, long titleId, CancellationToken ct)
    {
        if (!await db.Titles.AsNoTracking().AnyAsync(t => t.TitleId == titleId && t.IsActive, ct))
            return ServiceResult<WatchlistEntryDto>.Invalid("titleId", "No such title.");

        var userId = await UserLookup.GetOrCreateUserIdAsync(db, sub, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO account.watchlist_item (user_id, title_id) VALUES ({userId}, {titleId})
            ON CONFLICT (user_id, title_id) DO NOTHING
            """, ct);
        return ServiceResult<WatchlistEntryDto>.Ok(new WatchlistEntryDto(titleId));
    }

    /// <summary>Takes a title off the person's watchlist. Does nothing when it was not there.</summary>
    public async Task RemoveAsync(string sub, long titleId, CancellationToken ct) =>
        await db.WatchlistItems
            .Where(w => w.TitleId == titleId && db.Users.Any(u => u.UserId == w.UserId && u.CognitoSub == sub))
            .ExecuteDeleteAsync(ct);
}
