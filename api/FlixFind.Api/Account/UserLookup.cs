using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Account;

/// <summary>Finding a signed-in person's row from their Cognito sub. Shared by the services that save things for them.</summary>
public static class UserLookup
{
    /// <summary>
    /// Returns the user id for a Cognito sub, creating the row on the first visit only, so reads of an
    /// existing account write nothing. Safe under concurrency: the unique index on cognito_sub decides,
    /// and the loser of a race just reads the winner's row.
    /// </summary>
    public static async Task<int> GetOrCreateUserIdAsync(FlixFindDbContext db, string sub, CancellationToken ct)
    {
        var existing = await FindUserIdAsync(db, sub, ct);
        if (existing is { } id) return id;

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO account."user" (cognito_sub) VALUES ({sub}) ON CONFLICT (cognito_sub) DO NOTHING""", ct);
        return await FindUserIdAsync(db, sub, ct) ?? throw new InvalidOperationException("The account row could not be created.");
    }

    private static async Task<int?> FindUserIdAsync(FlixFindDbContext db, string sub, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => u.CognitoSub == sub)
            .Select(u => (int?)u.UserId)
            .SingleOrDefaultAsync(ct);
}
