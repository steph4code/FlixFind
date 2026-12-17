using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.FilterOptions;

/// <summary>
/// The choices on the "Your filters" form. Content warnings are rows in catalog.content_warning, so editors can change them in the
/// database; the thresholds and age bands are product choices kept together here. Knows nothing about HTTP.
/// </summary>
public sealed class FilterOptionsService(FlixFindDbContext db)
{
    // The bands are the same everywhere. Each country's ratings map to a minimum age in catalog.age_rating,
    // and title_age_rating links titles to those ratings, so a search can match a band against a viewer's country.
    private static readonly AgeBandDto[] AgeBands =
    [
        new("under-7", 0, 6),
        new("7-9", 7, 9),
        new("10-12", 10, 12),
        new("13-15", 13, 15),
        new("16-plus", 16, null),
    ];

    public async Task<FilterOptionsDto> GetAsync(CancellationToken ct)
    {
        var warnings = await db.ContentWarnings.AsNoTracking()
            .Where(w => w.IsActive)
            .OrderBy(w => w.SortOrder)
            .ThenBy(w => w.Id)
            .Select(w => new ContentWarningDto(w.Slug, w.Label))
            .ToArrayAsync(ct);

        return new FilterOptionsDto(AgeBands, FilterLimits.MinRatings, FilterLimits.MinVotes, FilterLimits.MinEpisodes, warnings);
    }
}
