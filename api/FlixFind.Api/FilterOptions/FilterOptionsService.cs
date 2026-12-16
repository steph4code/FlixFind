using FlixFind.Api.Tags;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.FilterOptions;

/// <summary>
/// The choices on the "Your filters" form. Content warnings are tags, so editors can change them in the
/// database; the thresholds and age bands are product choices kept together here. Knows nothing about HTTP.
/// </summary>
public sealed class FilterOptionsService(FlixFindDbContext db)
{
    // Age bands are not per country yet: that needs certification data we don't store.
    private static readonly AgeBandDto[] AgeBands =
    [
        new("under-7", 0, 6),
        new("7-9", 7, 9),
        new("10-12", 10, 12),
        new("13-15", 13, 15),
        new("16-plus", 16, null),
    ];

    private static readonly int[] MinRatings = [6, 7, 8];
    private static readonly int[] MinVotes = [1_000, 10_000, 100_000];
    private static readonly int[] MinEpisodes = [6, 10, 20];

    public async Task<FilterOptionsDto> GetAsync(CancellationToken ct)
    {
        var warnings = await db.Tags.AsNoTracking()
            .Where(t => t.IsActive && t.TagType == TagType.ContentWarning)
            .OrderBy(t => t.SortOrder)
            .ThenBy(t => t.TagId)
            .Select(t => new TagDto(t.Slug, t.TagType, t.Label))
            .ToArrayAsync(ct);

        return new FilterOptionsDto(AgeBands, MinRatings, MinVotes, MinEpisodes, warnings);
    }
}
