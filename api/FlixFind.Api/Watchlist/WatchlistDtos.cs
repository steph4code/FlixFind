using FlixFind.Api.Titles;
using FlixFind.Data.Entities;

namespace FlixFind.Api.Watchlist;

/// <summary>The titles the signed-in person saved to watch later, newest first.</summary>
/// <param name="TitleIds">Empty when they have saved nothing.</param>
public sealed record MyWatchlistDto(long[] TitleIds);

/// <summary>A title on the person's watchlist.</summary>
/// <param name="TitleId">The title's id.</param>
public sealed record WatchlistEntryDto(long TitleId);

/// <summary>What the person can say about a save.</summary>
/// <param name="Source">
/// Where the save came from, as a short code the client translates: <c>liked:&lt;titleId&gt;</c>, <c>mood:&lt;slug&gt;</c>,
/// <c>country:&lt;code&gt;</c> or <c>picks</c>. At most 100 characters. Leave it out when unknown.
/// </param>
public sealed record AddToWatchlistRequest(string? Source);

/// <summary>A saved title, ready to show as a card.</summary>
/// <param name="Year">Release year, or null when unknown.</param>
/// <param name="Tagline">A short hook of under 15 words, or null when the title has none yet.</param>
/// <param name="OriginCountry">ISO 3166-1 alpha-2 code of the main country it comes from.</param>
/// <param name="ServiceSlugs">Slugs of the streaming services that carry it in the person's home country. Empty when they have no home country.</param>
/// <param name="AddedAt">When they saved it.</param>
/// <param name="Source">Where the save came from, or null when unknown.</param>
public sealed record WatchlistTitleDto(
    long TitleId,
    Kind Kind,
    string Title,
    int? Year,
    string? PosterPath,
    decimal? ImdbRating,
    int? ImdbVotes,
    string? Overview,
    string? Tagline,
    string OriginCountry,
    string[] ServiceSlugs,
    DateTimeOffset AddedAt,
    string? Source)
{
    public static WatchlistTitleDto From(TitleCardRow card, string[] serviceSlugs, DateTimeOffset addedAt, string? source) =>
        new(card.TitleId, card.Kind, card.Title, card.Year, card.PosterPath, card.ImdbRating, card.ImdbVotes,
            card.Overview, card.Tagline, card.OriginCountry, serviceSlugs, addedAt, source);
}
