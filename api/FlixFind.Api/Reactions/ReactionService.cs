using FlixFind.Api.Account;
using FlixFind.Api.Common;
using FlixFind.Api.Titles;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Reactions;

/// <summary>
/// What the signed-in person thinks of titles: reading them, setting one and clearing one. Knows nothing about
/// HTTP; endpoints turn its results into responses.
/// </summary>
public sealed class ReactionService(FlixFindDbContext db, IOptions<ReactionOptions> options)
{
    /// <summary>Every reaction the person has saved, newest first. Nothing is written for a person who has none.</summary>
    public async Task<MyReactionsDto> GetAsync(string sub, CancellationToken ct)
    {
        var rows = await db.UserTitleReactions.AsNoTracking()
            .Where(r => db.Users.Any(u => u.UserId == r.UserId && u.CognitoSub == sub))
            .OrderByDescending(r => r.UpdatedAt)
            .ThenBy(r => r.TitleId)
            .Select(r => new ReactionDto(r.TitleId, r.Rating, r.DidNotFinish, r.IsFavorite))
            .ToArrayAsync(ct);
        return new MyReactionsDto(rows);
    }

    /// <summary>The titles the person marked as favorites, newest first.</summary>
    public async Task<TitleSummaryDto[]> GetFavoritesAsync(string sub, CancellationToken ct) =>
        await db.UserTitleReactions.AsNoTracking()
            .Where(r => r.IsFavorite && db.Users.Any(u => u.UserId == r.UserId && u.CognitoSub == sub))
            .OrderByDescending(r => r.UpdatedAt)
            .ThenBy(r => r.TitleId)
            .Join(db.Titles, r => r.TitleId, t => t.TitleId, (r, t) => t)
            .SelectSummary()
            .ToArrayAsync(ct);

    /// <summary>
    /// Validates, then sets the person's reaction to a title, replacing any they had. Repeating a save changes nothing.
    /// The title must exist and still be active, a favorite must be liked, and only a few titles can be favorites.
    /// </summary>
    public async Task<ServiceResult<ReactionDto>> SaveAsync(string sub, long titleId, SaveReactionRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Rating is { } r && !Enum.IsDefined(r))
            errors["rating"] = [$"Use one of: {string.Join(", ", Enum.GetValues<Rating>().Select(v => v.ToDb()))}."];
        else if (request.Rating is null && !request.DidNotFinish)
            errors["rating"] = ["Choose a rating or say you did not finish it. To remove a reaction, clear it."];
        if (request.IsFavorite && request.Rating != Rating.Liked)
            errors["isFavorite"] = ["Only a liked title can be a favorite."];
        if (!await db.Titles.AsNoTracking().AnyAsync(t => t.TitleId == titleId && t.IsActive, ct))
            errors["titleId"] = ["No such title."];
        if (errors.Count > 0) return ServiceResult<ReactionDto>.Invalid(errors);

        var userId = await UserLookup.GetOrCreateUserIdAsync(db, sub, ct);
        var rating = request.Rating?.ToDb();
        var max = options.Value.MaxFavorites;

        // The user row is locked for the length of the transaction, so two saves from one person take turns:
        // the favorite count cannot be passed by two taps at once, and the last save wins.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM account."user" WHERE user_id = {userId} FOR UPDATE""", ct);

        if (request.IsFavorite)
        {
            var others = await db.UserTitleReactions.CountAsync(x => x.UserId == userId && x.IsFavorite && x.TitleId != titleId, ct);
            if (others >= max)
                return ServiceResult<ReactionDto>.Invalid("isFavorite", $"You can pick up to {max} favorites. Remove one first.");
        }

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO account.user_title_reaction (user_id, title_id, rating, did_not_finish, is_favorite)
            VALUES ({userId}, {titleId}, {rating}, {request.DidNotFinish}, {request.IsFavorite})
            ON CONFLICT (user_id, title_id) DO UPDATE
            SET rating = EXCLUDED.rating, did_not_finish = EXCLUDED.did_not_finish,
                is_favorite = EXCLUDED.is_favorite, updated_at = now()
            """, ct);
        await tx.CommitAsync(ct);

        return ServiceResult<ReactionDto>.Ok(new ReactionDto(titleId, request.Rating, request.DidNotFinish, request.IsFavorite));
    }

    /// <summary>Removes the person's reaction to a title. Does nothing when they had none.</summary>
    public async Task ClearAsync(string sub, long titleId, CancellationToken ct) =>
        await db.UserTitleReactions
            .Where(r => r.TitleId == titleId && db.Users.Any(u => u.UserId == r.UserId && u.CognitoSub == sub))
            .ExecuteDeleteAsync(ct);
}
