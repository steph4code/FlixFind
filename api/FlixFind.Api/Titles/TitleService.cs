using FlixFind.Api.Common;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Titles;

/// <summary>Finding titles by name, and choosing the well-known ones to offer for rating. Knows nothing about HTTP.</summary>
public sealed class TitleService(FlixFindDbContext db, IMemoryCache cache, IOptions<TitleOptions> options)
{
    private const int MinLookupLength = 2;
    private const string SuggestionsCacheKey = "titles:taste-suggestions";

    /// <summary>
    /// Active titles whose English or original name contains the text, names that start with it first, then the most
    /// voted. Uses the trigram indexes on the lower-cased names.
    /// </summary>
    public async Task<ServiceResult<TitleSummaryDto[]>> LookupAsync(string? text, int? limit, CancellationToken ct)
    {
        var term = (text ?? "").Trim().ToLowerInvariant();
        if (term.Length < MinLookupLength)
            return ServiceResult<TitleSummaryDto[]>.Invalid("q", $"Type at least {MinLookupLength} characters.");

        var take = Math.Clamp(limit ?? 5, 1, options.Value.MaxLookupResults);
        var rows = await db.Titles.AsNoTracking()
            .Where(t => t.IsActive && (t.DisplayTitle.ToLower().Contains(term) || t.OriginalTitle.ToLower().Contains(term)))
            .OrderByDescending(t => t.DisplayTitle.ToLower().StartsWith(term) || t.OriginalTitle.ToLower().StartsWith(term))
            .ThenByDescending(t => t.ImdbVotes ?? 0)
            .ThenBy(t => t.TitleId)
            .Take(take)
            .SelectSummary()
            .ToArrayAsync(ct);
        return ServiceResult<TitleSummaryDto[]>.Ok(rows);
    }

    /// <summary>
    /// Well-known titles to rate: the most voted ones with a poster, taking one from each country in turn (the country
    /// with the most-voted title first) so the set is international. The same set for everyone until the cache expires.
    /// </summary>
    public async Task<TitleSummaryDto[]> GetTasteSuggestionsAsync(CancellationToken ct)
    {
        if (cache.TryGetValue(SuggestionsCacheKey, out TitleSummaryDto[]? cached) && cached is not null) return cached;

        var opts = options.Value;
        var pool = await db.Titles.AsNoTracking()
            .Where(t => t.IsActive && t.PosterPath != null)
            .OrderByDescending(t => t.ImdbVotes ?? 0)
            .ThenBy(t => t.TitleId)
            .Take(opts.SuggestionPoolSize)
            .SelectSummary()
            .ToListAsync(ct);

        var picked = RoundRobinByCountry(pool, opts.SuggestionCount);
        cache.Set(SuggestionsCacheKey, picked, TimeSpan.FromMinutes(opts.SuggestionCacheMinutes));
        return picked;
    }

    /// <summary>Takes the first (most voted) title of each country in the order the countries first appear, then the second of each, and so on.</summary>
    public static TitleSummaryDto[] RoundRobinByCountry(IReadOnlyList<TitleSummaryDto> mostVotedFirst, int count)
    {
        var queues = mostVotedFirst
            .GroupBy(t => t.OriginCountry)
            .Select(g => new Queue<TitleSummaryDto>(g))
            .ToList();

        var picked = new List<TitleSummaryDto>(count);
        while (picked.Count < count && queues.Count > 0)
        {
            foreach (var queue in queues.ToList())
            {
                if (picked.Count == count) break;
                picked.Add(queue.Dequeue());
                if (queue.Count == 0) queues.Remove(queue);
            }
        }
        return [.. picked];
    }
}
