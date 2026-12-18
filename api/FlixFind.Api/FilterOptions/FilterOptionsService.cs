using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.FilterOptions;

/// <summary>
/// The choices on the "Your filters" form. Content warnings are rows in catalog.content_warning, so editors can change them in the
/// database; the thresholds and age bands are product choices kept together here. Knows nothing about HTTP.
/// </summary>
public sealed class FilterOptionsService(FlixFindDbContext db)
{
    public async Task<FilterOptionsDto> GetAsync(CancellationToken ct)
    {
        var warnings = await db.ContentWarnings.AsNoTracking()
            .Where(w => w.IsActive)
            .OrderBy(w => w.SortOrder)
            .ThenBy(w => w.Id)
            .Select(w => new ContentWarningDto(w.Slug, w.Label))
            .ToArrayAsync(ct);

        return new FilterOptionsDto(FilterLimits.AgeBands, FilterLimits.MinRatings, FilterLimits.MinVotes, FilterLimits.MinEpisodes, warnings);
    }
}
