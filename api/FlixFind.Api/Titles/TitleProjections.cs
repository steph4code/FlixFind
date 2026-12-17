using FlixFind.Data.Entities;

namespace FlixFind.Api.Titles;

public static class TitleProjections
{
    /// <summary>Selects the summary in the database query, so nothing else about the title is read.</summary>
    public static IQueryable<TitleSummaryDto> SelectSummary(this IQueryable<Title> titles) =>
        titles.Select(t => new TitleSummaryDto(
            t.TitleId, t.Kind, t.DisplayTitle, t.ReleaseDate == null ? null : t.ReleaseDate.Value.Year,
            t.OriginCountries[0], t.PosterPath));
}
