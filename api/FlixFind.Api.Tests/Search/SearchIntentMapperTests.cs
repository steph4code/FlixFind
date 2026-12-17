using System.Text.Json;
using FlixFind.Api.Search;
using FlixFind.Data.Entities;
using Microsoft.Extensions.Logging;

namespace FlixFind.Api.Tests.Search;

public sealed class SearchIntentMapperTests
{
    private static readonly SearchVocabulary Vocab = TestSearchVocabulary.Create();
    private readonly CapturingLogger<SearchIntentMapper> _log = new();

    private SearchIntentMapper NewMapper() => new(_log, new FixedTime(new DateTimeOffset(2026, 12, 17, 0, 0, 0, TimeSpan.Zero)));

    private SearchIntent Map(object? overrides = null, string raw = "raw text") => NewMapper().Map(Json(overrides), Vocab, raw);

    /// <summary>An answer with every property "not mentioned", then the given properties on top.</summary>
    private static string Json(object? overrides)
    {
        var answer = new Dictionary<string, object?>();
        foreach (var field in SearchIntentFields.All)
            answer[field] = field switch
            {
                "kind" or "sort" or "series_finished" => "any",
                "year_min" or "year_max" or "max_runtime_minutes" or "max_seasons" or "min_imdb_rating" => 0,
                "search_text" => "",
                _ => Array.Empty<string>(),
            };

        if (overrides is IDictionary<string, object?> dictionary)
            foreach (var (name, value) in dictionary) answer[name] = value;
        else if (overrides is not null)
            foreach (var p in overrides.GetType().GetProperties()) answer[p.Name] = p.GetValue(overrides);

        return JsonSerializer.Serialize(answer);
    }

    [Fact]
    public void An_empty_answer_maps_to_an_empty_intent()
    {
        var intent = Map();

        Assert.False(intent.IsFallback);
        Assert.Null(intent.Kind);
        Assert.Empty(intent.OriginCountries);
        Assert.Empty(intent.IncludeGenreIds);
        Assert.Null(intent.SearchText);
    }

    [Fact]
    public void Known_values_resolve_to_codes_and_ids()
    {
        var intent = Map(new Dictionary<string, object?>
        {
            ["kind"] = "tv",
            ["origin_countries"] = new[] { "KR" },
            ["origin_regions"] = new[] { "Nordics" },
            ["original_languages"] = new[] { "ko" },
            ["include_genres"] = new[] { "thriller" },
            ["include_tags"] = new[] { "time_travel" },
            ["exclude_content_warnings"] = new[] { "vomit" },
            ["formats"] = new[] { "animation" },
            ["endings"] = new[] { "bittersweet" },
            ["streaming_services"] = new[] { "prime-video" },
            ["people"] = new[] { "Abraham Lincoln" },
            ["sort"] = "newest",
            ["series_finished"] = true,
            ["search_text"] = "  Friends reunite.  ",
        });

        Assert.Equal(Kind.Tv, intent.Kind);
        Assert.Equal(["KR"], intent.OriginCountries);
        Assert.Equal(["Nordics"], intent.OriginRegions);
        Assert.Equal(["ko"], intent.OriginalLanguages);
        Assert.Equal([TestSearchVocabulary.Id(TestSearchVocabulary.Genres, "thriller")], intent.IncludeGenreIds);
        Assert.Equal([TestSearchVocabulary.Id(TestSearchVocabulary.Tags, "time_travel")], intent.IncludeTagIds);
        Assert.Equal([TestSearchVocabulary.Id(TestSearchVocabulary.Warnings, "vomit")], intent.ExcludeContentWarningIds);
        Assert.Equal([2], intent.FormatIds);
        Assert.Equal([2], intent.EndingIds);
        Assert.Equal([2], intent.StreamingServiceIds);
        Assert.Equal(["Abraham Lincoln"], intent.People);
        Assert.Equal(SearchSort.Newest, intent.Sort);
        Assert.True(intent.SeriesFinished);
        Assert.Equal("Friends reunite.", intent.SearchText);
    }

    [Fact]
    public void Unknown_slugs_are_dropped_and_logged()
    {
        var intent = Map(new
        {
            include_genres = new[] { "thriller", "not_a_genre" },
            origin_countries = new[] { "XX", "GB" },
            streaming_services = new[] { "hulu" },
            kind = "podcast",
            sort = "random",
        });

        Assert.Equal([TestSearchVocabulary.Id(TestSearchVocabulary.Genres, "thriller")], intent.IncludeGenreIds);
        Assert.Equal(["GB"], intent.OriginCountries);
        Assert.Empty(intent.StreamingServiceIds);
        Assert.Null(intent.Kind);
        Assert.Null(intent.Sort);
        Assert.False(intent.IsFallback);
        Assert.Contains(_log.Messages, m => m.Contains("not_a_genre"));
        Assert.Contains(_log.Messages, m => m.Contains("XX"));
        Assert.Contains(_log.Messages, m => m.Contains("hulu"));
    }

    [Fact]
    public void Codes_match_without_regard_to_case_and_repeats_collapse()
    {
        var intent = Map(new { origin_countries = new[] { "kr", "KR", " Kr " }, include_tags = new[] { "Vampires", "vampires" } });

        Assert.Equal(["KR"], intent.OriginCountries);
        Assert.Single(intent.IncludeTagIds);
    }

    [Fact]
    public void Lists_are_capped()
    {
        var intent = Map(new
        {
            people = Enumerable.Range(1, 30).Select(i => $"Person {i}").ToArray(),
            origin_countries = new[] { "GB", "KR", "US" },
            reference_titles = Enumerable.Range(1, 9).Select(i => new { title = $"Title {i}", year = (int?)null }).ToArray(),
        });

        Assert.Equal(SearchIntentMapper.MaxNames, intent.People.Count);
        Assert.Equal(SearchIntentMapper.MaxReferenceTitles, intent.ReferenceTitles.Count);
        Assert.True(intent.OriginCountries.Count <= SearchIntentMapper.MaxPerList);
    }

    [Fact]
    public void Years_are_clamped_and_swapped()
    {
        var clamped = Map(new { year_min = 1200, year_max = 2999 });
        Assert.Equal(SearchIntentMapper.MinYear, clamped.YearMin);
        Assert.Equal(2031, clamped.YearMax);

        var swapped = Map(new { year_min = 2020, year_max = 1990 });
        Assert.Equal(1990, swapped.YearMin);
        Assert.Equal(2020, swapped.YearMax);
    }

    [Fact]
    public void Runtime_seasons_and_rating_are_clamped()
    {
        var intent = Map(new { max_runtime_minutes = 99999, max_seasons = 500, min_imdb_rating = 14.2 });

        Assert.Equal(SearchIntentMapper.MaxRuntime, intent.MaxRuntimeMinutes);
        Assert.Equal(SearchIntentMapper.MaxSeasonCount, intent.MaxSeasons);
        Assert.Equal(10, intent.MinImdbRating);
        Assert.Null(Map(new { max_seasons = 0 }).MaxSeasons);   // 0 means not mentioned

        Assert.Null(Map(new { min_imdb_rating = 0 }).MinImdbRating);
        Assert.Equal(7.5, Map(new { min_imdb_rating = 7.5 }).MinImdbRating);
    }

    [Fact]
    public void An_exclusion_beats_the_same_inclusion()
    {
        var intent = Map(new { include_genres = new[] { "comedy", "drama" }, exclude_genres = new[] { "comedy" } });

        Assert.Equal([TestSearchVocabulary.Id(TestSearchVocabulary.Genres, "drama")], intent.IncludeGenreIds);
        Assert.Equal([TestSearchVocabulary.Id(TestSearchVocabulary.Genres, "comedy")], intent.ExcludeGenreIds);
    }

    [Fact]
    public void Reference_titles_keep_the_title_and_drop_impossible_years()
    {
        var intent = Map(new
        {
            reference_titles = new object[]
            {
                new { title = "Gossip Girl", year = (int?)null },
                new { title = "Dark", year = (int?)2017 },
                new { title = "Dark", year = (int?)2017 },
                new { title = "Old", year = (int?)1500 },
                new { title = "  ", year = (int?)null },
            },
        });

        Assert.Equal(
            [new ReferenceTitle("Gossip Girl", null), new ReferenceTitle("Dark", 2017), new ReferenceTitle("Old", null)],
            intent.ReferenceTitles);
    }

    [Fact]
    public void The_not_mentioned_values_map_to_null()
    {
        var intent = Map();

        Assert.Null(intent.Kind);
        Assert.Null(intent.Sort);
        Assert.Null(intent.SeriesFinished);
        Assert.Null(intent.YearMin);
        Assert.Null(intent.YearMax);
        Assert.Null(intent.MaxRuntimeMinutes);
        Assert.Null(intent.MaxSeasons);
        Assert.Null(intent.MinImdbRating);
        Assert.Null(intent.SearchText);
    }

    [Theory]
    [InlineData("finished", true)]
    [InlineData("ongoing", false)]
    [InlineData("any", null)]
    [InlineData("FINISHED", true)]
    [InlineData("whenever", null)]
    public void Series_finished_reads_its_three_values(string written, bool? expected)
    {
        Assert.Equal(expected, Map(new { series_finished = written }).SeriesFinished);
    }

    [Fact]
    public void A_reference_title_with_year_zero_has_no_year()
    {
        var intent = Map(new { reference_titles = new[] { new { title = "Dark", year = 0 }, new { title = "Lost", year = 2004 } } });

        Assert.Equal([new ReferenceTitle("Dark", null), new ReferenceTitle("Lost", 2004)], intent.ReferenceTitles);
    }

    [Fact]
    public void A_blank_search_text_is_null()
    {
        Assert.Null(Map(new { search_text = "   " }).SearchText);
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("")]
    [InlineData("[1, 2]")]
    [InlineData("\"text\"")]
    [InlineData("{\"kind\": ")]
    public void An_answer_that_is_not_a_json_object_falls_back_to_the_raw_text(string json)
    {
        var intent = NewMapper().Map(json, Vocab, "korean shows");

        Assert.True(intent.IsFallback);
        Assert.Equal("korean shows", intent.SearchText);
        Assert.Empty(intent.OriginCountries);
        Assert.Empty(intent.IncludeGenreIds);
        Assert.Null(intent.Kind);
    }

    [Fact]
    public void Missing_properties_are_treated_as_not_mentioned()
    {
        var intent = NewMapper().Map("{}", Vocab, "x");

        Assert.False(intent.IsFallback);
        Assert.Empty(intent.People);
        Assert.Null(intent.YearMin);
    }

    [Fact]
    public void The_log_never_contains_the_search_text()
    {
        NewMapper().Map("not json", Vocab, "my secret query");

        Assert.DoesNotContain(_log.Messages, m => m.Contains("my secret query"));
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }
}
