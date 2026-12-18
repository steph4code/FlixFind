using FlixFind.Api.Titles;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Pairings;

/// <summary>
/// The curated "if you like this, try that" pairs shown to a signed-in person. Knows nothing about HTTP; endpoints
/// turn its results into responses.
/// </summary>
public sealed class PairingService(FlixFindDbContext db)
{
    /// <summary>The most pairs one request returns.</summary>
    public const int MaxPairings = 9;

    /// <summary>
    /// Active pairs whose two titles are both active, in a fixed order. Leaves out a pair when the person has already
    /// reacted to, or saved, the title it suggests. The streaming services are those in the person's home country.
    /// </summary>
    public async Task<PairingDto[]> GetAsync(string sub, CancellationToken ct)
    {
        var rows = await db.CuratedPairings.AsNoTracking()
            .Where(p => p.IsActive)
            .Where(p => db.Titles.Any(t => t.TitleId == p.LikedTitleId && t.IsActive))
            .Where(p => db.Titles.Any(t => t.TitleId == p.RecommendedTitleId && t.IsActive))
            .Where(p => !db.UserTitleReactions.Any(r =>
                r.TitleId == p.RecommendedTitleId && db.Users.Any(u => u.UserId == r.UserId && u.CognitoSub == sub)))
            .Where(p => !db.WatchlistItems.Any(w =>
                w.TitleId == p.RecommendedTitleId && !w.IsDeleted && db.Users.Any(u => u.UserId == w.UserId && u.CognitoSub == sub)))
            .OrderBy(p => p.PairingId)
            .Take(MaxPairings)
            .Select(p => new { p.PairingId, p.Reason, p.LikedTitleId, p.RecommendedTitleId })
            .ToArrayAsync(ct);
        if (rows.Length == 0) return [];

        var likedIds = rows.Select(r => r.LikedTitleId).ToArray();
        var recommendedIds = rows.Select(r => r.RecommendedTitleId).ToArray();
        var liked = (await db.Titles.AsNoTracking().Where(t => likedIds.Contains(t.TitleId)).SelectSummary().ToListAsync(ct))
            .ToDictionary(t => t.TitleId);
        var cards = (await db.Titles.AsNoTracking().Where(t => recommendedIds.Contains(t.TitleId)).SelectCard().ToListAsync(ct))
            .ToDictionary(c => c.TitleId);

        var country = await db.Users.AsNoTracking().Where(u => u.CognitoSub == sub).Select(u => u.HomeCountry).FirstOrDefaultAsync(ct);
        var slugs = country is null ? [] : await db.LoadServiceSlugsAsync(recommendedIds, country, ct);

        return [.. rows.Select(r => new PairingDto(
            r.PairingId, r.Reason, liked[r.LikedTitleId], cards[r.RecommendedTitleId].ToDto(slugs.GetValueOrDefault(r.RecommendedTitleId, []))))];
    }
}
