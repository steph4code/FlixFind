using FlixFind.Data.Entities;
using FlixFind.Import.Matching;
using Microsoft.Extensions.Time.Testing;

namespace FlixFind.Import.Tests.Tmdb;

public sealed class CatalogRowMapperTests
{
    private static readonly FakeTimeProvider Time = new(new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero));

    private static TitleDetails Movie(Action<TitleDetailsBuilder>? tweak = null) => Build(Kind.Movie, "Released", tweak);
    private static TitleDetails Tv(string status = "Ended", Action<TitleDetailsBuilder>? tweak = null) => Build(Kind.Tv, status, tweak);

    private static TitleDetails Build(Kind kind, string status, Action<TitleDetailsBuilder>? tweak)
    {
        var b = new TitleDetailsBuilder { Kind = kind, Status = status };
        tweak?.Invoke(b);
        return b.ToDetails();
    }

    private static Title Map(string type, TitleDetails details, bool crossList = false, Candidate? candidate = null)
    {
        var title = CatalogRowMapper.Map(candidate ?? Samples.Candidate(type: type), new MatchResult.Matched(details, crossList), Time);
        AssertSatisfiesConstraints(title);
        return title;
    }

    /// <summary>The same rules as the check constraints on catalog.title.</summary>
    private static void AssertSatisfiesConstraints(Title t)
    {
        Assert.True(t.OriginCountries.Length >= 1, "ck_origin");
        Assert.True(
            (t.Kind == Kind.Movie && t.Status == "released")
            || (t.Kind == Kind.Tv && t.Status is "ongoing" or "ended" or "canceled"), "ck_status_by_kind");
        Assert.True(
            t.Kind == Kind.Tv || (!t.IsLimitedSeries && t.SeasonCount is null && t.EpisodeCount is null), "ck_tv_cols");
    }

    [Theory]
    [InlineData("movie")]
    [InlineData("tvMovie")]
    public void Movie_types_become_released_movies_without_tv_columns(string type)
    {
        var t = Map(type, Movie());

        Assert.Equal(Kind.Movie, t.Kind);
        Assert.Equal("released", t.Status);
        Assert.False(t.IsLimitedSeries);
        Assert.Null(t.SeasonCount);
        Assert.Null(t.EpisodeCount);
        Assert.Null(t.LastAirDate);
    }

    [Fact]
    public void Tv_series_gets_tmdb_counts_and_is_not_limited()
    {
        var t = Map("tvSeries", Tv(tweak: b => { b.SeasonCount = 5; b.EpisodeCount = 42; }));

        Assert.Equal(Kind.Tv, t.Kind);
        Assert.False(t.IsLimitedSeries);
        Assert.Equal((short)5, t.SeasonCount);
        Assert.Equal(42, t.EpisodeCount);
    }

    [Fact]
    public void Mini_series_is_a_limited_series()
    {
        Assert.True(Map("tvMiniSeries", Tv()).IsLimitedSeries);
    }

    [Fact]
    public void Tv_counts_fall_back_to_imdb_when_tmdb_has_none()
    {
        var t = Map("tvSeries", Tv(tweak: b => { b.SeasonCount = null; b.EpisodeCount = null; }));

        Assert.Equal((short)3, t.SeasonCount);
        Assert.Equal(30, t.EpisodeCount);
    }

    [Theory]
    [InlineData("Returning Series", "ongoing")]
    [InlineData("In Production", "ongoing")]
    [InlineData("Planned", "ongoing")]
    [InlineData("Ended", "ended")]
    [InlineData("Canceled", "canceled")]
    public void Tv_status_is_mapped(string tmdb, string expected)
    {
        Assert.Equal(expected, Map("tvSeries", Tv(tmdb)).Status);
    }

    [Fact]
    public void Missing_titles_fall_back_to_imdb()
    {
        var t = Map("movie", Movie(b => { b.DisplayTitle = ""; b.OriginalTitle = null; }));

        Assert.Equal("Primary title", t.DisplayTitle);
        Assert.Equal("Original title", t.OriginalTitle);
    }

    [Fact]
    public void Original_title_falls_back_to_the_primary_title_when_imdb_has_none()
    {
        var candidate = Samples.Candidate(type: "movie") with { OriginalTitle = null };

        var t = Map("movie", Movie(b => b.OriginalTitle = " "), candidate: candidate);

        Assert.Equal("Primary title", t.OriginalTitle);
    }

    [Fact]
    public void Empty_overview_and_dates_become_null()
    {
        var t = Map("tvSeries", Tv(tweak: b => { b.Overview = ""; b.ReleaseDate = null; b.LastAirDate = null; b.PosterPath = ""; }));

        Assert.Null(t.Overview);
        Assert.Null(t.ReleaseDate);
        Assert.Null(t.LastAirDate);
        Assert.Null(t.PosterPath);
    }

    [Fact]
    public void Movie_found_as_tv_is_a_tv_row_that_is_never_limited()
    {
        var t = Map("movie", Tv(), crossList: true);

        Assert.Equal(Kind.Tv, t.Kind);
        Assert.False(t.IsLimitedSeries);
    }

    [Fact]
    public void Mini_series_found_as_a_movie_is_a_movie_without_tv_columns()
    {
        var t = Map("tvMiniSeries", Movie(), crossList: true);

        Assert.Equal(Kind.Movie, t.Kind);
        Assert.False(t.IsLimitedSeries);
        Assert.Null(t.SeasonCount);
        Assert.Null(t.EpisodeCount);
    }

    [Fact]
    public void Copies_imdb_ratings_runtime_and_stamps_both_times_from_the_clock()
    {
        var t = Map("movie", Movie(b => b.RuntimeMinutes = null));

        Assert.Equal(8.7m, t.ImdbRating);
        Assert.Equal(1000, t.ImdbVotes);
        Assert.Equal(55, t.RuntimeMinutes);
        Assert.Equal(Time.GetUtcNow(), t.CreatedAt);
        Assert.Equal(Time.GetUtcNow(), t.UpdatedAt);
        Assert.True(t.IsActive);
    }

    [Fact]
    public void Unknown_imdb_type_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => Map("videoGame", Movie()));
    }

    [Fact]
    public void Matched_title_without_origin_country_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => Map("movie", Movie(b => b.OriginCountries = [])));
    }

    private sealed class TitleDetailsBuilder
    {
        public Kind Kind { get; set; }
        public string? Status { get; set; }
        public string? DisplayTitle { get; set; } = "Display";
        public string? OriginalTitle { get; set; } = "Original";
        public string? Overview { get; set; } = "Overview";
        public string? PosterPath { get; set; } = "/p.jpg";
        public DateOnly? ReleaseDate { get; set; } = new(2020, 1, 1);
        public DateOnly? LastAirDate { get; set; } = new(2022, 1, 1);
        public string[] OriginCountries { get; set; } = ["US"];
        public int? RuntimeMinutes { get; set; } = 90;
        public int? SeasonCount { get; set; } = 2;
        public int? EpisodeCount { get; set; } = 20;

        public TitleDetails ToDetails() => new()
        {
            Kind = Kind,
            TmdbId = 1,
            DisplayTitle = DisplayTitle,
            OriginalTitle = OriginalTitle,
            OriginalLanguage = "en",
            Overview = Overview,
            PosterPath = PosterPath,
            ReleaseDate = ReleaseDate,
            LastAirDate = LastAirDate,
            Status = Status,
            OriginCountries = OriginCountries,
            RuntimeMinutes = RuntimeMinutes,
            SeasonCount = SeasonCount,
            EpisodeCount = EpisodeCount,
        };
    }
}
