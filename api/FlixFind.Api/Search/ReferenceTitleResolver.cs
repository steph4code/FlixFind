using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;

namespace FlixFind.Api.Search;

/// <summary>A title a "like X" named, with the embedding it is measured from.</summary>
public sealed record ResolvedReference(long TitleId, string Title, int? Year, HalfVector Embedding);

/// <summary>Finds the title each "like X" in the search text names.</summary>
public sealed class ReferenceTitleResolver(FlixFindDbContext db, IOptions<SearchOptions> options)
{
    /// <summary>
    /// An exact name match first, else a close one (trigram). Prefers the given kind (the request's, else the text's),
    /// then the given year, then the most voted. Titles without an embedding are left out.
    /// </summary>
    public async Task<List<ResolvedReference>> ResolveAsync(Kind? kind, SearchIntent intent, CancellationToken ct)
    {
        var opts = options.Value;
        var found = new List<ResolvedReference>();

        foreach (var reference in intent.ReferenceTitles.Take(opts.MaxReferenceTitles))
        {
            var name = reference.Title.Trim().ToLowerInvariant();
            var year = reference.Year;
            if (name.Length == 0) continue;

            var active = db.Titles.AsNoTracking().Where(t => t.IsActive && t.Embedding != null);

            var exact = active.Where(t => t.DisplayTitle.ToLower() == name || t.OriginalTitle.ToLower() == name);
            var threshold = (float)opts.TrigramThreshold;
            var close = active.Where(t =>
                (EF.Functions.TrigramsAreSimilar(t.DisplayTitle.ToLower(), name) && EF.Functions.TrigramsSimilarity(t.DisplayTitle.ToLower(), name) >= threshold)
                || (EF.Functions.TrigramsAreSimilar(t.OriginalTitle.ToLower(), name) && EF.Functions.TrigramsSimilarity(t.OriginalTitle.ToLower(), name) >= threshold));

            var best = await PickAsync(exact) ?? await PickAsync(close);
            if (best is not null && found.All(f => f.TitleId != best.TitleId)) found.Add(best);

            async Task<ResolvedReference?> PickAsync(IQueryable<Title> candidates)
            {
                var row = await candidates
                    .OrderByDescending(t => kind != null && t.Kind == kind)
                    .ThenByDescending(t => year != null && t.ReleaseDate != null && t.ReleaseDate.Value.Year == year)
                    .ThenByDescending(t => t.ImdbVotes ?? 0)
                    .Select(t => new { t.TitleId, t.DisplayTitle, t.ReleaseDate, t.Embedding })
                    .FirstOrDefaultAsync(ct);
                return row is null
                    ? null
                    : new ResolvedReference(row.TitleId, row.DisplayTitle, row.ReleaseDate?.Year, row.Embedding!);
            }
        }

        return found;
    }
}
