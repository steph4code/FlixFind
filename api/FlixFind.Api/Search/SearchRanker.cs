using System.Linq.Expressions;
using FlixFind.Api.Titles;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;

namespace FlixFind.Api.Search;

/// <summary>What a search is ranked by distance to: the embedded text, the reference titles, or both.</summary>
public sealed record Relevance(HalfVector? Text, IReadOnlyList<HalfVector> References);

/// <summary>
/// Orders the filtered titles and reads one page (plus one row, to know whether another page follows). Relevance is
/// cosine distance (to the text and to the NEAREST reference title) minus the boosts for tags (those the person's own
/// notes named count for more), places, subjects and IMDb rating; without anything to measure distance to it is the tag, place and subject boosts alone, then
/// popularity. When the person has taste, the tags and genres their favorites share and a nudge toward titles from other
/// countries than the favorites' also count, and the best titles by relevance are then re-ranked by it. The other sorts
/// replace all of this.
/// </summary>
public sealed class SearchRanker(FlixFindDbContext db, TasteReranker tasteReranker, IOptions<SearchOptions> options)
{
    public async Task<List<TitleCardRow>> RankAsync(
        IQueryable<Title> titles, SearchIntent intent, Relevance? relevance, TasteProfile? taste, bool surprises, int page, CancellationToken ct)
    {
        var opts = options.Value;
        var parts = new List<Expression<Func<Title, double>>> { Boosts(intent) };

        // What the titles they love have in common, and a nudge toward titles from elsewhere. These sit in the score
        // (not only the taste re-rank) so they also decide which titles reach the pool that taste re-ranks.
        if (taste is { IsActive: true }) parts.AddRange(TasteParts(taste));

        var distance = relevance is null
            ? null
            : RelevanceDistance.Build(relevance.Text, relevance.References, opts.TextWeight, opts.ReferenceWeight);
        if (distance is not null)
        {
            var ratingBoost = opts.RatingBoost;
            parts.Add(distance);
            // Only where distance sets the order: without it, a rating nudge would outrank popularity, the fallback.
            parts.Add(t => -ratingBoost * (double)(t.ImdbRating ?? 0m) / 10.0);
        }

        var ordered = Order(titles.Select(RelevanceDistance.ToScored(RelevanceDistance.Sum(parts))), intent.Sort);
        var stable = ordered.ThenBy(r => r.Title.TitleId);

        if (taste is { IsActive: true } && distance is not null)
            return await tasteReranker.RerankAsync(stable, taste, surprises, page, ct);

        return await stable
            .Skip((page - 1) * opts.PageSize)
            .Take(opts.PageSize + 1)
            .Select(TitleProjections.CardOf<Scored>(r => r.Title))
            .ToListAsync(ct);
    }

    /// <summary>
    /// The boosts for what the text asked for. Central tags count double. Places and subjects count once however many match.
    /// Every title that reaches this has at least one of the asked-for tags (<see cref="SearchFilter"/>), so the tag boost
    /// puts the titles with more of them first.
    /// </summary>
    private Expression<Func<Title, double>> Boosts(SearchIntent intent)
    {
        var opts = options.Value;
        var tagIds = intent.IncludeTagIds.ToArray();
        var places = intent.Places.ToArray();
        var subjects = intent.Subjects.ToArray();
        var noteTagIds = intent.NoteTagIds.ToArray();
        var tagBoost = opts.TagBoost;
        var noteTagBoost = opts.NoteTagBoost;
        var placeBoost = opts.PlaceBoost;
        var subjectBoost = opts.SubjectBoost;

        return t =>
            0.0
            - tagBoost * (double)db.TitleTags.Where(x => x.TitleId == t.TitleId && tagIds.Contains(x.TagId)).Sum(x => x.IsCentral ? 2 : 1)
            - noteTagBoost * (double)db.TitleTags.Where(x => x.TitleId == t.TitleId && noteTagIds.Contains(x.TagId)).Sum(x => x.IsCentral ? 2 : 1)
            - placeBoost * (t.AboutPlaces.Any(p => places.Contains(p)) ? 1.0 : 0.0)
            - subjectBoost * (t.AboutSubjects.Any(s => subjects.Contains(s)) ? 1.0 : 0.0);
    }

    /// <summary>The score parts that come from the person's taste: the tags and genres their favorites share, and a nudge toward other countries.</summary>
    private IEnumerable<Expression<Func<Title, double>>> TasteParts(TasteProfile taste)
    {
        var opts = options.Value;
        var common = taste.CommonGround;
        var commonTags = common.TagIds;
        var commonGenres = common.GenreIds;
        var favoriteCountries = common.FavoriteCountries;

        if (commonTags.Length > 0 && opts.TasteTagWeight > 0)
        {
            // Share of the most a title could match (every tag, all central), so the weight is the most it can move.
            var scale = opts.TasteTagWeight / (2.0 * commonTags.Length);
            yield return t => -scale * (double)db.TitleTags.Where(x => x.TitleId == t.TitleId && commonTags.Contains(x.TagId)).Sum(x => x.IsCentral ? 2 : 1);
        }
        if (commonGenres.Length > 0 && opts.TasteGenreWeight > 0)
        {
            var scale = opts.TasteGenreWeight / (2.0 * commonGenres.Length);
            yield return t => -scale * (double)db.TitleGenres.Where(x => x.TitleId == t.TitleId && commonGenres.Contains(x.GenreId)).Sum(x => x.IsCentral ? 2 : 1);
        }
        if (favoriteCountries.Length > 0 && opts.ForeignBoost > 0)
        {
            var foreign = opts.ForeignBoost;
            yield return t => -foreign * (t.OriginCountries.Any(c => favoriteCountries.Contains(c)) ? 0.0 : 1.0);
        }
    }

    private static IOrderedQueryable<Scored> Order(IQueryable<Scored> ranked, SearchSort? sort) => sort switch
    {
        SearchSort.Rating => ranked.OrderByDescending(r => r.Title.ImdbRating ?? 0).ThenByDescending(r => r.Title.ImdbVotes ?? 0),
        SearchSort.Newest => ranked.OrderByDescending(r => r.Title.ReleaseDate ?? DateOnly.MinValue).ThenByDescending(r => r.Title.ImdbVotes ?? 0),
        SearchSort.Popular => ranked.OrderByDescending(r => r.Title.ImdbVotes ?? 0).ThenByDescending(r => r.Title.ImdbRating ?? 0),
        _ => ranked.OrderBy(r => r.Score).ThenByDescending(r => r.Title.ImdbVotes ?? 0),
    };
}
