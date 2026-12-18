using FlixFind.Api.Titles;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Search;

/// <summary>
/// Takes the best titles by relevance, moves each by how close it is to the person's taste, and reads one page of
/// the result. Taste is a similarity, so it is scaled and taken off the cosine-distance score like the boosts are.
/// With surprises on, a few well-rated titles from outside their taste are set aside and mixed into page 1 at fixed
/// places; the other pages carry on from the regular order, so a surprise never shows twice.
/// </summary>
public sealed class TasteReranker(FlixFindDbContext db, IOptions<SearchOptions> options)
{
    public async Task<List<TitleCardRow>> RerankAsync(
        IOrderedQueryable<Scored> byRelevance, TasteProfile taste, bool surprises, int page, CancellationToken ct)
    {
        var opts = options.Value;

        var pool = (await byRelevance
            .Take(opts.TastePoolSize)
            .Select(r => new { r.Title.TitleId, r.Score, r.Title.ImdbVotes, r.Title.ImdbRating, r.Title.Embedding })
            .ToListAsync(ct))
            .Select(p => new
            {
                p.TitleId,
                p.ImdbVotes,
                p.ImdbRating,
                Closeness = TasteScorer.Closeness(p.Embedding!.ToFloats(), taste, opts.DislikePenalty, opts.DidNotFinishPenalty, opts.FavoriteBonus),
                p.Score,
            })
            .ToList();

        var surpriseIds = surprises
            ? SurpriseSelector.Pick(pool.Select(p => new SurpriseCandidate(p.TitleId, p.Closeness, p.ImdbRating, p.ImdbVotes)),
                opts.SurpriseCloseness, opts.SurpriseSlots)
            : [];
        var setAside = surpriseIds.ToHashSet();

        var regular = pool
            .Where(p => !setAside.Contains(p.TitleId))
            .OrderBy(p => p.Score - opts.TasteWeight * p.Closeness)
            .ThenByDescending(p => p.ImdbVotes ?? 0)
            .ThenBy(p => p.TitleId)
            .Select(p => p.TitleId);

        // Page 1 has room for the regular titles around the surprises; later pages continue after them.
        var regularOnFirst = opts.PageSize - surpriseIds.Count;
        IReadOnlyList<long> pageIds = page == 1
            ? SurpriseSelector.Merge([.. regular.Take(regularOnFirst + 1)], surpriseIds, opts.SurpriseFirstPosition, opts.SurpriseSpacing)
            : [.. regular.Skip(regularOnFirst + (page - 2) * opts.PageSize).Take(opts.PageSize + 1)];

        // Only the page's cards are read, in the order just worked out.
        var cards = (await db.Titles.AsNoTracking().Where(t => pageIds.Contains(t.TitleId)).SelectCard().ToListAsync(ct))
            .ToDictionary(c => c.TitleId);
        return [.. pageIds.Select(id => cards[id])];
    }
}
