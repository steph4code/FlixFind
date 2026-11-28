using FlixFind.Data.Entities;

namespace FlixFind.Import.Matching;

/// <summary>Turns a match into a catalog.title row that satisfies the table's check constraints.</summary>
public static class CatalogRowMapper
{
    public static Title Map(Candidate candidate, MatchResult.Matched match, TimeProvider time)
    {
        if (!TitleTypeRules.All.TryGetValue(candidate.TitleType, out var rule))
            throw new ArgumentException($"Unknown IMDb title type '{candidate.TitleType}'.", nameof(candidate));

        var d = match.Details;
        if (d.OriginCountries.Length == 0)
            throw new ArgumentException("A matched title needs at least one origin country.", nameof(match));

        // TMDB's kind wins. When it differs from IMDb's type (a cross-list match), nothing IMDb says
        // about tv (limited series, counts) carries over to a movie, and a tv row is never "limited".
        var isTv = d.Kind == Kind.Tv;
        var now = time.GetUtcNow();

        return new Title
        {
            Kind = d.Kind,
            TmdbId = d.TmdbId,
            ImdbId = candidate.ImdbId,
            DisplayTitle = NullIfBlank(d.DisplayTitle) ?? candidate.PrimaryTitle,
            OriginalTitle = NullIfBlank(d.OriginalTitle) ?? NullIfBlank(candidate.OriginalTitle) ?? candidate.PrimaryTitle,
            OriginalLanguage = d.OriginalLanguage,
            OriginCountries = d.OriginCountries,
            Overview = NullIfBlank(d.Overview),
            Status = isTv ? MapTvStatus(d.Status) : Title.Statuses.Released,
            IsLimitedSeries = isTv && rule.IsLimited && !match.CrossList,
            ReleaseDate = d.ReleaseDate,
            LastAirDate = isTv ? d.LastAirDate : null,
            RuntimeMinutes = d.RuntimeMinutes ?? candidate.RuntimeMinutes,
            SeasonCount = isTv ? ToShort(d.SeasonCount ?? candidate.SeasonCount) : null,
            EpisodeCount = isTv ? d.EpisodeCount ?? candidate.EpisodeCount : null,
            PosterPath = NullIfBlank(d.PosterPath),
            BackdropPath = NullIfBlank(d.BackdropPath),
            ImdbRating = candidate.ImdbRating,
            ImdbVotes = candidate.ImdbVotes,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>Anything TMDB hasn't ended or canceled counts as ongoing, including statuses we haven't seen.</summary>
    internal static string MapTvStatus(string? tmdbStatus) => tmdbStatus switch
    {
        "Ended" => Title.Statuses.Ended,
        "Canceled" => Title.Statuses.Canceled,
        _ => Title.Statuses.Ongoing,
    };

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;

    private static short? ToShort(int? n) => n is > 0 and <= short.MaxValue ? (short)n : null;
}
