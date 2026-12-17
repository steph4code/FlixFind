namespace FlixFind.Api.Watchlist;

/// <summary>The titles the signed-in person saved to watch later, newest first.</summary>
/// <param name="TitleIds">Empty when they have saved nothing.</param>
public sealed record MyWatchlistDto(long[] TitleIds);

/// <summary>A title on the person's watchlist.</summary>
/// <param name="TitleId">The title's id.</param>
public sealed record WatchlistEntryDto(long TitleId);
