using System.Linq.Expressions;
using FlixFind.Api.Account;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Search;

/// <summary>The person's saved defaults: what a search falls back on when the request and the text say nothing.</summary>
public sealed record ViewerDefaults(
    int UserId, string? HomeCountry, short? MinRating, int? MinVotes, short[] ServiceIds, short[] ExclusionIds,
    Subtitles Subtitles, bool IncludeSeen, bool IncludeWatchlist, bool IncludeSurprises);

/// <summary>Loads what we know about the person running a search: their saved defaults and their taste.</summary>
public sealed class ViewerProfileLoader(FlixFindDbContext db, IOptions<SearchOptions> options)
{
    private sealed record TasteRow(TasteTitle Title, float[] Vector, string[] Countries);

    /// <summary>The person's saved defaults. A person with no account row yet gets one, with no preferences.</summary>
    public async Task<ViewerDefaults> LoadDefaultsAsync(string sub, CancellationToken ct)
    {
        var userId = await UserLookup.GetOrCreateUserIdAsync(db, sub, ct);
        var user = await db.Users.AsNoTracking().Where(u => u.UserId == userId)
            .Select(u => new
            {
                u.UserId, u.HomeCountry, u.DefaultMinRating, u.DefaultMinVotes,
                u.Subtitles, u.IncludeSeen, u.IncludeWatchlist, u.IncludeSurprises,
            })
            .SingleAsync(ct);

        var services = await db.UserServices.AsNoTracking().Where(s => s.UserId == user.UserId)
            .Select(s => s.ServiceId).ToArrayAsync(ct);
        var exclusions = await db.UserDefaultExclusions.AsNoTracking().Where(e => e.UserId == user.UserId)
            .Select(e => e.ContentWarningId).ToArrayAsync(ct);
        return new ViewerDefaults(user.UserId, user.HomeCountry, user.DefaultMinRating, user.DefaultMinVotes, services, exclusions,
            user.Subtitles, user.IncludeSeen, user.IncludeWatchlist, user.IncludeSurprises);
    }

    /// <summary>
    /// The embeddings of the newest titles the person liked, disliked or did not finish, or null when they have liked
    /// nothing yet (taste then has nothing to steer toward). Titles without an embedding are left out.
    /// </summary>
    public async Task<TasteProfile?> LoadTasteAsync(int userId, CancellationToken ct)
    {
        var take = options.Value.MaxTasteTitles;

        // Favorites always count, however many other titles there are; the cap only trims the rest.
        var favorites = await LoadReactionsAsync(userId, r => r.IsFavorite, null, ct);
        var liked = await LoadReactionsAsync(userId, r => r.Rating == Rating.Liked && !r.IsFavorite, take, ct);
        if (favorites.Count + liked.Count == 0) return null;
        var signature = await BuildSignatureAsync(favorites, liked, ct);
        return new TasteProfile(
            [.. Vectors(favorites), .. Vectors(liked)],
            Vectors(await LoadReactionsAsync(userId, r => r.Rating == Rating.Disliked, take, ct)),
            // A rating says more than "did not finish", so only titles with no rating count here.
            Vectors(await LoadReactionsAsync(userId, r => r.DidNotFinish && r.Rating == null, take, ct)),
            Vectors(favorites),
            [.. favorites.Concat(liked).Select(r => r.Title)],
            signature);
    }

    private async Task<List<TasteRow>> LoadReactionsAsync(
        int userId, Expression<Func<UserTitleReaction, bool>> which, int? limit, CancellationToken ct)
    {
        var query = db.UserTitleReactions.AsNoTracking()
            .Where(r => r.UserId == userId)
            .Where(which)
            .Join(db.Titles.Where(t => t.Embedding != null), r => r.TitleId, t => t.TitleId,
                (r, t) => new { r.UpdatedAt, t.TitleId, t.DisplayTitle, t.Embedding, t.OriginCountries })
            .OrderByDescending(x => x.UpdatedAt);
        var rows = await (limit is { } n ? query.Take(n) : query)
            .Select(x => new { x.TitleId, x.DisplayTitle, x.Embedding, x.OriginCountries })
            .ToListAsync(ct);
        return [.. rows.Select(x => new TasteRow(new TasteTitle(x.TitleId, x.DisplayTitle), x.Embedding!.ToFloats(), x.OriginCountries))];
    }

    private static float[][] Vectors(List<TasteRow> rows) => [.. rows.Select(r => r.Vector)];

    /// <summary>What the favorites and liked titles have in common: shared tags and genres, and the favorites' countries.</summary>
    private async Task<TasteSignature> BuildSignatureAsync(List<TasteRow> favorites, List<TasteRow> liked, CancellationToken ct)
    {
        var opts = options.Value;
        var ids = favorites.Concat(liked).Select(r => r.Title.TitleId).ToArray();
        var tags = (await db.TitleTags.AsNoTracking().Where(x => ids.Contains(x.TitleId))
            .Select(x => new { x.TitleId, x.TagId, x.IsCentral }).ToListAsync(ct))
            .ToLookup(x => x.TitleId, x => (x.TagId, x.IsCentral));
        var genres = (await db.TitleGenres.AsNoTracking().Where(x => ids.Contains(x.TitleId))
            .Select(x => new { x.TitleId, x.GenreId, x.IsCentral }).ToListAsync(ct))
            .ToLookup(x => x.TitleId, x => (x.GenreId, x.IsCentral));

        SignatureTitle Of(bool favorite, TasteRow row) =>
            new(favorite, [.. tags[row.Title.TitleId]], [.. genres[row.Title.TitleId]], row.Countries);

        return TasteSignature.Build(
            [.. favorites.Select(r => Of(true, r)), .. liked.Select(r => Of(false, r))],
            opts.MaxSignatureTags, opts.MaxSignatureGenres);
    }
}
