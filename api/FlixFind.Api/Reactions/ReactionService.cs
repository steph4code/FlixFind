using FlixFind.Api.Account;
using FlixFind.Api.Common;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Reactions;

/// <summary>
/// What the signed-in person thinks of titles: reading them, setting one and clearing one. Knows nothing about
/// HTTP; endpoints turn its results into responses.
/// </summary>
public sealed class ReactionService(FlixFindDbContext db)
{
    /// <summary>Every reaction the person has saved, newest first. Nothing is written for a person who has none.</summary>
    public async Task<MyReactionsDto> GetAsync(string sub, CancellationToken ct)
    {
        var rows = await db.UserTitleReactions.AsNoTracking()
            .Where(r => db.Users.Any(u => u.UserId == r.UserId && u.CognitoSub == sub))
            .OrderByDescending(r => r.UpdatedAt)
            .ThenBy(r => r.TitleId)
            .Select(r => new ReactionDto(r.TitleId, r.Reaction))
            .ToArrayAsync(ct);
        return new MyReactionsDto(rows);
    }

    /// <summary>
    /// Validates, then sets the person's reaction to a title, replacing any they had. Repeating a save changes nothing.
    /// The title must exist and still be active.
    /// </summary>
    public async Task<ServiceResult<ReactionDto>> SaveAsync(string sub, long titleId, SaveReactionRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (!Enum.IsDefined(request.Reaction))
            errors["reaction"] = [$"Use one of: {string.Join(", ", Enum.GetValues<Reaction>().Select(r => r.ToDb()))}."];
        if (!await db.Titles.AsNoTracking().AnyAsync(t => t.TitleId == titleId && t.IsActive, ct))
            errors["titleId"] = ["No such title."];
        if (errors.Count > 0) return ServiceResult<ReactionDto>.Invalid(errors);

        var userId = await UserLookup.GetOrCreateUserIdAsync(db, sub, ct);

        // One statement, so overlapping saves just take turns and the last one wins.
        var reaction = request.Reaction.ToDb();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO account.user_title_reaction (user_id, title_id, reaction) VALUES ({userId}, {titleId}, {reaction})
            ON CONFLICT (user_id, title_id) DO UPDATE SET reaction = EXCLUDED.reaction, updated_at = now()
            """, ct);

        return ServiceResult<ReactionDto>.Ok(new ReactionDto(titleId, request.Reaction));
    }

    /// <summary>Removes the person's reaction to a title. Does nothing when they had none.</summary>
    public async Task ClearAsync(string sub, long titleId, CancellationToken ct) =>
        await db.UserTitleReactions
            .Where(r => r.TitleId == titleId && db.Users.Any(u => u.UserId == r.UserId && u.CognitoSub == sub))
            .ExecuteDeleteAsync(ct);
}
