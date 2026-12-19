using System.Text.Json;
using FlixFind.Data.Entities;
using FlixFind.Import.Matching;

namespace FlixFind.Import.Tmdb;

/// <summary>Finds a candidate on TMDB by IMDb id, then loads its details.</summary>
public sealed class TmdbFindMatcher(TmdbClient client, ILogger<TmdbFindMatcher> logger) : ITitleMatcher
{
    public async Task<MatchResult> MatchAsync(Candidate candidate, CancellationToken ct)
    {
        if (!TitleTypeRules.All.TryGetValue(candidate.TitleType, out var rule))
            throw new ArgumentException($"Unknown IMDb title type '{candidate.TitleType}'.", nameof(candidate));

        try
        {
            var find = await client.FindByImdbIdAsync(candidate.ImdbId, ct);
            var movies = find?.MovieResults ?? [];
            var shows = find?.TvResults ?? [];

            var kind = rule.Kind;
            var hits = kind == Kind.Movie ? movies : shows;
            var crossList = false;
            if (hits.Count == 0)
            {
                // IMDb and TMDB sometimes disagree on movie vs tv: try the other list.
                kind = kind == Kind.Movie ? Kind.Tv : Kind.Movie;
                hits = kind == Kind.Movie ? movies : shows;
                crossList = true;
            }

            if (hits.Count == 0)
                return new MatchResult.NotFound("TMDB has no movie or tv entry for this IMDb id.");

            if (hits.Count > 1)
                logger.LogWarning("TMDB returned {Count} {Kind} results for {ImdbId}; using the first.", hits.Count, kind, candidate.ImdbId);

            var (details, reason) = kind == Kind.Movie
                ? await LoadMovieAsync(hits[0].Id, ct)
                : await LoadTvAsync(hits[0].Id, ct);

            return details is null
                ? new MatchResult.NotFound(reason!)
                : new MatchResult.Matched(details, crossList);
        }
        catch (HttpRequestException ex)
        {
            return new MatchResult.Failed(ex.Message);
        }
        catch (JsonException ex)
        {
            return new MatchResult.Failed($"TMDB sent JSON we couldn't read: {ex.Message}");
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            // The HttpClient timed out; this isn't the user cancelling.
            return new MatchResult.Failed($"TMDB request timed out: {ex.Message}");
        }
    }

    private async Task<(TitleDetails? Details, string? Reason)> LoadMovieAsync(int tmdbId, CancellationToken ct)
    {
        var m = await client.GetMovieAsync(tmdbId, ct);
        if (m is null) return (null, $"TMDB movie {tmdbId} no longer exists.");
        if (m.Status != "Released") return (null, $"TMDB movie {tmdbId} is not released yet (status: {m.Status ?? "unknown"}).");

        // Use origin_country; fall back to production_countries when TMDB leaves it empty.
        var countries = NonBlank(m.OriginCountry);
        if (countries.Length == 0)
            countries = NonBlank(m.ProductionCountries?.Select(c => c.Code).ToArray());

        return Validate(new TitleDetails
        {
            Kind = Kind.Movie,
            TmdbId = m.Id,
            DisplayTitle = m.Title,
            OriginalTitle = m.OriginalTitle,
            OriginalLanguage = m.OriginalLanguage ?? "",
            Overview = m.Overview,
            PosterPath = m.PosterPath,
            BackdropPath = m.BackdropPath,
            ReleaseDate = m.ReleaseDate,
            Status = m.Status,
            OriginCountries = countries,
            RuntimeMinutes = m.Runtime is > 0 ? m.Runtime : null,
            AgeRatings = MovieRatings(m),
            Enrichment = TmdbEnrichmentMapper.Map(m.Credits, null, m.WatchProviders),
        });
    }

    private async Task<(TitleDetails? Details, string? Reason)> LoadTvAsync(int tmdbId, CancellationToken ct)
    {
        var t = await client.GetTvAsync(tmdbId, ct);
        if (t is null) return (null, $"TMDB tv show {tmdbId} no longer exists.");

        return Validate(new TitleDetails
        {
            Kind = Kind.Tv,
            TmdbId = t.Id,
            DisplayTitle = t.Name,
            OriginalTitle = t.OriginalName,
            OriginalLanguage = t.OriginalLanguage ?? "",
            Overview = t.Overview,
            PosterPath = t.PosterPath,
            BackdropPath = t.BackdropPath,
            ReleaseDate = t.FirstAirDate,
            LastAirDate = t.LastAirDate,
            Status = t.Status,
            OriginCountries = NonBlank(t.OriginCountry),
            SeasonCount = t.NumberOfSeasons,
            EpisodeCount = t.NumberOfEpisodes,
            AgeRatings = AgeRatingRules.Clean(
                (t.ContentRatings?.Results ?? []).Select(r => new AgeRatingKey(r.Code ?? "", r.Rating ?? ""))),
            Enrichment = TmdbEnrichmentMapper.Map(t.Credits, t.CreatedBy, t.WatchProviders),
        });
    }

    /// <summary>Release types in the order we trust them: theatrical first, then the ways people watch at home.</summary>
    private static readonly int[] ReleaseTypeOrder = [3, 2, 4, 5, 6, 1];

    /// <summary>One rating per country: the first non-blank certification, taking release types in <see cref="ReleaseTypeOrder"/>.</summary>
    private static IReadOnlyList<AgeRatingKey> MovieRatings(TmdbMovie m) =>
        AgeRatingRules.Clean((m.ReleaseDates?.Results ?? []).Select(country => new AgeRatingKey(
            country.Code ?? "",
            (country.ReleaseDates ?? [])
                .Where(r => !string.IsNullOrWhiteSpace(r.Certification))
                .OrderBy(r => Array.IndexOf(ReleaseTypeOrder, r.Type ?? 0) is var i and >= 0 ? i : int.MaxValue)
                .Select(r => r.Certification!)
                .FirstOrDefault() ?? "")));

    private static (TitleDetails?, string?) Validate(TitleDetails d)
    {
        if (d.OriginCountries.Length == 0)
            return (null, $"TMDB lists no origin country for {d.Kind} {d.TmdbId}.");
        if (string.IsNullOrWhiteSpace(d.OriginalLanguage))
            return (null, $"TMDB lists no original language for {d.Kind} {d.TmdbId}.");
        return (d, null);
    }

    private static string[] NonBlank(string?[]? values) =>
        values?.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!).ToArray() ?? [];
}
