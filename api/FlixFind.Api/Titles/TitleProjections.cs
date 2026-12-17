using System.Linq.Expressions;
using FlixFind.Api.Search;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Titles;

/// <summary>What a title card needs from the database, before the streaming services are added.</summary>
public sealed record TitleCardRow(
    long TitleId,
    Kind Kind,
    string Title,
    int? Year,
    string? PosterPath,
    decimal? ImdbRating,
    int? ImdbVotes,
    string? Overview,
    string? Tagline,
    string OriginCountry)
{
    public TitleCardDto ToDto(string[] serviceSlugs, string? why = null) =>
        new(TitleId, Kind, Title, Year, PosterPath, ImdbRating, ImdbVotes, Overview, Tagline, OriginCountry, serviceSlugs, why);
}

public static class TitleProjections
{
    /// <summary>The fields of a title card, as one expression so every list of cards reads the same columns.</summary>
    public static readonly Expression<Func<Title, TitleCardRow>> Card = t => new TitleCardRow(
        t.TitleId, t.Kind, t.DisplayTitle,
        t.ReleaseDate != null ? t.ReleaseDate.Value.Year : (int?)null,
        t.PosterPath, t.ImdbRating, t.ImdbVotes, t.Overview, t.Tagline, t.OriginCountries[0]);

    /// <summary>Selects the summary in the database query, so nothing else about the title is read.</summary>
    public static IQueryable<TitleSummaryDto> SelectSummary(this IQueryable<Title> titles) =>
        titles.Select(t => new TitleSummaryDto(
            t.TitleId, t.Kind, t.DisplayTitle, t.ReleaseDate == null ? null : t.ReleaseDate.Value.Year,
            t.OriginCountries[0], t.PosterPath));

    /// <summary>Selects the card in the database query, so nothing else about the title is read.</summary>
    public static IQueryable<TitleCardRow> SelectCard(this IQueryable<Title> titles) => titles.Select(Card);

    /// <summary>
    /// A selector from <typeparamref name="TSource"/> to a card, for rows that hold a title (for example a scored title),
    /// built from <see cref="Card"/> so the card's fields are listed once.
    /// </summary>
    public static Expression<Func<TSource, TitleCardRow>> CardOf<TSource>(Expression<Func<TSource, Title>> title)
    {
        var body = new ReplaceParameter(Card.Parameters[0], title.Body).Visit(Card.Body)!;
        return Expression.Lambda<Func<TSource, TitleCardRow>>(body, title.Parameters);
    }

    /// <summary>
    /// The slugs of the streaming services that carry each title in a country, in the order the services are shown.
    /// Titles that no service carries are absent from the result.
    /// </summary>
    public static async Task<Dictionary<long, string[]>> LoadServiceSlugsAsync(
        this FlixFindDbContext db, long[] titleIds, string country, CancellationToken ct)
    {
        if (titleIds.Length == 0) return [];

        var rows = await db.TitleProviders.AsNoTracking()
            .Where(p => titleIds.Contains(p.TitleId) && p.Country == country)
            .Join(db.StreamingServices, p => p.ServiceId, s => s.ServiceId, (p, s) => new { p.TitleId, s.Slug, s.SortOrder, s.ServiceId })
            .ToListAsync(ct);

        return rows.GroupBy(r => r.TitleId).ToDictionary(
            g => g.Key,
            g => g.OrderBy(r => r.SortOrder).ThenBy(r => r.ServiceId).Select(r => r.Slug).Distinct().ToArray());
    }

    private sealed class ReplaceParameter(ParameterExpression from, Expression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }
}
