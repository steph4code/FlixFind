using FlixFind.Api.Titles;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Search;

/// <summary>The "why" lines for a page of results, and the liked title each result was nearest to. The call is null when no model call was made.</summary>
public sealed record WhyResult(
    IReadOnlyDictionary<long, string> Whys, IReadOnlyDictionary<long, string> ClosestLiked, WhyCall? Call)
{
    public static readonly WhyResult Empty = new(WhyReply.None, new Dictionary<long, string>(), null);
}

/// <summary>
/// Gathers what the model may use to say why each result fits (the request, what was understood, what the person likes,
/// and each title's description, genres and themes) and asks for one sentence per title. Never fails a search: when the
/// model is down the results simply have no reasons.
/// </summary>
public sealed class WhyService(FlixFindDbContext db, IWhyClient client, IOptions<SearchOptions> options)
{
    /// <summary>Most liked titles named to the model, newest first. More would only pad the prompt.</summary>
    private const int MaxLikedNamed = 15;

    private const int MaxAboutLength = 500;

    public async Task<WhyResult> ExplainAsync(
        string text, SearchIntentDto understood, IReadOnlyList<ReferenceTitleDto> references, TasteProfile? taste,
        IReadOnlyList<TitleCardRow> cards, CancellationToken ct)
    {
        if (cards.Count == 0) return WhyResult.Empty;

        var ids = cards.Select(c => c.TitleId).ToArray();
        var rows = (await db.Titles.AsNoTracking().Where(t => ids.Contains(t.TitleId))
            .Select(t => new { t.TitleId, t.SearchOverview, t.Overview, t.Embedding })
            .ToListAsync(ct)).ToDictionary(t => t.TitleId);
        var genres = await LabelsAsync(
            db.TitleGenres.Where(g => ids.Contains(g.TitleId))
                .Join(db.Genres, g => g.GenreId, x => x.Id, (g, x) => new Labelled(g.TitleId, x.Label, g.IsCentral)), ct);
        var themes = await LabelsAsync(
            db.TitleTags.Where(g => ids.Contains(g.TitleId) && g.IsCentral)
                .Join(db.Tags, g => g.TagId, x => x.TagId, (g, x) => new Labelled(g.TitleId, x.Label, g.IsCentral)), ct);

        // The tags and genres this title has that the titles they love have in common.
        var common = taste?.CommonGround ?? TasteSignature.Empty;
        var commonTags = common.TagIds;
        var commonGenres = common.GenreIds;
        var shared = new Dictionary<long, string[]>();
        if (commonTags.Length + commonGenres.Length > 0)
        {
            var sharedTags = await LabelsAsync(
                db.TitleTags.Where(g => ids.Contains(g.TitleId) && commonTags.Contains(g.TagId))
                    .Join(db.Tags, g => g.TagId, x => x.TagId, (g, x) => new Labelled(g.TitleId, x.Label, g.IsCentral)), ct);
            var sharedGenres = await LabelsAsync(
                db.TitleGenres.Where(g => ids.Contains(g.TitleId) && commonGenres.Contains(g.GenreId))
                    .Join(db.Genres, g => g.GenreId, x => x.Id, (g, x) => new Labelled(g.TitleId, x.Label, g.IsCentral)), ct);
            foreach (var id in ids)
                shared[id] = [.. sharedGenres.GetValueOrDefault(id, []).Concat(sharedTags.GetValueOrDefault(id, [])).Distinct()];
        }

        var closest = new Dictionary<long, string>();
        var active = taste is { IsActive: true } && taste.NamedLiked.Count == taste.Liked.Count;
        var titles = new List<WhyTitle>();
        foreach (var card in cards)
        {
            var row = rows.GetValueOrDefault(card.TitleId);
            string? closestLiked = null;
            if (active && row?.Embedding is { } embedding)
            {
                var vector = SearchService.ToFloats(embedding);
                var best = -1;
                var bestSimilarity = double.NegativeInfinity;
                for (var i = 0; i < taste!.Liked.Count; i++)
                {
                    var similarity = TasteScorer.Cosine(vector, taste.Liked[i]);
                    if (similarity > bestSimilarity) (best, bestSimilarity) = (i, similarity);
                }
                if (best >= 0)
                {
                    closestLiked = taste.NamedLiked[best].Title;
                    closest[card.TitleId] = closestLiked;
                }
            }

            titles.Add(new WhyTitle(
                card.TitleId, card.Title, card.Year, card.Kind.ToString().ToLowerInvariant(),
                Truncate(row?.SearchOverview ?? row?.Overview),
                genres.GetValueOrDefault(card.TitleId, []), themes.GetValueOrDefault(card.TitleId, []), closestLiked,
                shared.GetValueOrDefault(card.TitleId)));
        }

        var input = new WhyInput(
            text,
            Understood(understood),
            [.. references.Select(r => r.Title)],
            [.. (taste?.NamedLiked ?? []).Take(MaxLikedNamed).Select(t => t.Title)],
            titles);

        // Batches run at the same time: the wait is the slowest batch, not the sum.
        var replies = await Task.WhenAll(titles.Chunk(options.Value.WhyBatchSize)
            .Select(batch => client.ExplainAsync(input with { Titles = batch }, ct)));
        var whys = replies.SelectMany(r => r.Whys).ToDictionary(p => p.Key, p => p.Value);
        return new WhyResult(whys, closest, WhyCall.Combine([.. replies.Select(r => r.Call)]));
    }

    /// <summary>The parts of the intent worth telling the model, by name. Empty ones are left out.</summary>
    public static Dictionary<string, string[]> Understood(SearchIntentDto intent)
    {
        var all = new Dictionary<string, string[]>
        {
            ["kind"] = intent.Kind is { } kind ? [kind.ToString().ToLowerInvariant()] : [],
            ["genres"] = intent.IncludeGenres,
            ["tags"] = intent.IncludeTags,
            ["places"] = intent.Places,
            ["subjects"] = intent.Subjects,
            ["origin_countries"] = intent.OriginCountries,
            ["origin_regions"] = intent.OriginRegions,
            ["formats"] = intent.Formats,
            ["audiences"] = intent.Audiences,
            ["endings"] = intent.Endings,
            ["time_periods"] = intent.TimePeriods,
            ["search_text"] = string.IsNullOrWhiteSpace(intent.SearchText) ? [] : [intent.SearchText],
        };
        return all.Where(p => p.Value.Length > 0).ToDictionary(p => p.Key, p => p.Value);
    }

    private sealed record Labelled(long TitleId, string Label, bool IsCentral);

    /// <summary>Labels by title, central ones first.</summary>
    private static async Task<Dictionary<long, string[]>> LabelsAsync(IQueryable<Labelled> query, CancellationToken ct) =>
        (await query.ToListAsync(ct)).GroupBy(l => l.TitleId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(l => l.IsCentral).ThenBy(l => l.Label).Select(l => l.Label).ToArray());

    private static string? Truncate(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Length <= MaxAboutLength ? text : text[..MaxAboutLength].TrimEnd() + "…";
}
