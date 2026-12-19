using FlixFind.Api.Search;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pgvector;

namespace FlixFind.Api.Tests.Search;

[Collection(PostgresCollection.Name)]
public sealed class SearchServiceTests(PostgresFixture db) : IAsyncLifetime
{
    private const int FirstTmdbId = 9_100_000;
    private const string Sub = "test-search-user";
    private const string RunText = "search run test";
    private const string NewPersonSub = "test-search-new-person";
    private static readonly string[] OtherSubs = [NewPersonSub, "someone-new", "someone-else"];

    private readonly FakeSearchIntentClient _intents = new();
    private readonly FakeEmbeddingClient _embeddings = new();
    private readonly FakeWhyClient _why = new();
    private readonly SearchOptions _options = new();
    private int _nextTmdbId = FirstTmdbId;

    public async Task InitializeAsync()
    {
        await Cleanup();
        // Other test classes reset these tables, so they are created here and left alone after.
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('KR', 'South Korea'), ('US', 'United States'), ('GB', 'United Kingdom') ON CONFLICT DO NOTHING");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English'), ('ko', 'Korean') ON CONFLICT DO NOTHING");
        await db.ExecAsync("""
            INSERT INTO catalog.age_rating (country, rating, min_age)
            VALUES ('US', 'TV-MA', 17), ('US', 'TV-Y7', 7), ('GB', '12', 12), ('GB', '18', 18)
            ON CONFLICT DO NOTHING
            """);
    }

    public Task DisposeAsync() => Cleanup();

    private async Task Cleanup()
    {
        await db.ExecAsync($"DELETE FROM catalog.search_run WHERE search_text = '{RunText}'");
        await db.ExecAsync($"DELETE FROM catalog.title WHERE tmdb_id >= {FirstTmdbId} AND tmdb_id < {FirstTmdbId + 10_000}");
        await db.ExecAsync($"""DELETE FROM account."user" WHERE cognito_sub = '{Sub}'""");
        foreach (var other in OtherSubs) await db.ExecAsync($"""DELETE FROM account."user" WHERE cognito_sub = '{other}'""");
        await db.ExecAsync("DELETE FROM catalog.person WHERE tmdb_person_id >= 9100000");
        await db.ExecAsync($"DELETE FROM catalog.search_run WHERE search_text = '{RunText}'");
    }

    private FlixFindDbContext NewContext() =>
        new(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);

    private SearchService NewService(FlixFindDbContext ctx)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var opts = Options.Create(_options);
        var vocabulary = new SearchVocabularyProvider(ctx, cache, opts);
        var parser = new SearchIntentParser(
            vocabulary, _intents, new SearchIntentMapper(NullLogger<SearchIntentMapper>.Instance, TimeProvider.System),
            cache, opts, NullLogger<SearchIntentParser>.Instance);
        return new SearchService(
            ctx, new SearchRequestValidator(opts), parser, vocabulary, new ViewerProfileLoader(ctx, opts),
            new ReferenceTitleResolver(ctx, opts), _embeddings, new SearchFilter(ctx),
            new SearchRanker(ctx, new TasteReranker(ctx, opts), opts), new WhyService(ctx, _why, opts),
            new SearchRunRecorder(ctx, opts, TimeProvider.System, NullLogger<SearchRunRecorder>.Instance),
            opts, NullLogger<SearchService>.Instance);
    }

    private void Intent(params (string Field, object? Value)[] fields) => _intents.ReplyJson = FakeSearchIntentClient.Json(fields);

    /// <summary>Searches as <paramref name="sub"/>; with none given, as a new person who has set nothing yet.</summary>
    private async Task<SearchResponseDto> SearchAsync(string? sub = null, string text = "anything", string? country = null, int? page = null)
    {
        await using var ctx = NewContext();
        var result = await NewService(ctx).SearchAsync(sub ?? NewPersonSub, new SearchRequest(text, country, page), CancellationToken.None);
        Assert.Null(result.Errors);
        return result.Value!;
    }

    private async Task<Dictionary<string, string[]>> SearchErrorsAsync(string? text, string? country = null, int? page = null) =>
        await SearchErrorsAsync(new SearchRequest(text, country, page));

    private async Task<Dictionary<string, string[]>> SearchErrorsAsync(SearchRequest request)
    {
        await using var ctx = NewContext();
        var result = await NewService(ctx).SearchAsync(NewPersonSub, request, CancellationToken.None);
        return result.Errors!;
    }

    private async Task<string[]> TitlesAsync(string? sub = null, string? country = null) =>
        (await SearchAsync(sub, country: country)).Titles.Select(t => t.Title).ToArray();

    private Task<short> IdOf(string table, string slug) =>
        table == "streaming_service"
            ? db.ScalarAsync<short>($"SELECT service_id FROM avail.streaming_service WHERE slug = '{slug}'")
            : db.ScalarAsync<short>($"SELECT {table}_id FROM catalog.{table} WHERE slug = '{slug}'");

    /// <summary>A 1024-dimension vector with only its first two values set, which is all a test needs to say "close" or "far".</summary>
    private static float[] Vec(float x, float y)
    {
        var v = new float[1024];
        v[0] = x;
        v[1] = y;
        return v;
    }

    private sealed class Seed
    {
        public required string Name { get; init; }
        public Kind Kind { get; init; } = Kind.Tv;
        public string Country { get; init; } = "KR";
        public string Language { get; init; } = "ko";
        public int Year { get; init; } = 2019;
        public string Status { get; init; } = Title.Statuses.Ended;
        public bool Limited { get; init; }
        public int? Runtime { get; init; }
        public short? Seasons { get; init; }
        public decimal Rating { get; init; } = 7m;
        public int Votes { get; init; } = 1000;
        public float[]? Embedding { get; init; }
        public string Format { get; init; } = "live_action";
        public string[] Genres { get; init; } = [];
        public string[] CentralGenres { get; init; } = [];
        public string[] Tags { get; init; } = [];
        public string[] CentralTags { get; init; } = [];
        public string[] Warnings { get; init; } = [];
        public string[] Services { get; init; } = [];
        public string ServiceCountry { get; init; } = "KR";
        public string[] People { get; init; } = [];
        public string[] Places { get; init; } = [];
        public string[] Credits { get; init; } = [];
        public bool Classified { get; init; } = true;
        public bool Active { get; init; } = true;
        public string? OriginalName { get; init; }
        public string? Tagline { get; init; }
        public int? EpisodeCount { get; init; }
        /// <summary>Age ratings as "COUNTRY:rating", for example "US:TV-MA".</summary>
        public string[] AgeRatings { get; init; } = [];
    }

    private async Task<long> AddAsync(Seed s)
    {
        await using var ctx = NewContext();
        var tmdb = _nextTmdbId++;
        var title = new Title
        {
            Kind = s.Kind,
            TmdbId = tmdb,
            ImdbId = $"tt{tmdb}",
            DisplayTitle = s.Name,
            OriginalTitle = s.OriginalName ?? s.Name,
            OriginalLanguage = s.Language,
            OriginCountries = [s.Country],
            Status = s.Kind == Kind.Movie ? Title.Statuses.Released : s.Status,
            IsLimitedSeries = s.Kind == Kind.Tv && s.Limited,
            ReleaseDate = new DateOnly(s.Year, 6, 1),
            RuntimeMinutes = s.Runtime,
            SeasonCount = s.Kind == Kind.Tv ? s.Seasons : null,
            EpisodeCount = s.EpisodeCount,
            ImdbRating = s.Rating,
            ImdbVotes = s.Votes,
            IsActive = s.Active,
            FormatId = s.Classified ? await IdOf("format", s.Format) : null,
            AboutPeople = s.People,
            AboutPlaces = s.Places,
            Tagline = s.Tagline,
        };
        if (s.Embedding is not null)
        {
            title.Embedding = new HalfVector(s.Embedding.Select(f => (Half)f).ToArray());
            title.EmbeddingModel = "test@1024";
        }
        ctx.Titles.Add(title);
        await ctx.SaveChangesAsync();
        var id = title.TitleId;

        foreach (var slug in s.Genres.Concat(s.CentralGenres).Distinct())
            ctx.TitleGenres.Add(new TitleGenre { TitleId = id, GenreId = await IdOf("genre", slug), IsCentral = s.CentralGenres.Contains(slug) });
        foreach (var slug in s.Tags.Concat(s.CentralTags).Distinct())
            ctx.TitleTags.Add(new TitleTag { TitleId = id, TagId = await IdOf("tag", slug), IsCentral = s.CentralTags.Contains(slug) });
        foreach (var slug in s.Warnings)
            ctx.TitleContentWarnings.Add(new TitleContentWarning { TitleId = id, ContentWarningId = await IdOf("content_warning", slug) });
        foreach (var slug in s.Services)
            ctx.TitleProviders.Add(new TitleProvider { TitleId = id, Country = s.ServiceCountry, ServiceId = await IdOf("streaming_service", slug).ConfigureAwait(false), FirstSeen = new DateOnly(2024, 1, 1) });
        foreach (var rating in s.AgeRatings)
        {
            var (country, name) = (rating[..2], rating[3..]);
            var ratingId = await ctx.AgeRatings.Where(r => r.Country == country && r.Rating == name).Select(r => r.AgeRatingId).SingleAsync();
            ctx.TitleAgeRatings.Add(new TitleAgeRating { TitleId = id, AgeRatingId = ratingId });
        }
        foreach (var name in s.Credits)
        {
            var person = new Person { TmdbPersonId = _nextTmdbId++, Name = name };
            ctx.People.Add(person);
            await ctx.SaveChangesAsync();
            ctx.TitleCredits.Add(new TitleCredit { TitleId = id, PersonId = person.PersonId, Role = TitleCredit.Roles.Cast });
        }
        await ctx.SaveChangesAsync();
        return id;
    }

    // ----- The catalog most filter tests use. Votes decide the order when nothing else does: A, B, C. -----

    private async Task SeedCatalogAsync()
    {
        await AddAsync(new Seed
        {
            Name = "A Seoul thriller", Year = 2019, Status = Title.Statuses.Ended, Runtime = 60, Seasons = 1, Rating = 8.0m, Votes = 5000,
            Genres = ["thriller"], CentralGenres = ["crime"], Tags = ["time_travel"], Warnings = ["animal_harm"],
            Services = ["netflix", "prime-video"], People = ["Kim Yu-na"], Credits = ["Lee Min-ho"],
        });
        await AddAsync(new Seed
        {
            Name = "B Busan drama", Year = 2021, Status = Title.Statuses.Ongoing, Runtime = 45, Seasons = 3, Rating = 7.0m, Votes = 4000,
            Genres = ["drama"], Services = ["prime-video"],
        });
        await AddAsync(new Seed
        {
            Name = "C Hollywood film", Kind = Kind.Movie, Country = "US", Language = "en", Year = 2010, Runtime = 120, Rating = 9.0m, Votes = 3000,
            Format = "animation", Genres = ["thriller", "comedy"],
        });
    }

    public static IEnumerable<object?[]> Filters() =>
    [
        ["kind", "tv", new[] { "A", "B" }],
        ["kind", "movie", new[] { "C" }],
        ["origin_countries", new[] { "KR" }, new[] { "A", "B" }],
        ["exclude_origin_countries", new[] { "KR" }, new[] { "C" }],
        ["original_languages", new[] { "en" }, new[] { "C" }],
        ["year_min", 2020, new[] { "B" }],
        ["year_max", 2019, new[] { "A", "C" }],
        ["max_runtime_minutes", 90, new[] { "A", "B" }],
        ["max_seasons", 1, new[] { "A" }],
        ["series_finished", true, new[] { "A" }],
        ["series_finished", false, new[] { "B" }],
        ["formats", new[] { "animation" }, new[] { "C" }],
        ["include_genres", new[] { "thriller" }, new[] { "A", "C" }],
        ["include_genres", new[] { "thriller", "comedy" }, new[] { "C" }],
        ["include_genres", new[] { "crime" }, new[] { "A" }],
        ["exclude_genres", new[] { "drama" }, new[] { "A", "C" }],
        ["exclude_tags", new[] { "time_travel" }, new[] { "B", "C" }],
        ["exclude_content_warnings", new[] { "animal_harm" }, new[] { "B", "C" }],
        ["min_imdb_rating", 7.5, new[] { "A", "C" }],
        ["people", new[] { "Kim Yu-na" }, new[] { "A" }],
        ["credits", new[] { "lee min-ho" }, new[] { "A" }],
        ["credits", new[] { "Lee Min-ho", "Nobody Else" }, Array.Empty<string>()],
    ];

    [Theory]
    [MemberData(nameof(Filters))]
    public async Task Each_hard_filter_keeps_only_the_titles_that_satisfy_it(string field, object value, string[] expected)
    {
        await SeedCatalogAsync();
        Intent((field, value));

        var titles = await TitlesAsync();

        Assert.Equal(expected, titles.Select(t => t[..1]));
    }

    [Fact]
    public async Task A_region_stands_for_its_countries()
    {
        await SeedCatalogAsync();
        await db.ExecAsync("UPDATE catalog.country SET region = 'Nordics' WHERE code = 'GB'");
        try
        {
            await AddAsync(new Seed { Name = "D Nordic noir", Country = "GB", Language = "en", Votes = 10 });
            Intent(("origin_regions", new[] { "Nordics" }));

            Assert.Equal(["D Nordic noir"], await TitlesAsync());
        }
        finally
        {
            await db.ExecAsync("UPDATE catalog.country SET region = NULL WHERE code = 'GB'");
        }
    }

    [Fact]
    public async Task A_streaming_service_filter_uses_the_country()
    {
        await SeedCatalogAsync();
        Intent(("streaming_services", new[] { "netflix" }));

        Assert.Equal(["A Seoul thriller"], await TitlesAsync(country: "KR"));
        Assert.Empty(await TitlesAsync(country: "US"));
    }

    [Fact]
    public async Task A_streaming_service_without_a_country_asks_for_one()
    {
        Intent(("streaming_services", new[] { "netflix" }));

        Assert.Contains("country", await SearchErrorsAsync("on netflix"));
    }

    [Fact]
    public async Task Cards_list_the_services_that_carry_the_title_in_the_country()
    {
        await SeedCatalogAsync();
        Intent(("kind", "tv"));

        var cards = (await SearchAsync(country: "KR")).Titles;

        Assert.Equal(["netflix", "prime-video"], cards[0].ServiceSlugs);
        Assert.Equal(["prime-video"], cards[1].ServiceSlugs);
        Assert.Equal(2019, cards[0].Year);
    }

    [Fact]
    public async Task Cards_carry_the_origin_country()
    {
        await AddAsync(new Seed { Name = "Hollywood", Country = "US", Language = "en" });
        await AddAsync(new Seed { Name = "Seoul" });

        var cards = (await SearchAsync()).Titles.ToDictionary(c => c.Title);

        Assert.Equal("US", cards["Hollywood"].OriginCountry);
        Assert.Equal("KR", cards["Seoul"].OriginCountry);
    }

    [Fact]
    public async Task Cards_carry_the_tagline_and_leave_it_null_when_there_is_none()
    {
        await AddAsync(new Seed { Name = "Hooked", Tagline = "A heist with a heart. Slick and warm." });
        await AddAsync(new Seed { Name = "Plain" });

        var cards = (await SearchAsync()).Titles.ToDictionary(c => c.Title);

        Assert.Equal("A heist with a heart. Slick and warm.", cards["Hooked"].Tagline);
        Assert.Null(cards["Plain"].Tagline);
    }

    [Fact]
    public async Task Inactive_and_unclassified_titles_are_never_found()
    {
        await AddAsync(new Seed { Name = "Visible" });
        await AddAsync(new Seed { Name = "Dropped by TMDB", Active = false });
        await AddAsync(new Seed { Name = "Not classified yet", Classified = false });

        Assert.Equal(["Visible"], await TitlesAsync());
    }

    // ----- Reference titles -----

    [Fact]
    public async Task A_reference_title_is_resolved_and_left_out_of_the_results()
    {
        await AddAsync(new Seed { Name = "Gossip Girl", Embedding = Vec(1, 0), Votes = 9000 });
        await AddAsync(new Seed { Name = "Pretty Little Liars", Embedding = Vec(0.9f, 0.1f) });
        await AddAsync(new Seed { Name = "Far away", Embedding = Vec(0, 1) });
        Intent(("kind", "tv"), ("reference_titles", new[] { new { title = "gossip girl", year = (int?)null } }));

        var response = await SearchAsync();

        Assert.Equal(["Gossip Girl"], response.ReferenceTitles.Select(r => r.Title));
        Assert.Equal(2019, response.ReferenceTitles[0].Year);
        Assert.Equal(["Pretty Little Liars", "Far away"], response.Titles.Select(t => t.Title));
    }

    [Fact]
    public async Task A_close_but_inexact_name_is_matched_by_trigram_similarity()
    {
        await AddAsync(new Seed { Name = "Gossip Girl", Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Something else", Embedding = Vec(0, 1) });
        Intent(("reference_titles", new[] { new { title = "Gosip Girl", year = (int?)null } }));

        var response = await SearchAsync();

        Assert.Equal(["Gossip Girl"], response.ReferenceTitles.Select(r => r.Title));
        Assert.Equal(["Something else"], response.Titles.Select(t => t.Title));
    }

    [Fact]
    public async Task A_name_that_matches_nothing_is_ignored()
    {
        await AddAsync(new Seed { Name = "Something else", Embedding = Vec(0, 1) });
        Intent(("reference_titles", new[] { new { title = "Zzzzzz", year = (int?)null } }));

        var response = await SearchAsync();

        Assert.Empty(response.ReferenceTitles);
        Assert.Equal(["Something else"], response.Titles.Select(t => t.Title));
    }

    [Fact]
    public async Task A_reference_prefers_the_asked_kind_then_the_year_then_the_most_voted()
    {
        await AddAsync(new Seed { Name = "Dark", Kind = Kind.Movie, Year = 2010, Votes = 90_000, Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Dark", Year = 2017, Votes = 500, Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Dark", Year = 2020, Votes = 100, Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Dark", Year = 2021, Votes = 900, Embedding = Vec(1, 0) });

        Intent(("kind", "tv"), ("reference_titles", new[] { new { title = "Dark", year = (int?)null } }));
        Assert.Equal(2021, (await SearchAsync()).ReferenceTitles[0].Year);

        Intent(("kind", "tv"), ("reference_titles", new[] { new { title = "Dark", year = (int?)2017 } }));
        Assert.Equal(2017, (await SearchAsync()).ReferenceTitles[0].Year);

        Intent(("reference_titles", new[] { new { title = "Dark", year = (int?)null } }));
        Assert.Equal(2010, (await SearchAsync()).ReferenceTitles[0].Year);
    }

    [Fact]
    public async Task A_reference_without_an_embedding_is_not_used()
    {
        await AddAsync(new Seed { Name = "No vector yet" });
        await AddAsync(new Seed { Name = "Other", Embedding = Vec(0, 1) });
        Intent(("reference_titles", new[] { new { title = "No vector yet", year = (int?)null } }));

        Assert.Empty((await SearchAsync()).ReferenceTitles);
    }

    // ----- Ranking -----

    [Fact]
    public async Task The_search_text_is_embedded_as_a_query_and_the_closest_title_comes_first()
    {
        await AddAsync(new Seed { Name = "Far", Embedding = Vec(0, 1), Votes = 9000 });
        await AddAsync(new Seed { Name = "Near", Embedding = Vec(1, 0), Votes = 1 });
        _embeddings.Vectors["dark thrillers"] = Vec(1, 0);
        Intent(("search_text", "dark thrillers"));

        var titles = await TitlesAsync();

        Assert.Equal(["Near", "Far"], titles);
        Assert.Equal([FlixFind.Ai.Embedding.EmbeddingInputType.Query], _embeddings.Types);
    }

    [Fact]
    public async Task Titles_without_a_vector_are_left_out_when_ranking_by_one()
    {
        await AddAsync(new Seed { Name = "Embedded", Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Not embedded yet" });
        _embeddings.Vectors["dark"] = Vec(1, 0);
        Intent(("search_text", "dark"));

        Assert.Equal(["Embedded"], await TitlesAsync());
    }

    [Fact]
    public async Task Include_tags_reorder_results_and_a_central_tag_counts_double()
    {
        await AddAsync(new Seed { Name = "X plain", Embedding = Vec(1, 0), Votes = 9000 });
        await AddAsync(new Seed { Name = "Y incidental tag", Embedding = Vec(1, 0), Votes = 5000, Tags = ["time_travel"] });
        await AddAsync(new Seed { Name = "Z central tag", Embedding = Vec(1, 0), Votes = 1000, CentralTags = ["time_travel"] });
        _embeddings.Vectors["twisty"] = Vec(1, 0);

        Intent(("search_text", "twisty"));
        Assert.Equal(["X plain", "Y incidental tag", "Z central tag"], await TitlesAsync());

        Intent(("search_text", "twisty"), ("include_tags", new[] { "time_travel" }));
        Assert.Equal(["Z central tag", "Y incidental tag"], await TitlesAsync());
    }

    [Fact]
    public async Task Tags_the_notes_named_count_for_more_than_the_tags_from_the_moods()
    {
        await AddAsync(new Seed { Name = "Mood match", Embedding = Vec(1, 0), CentralTags = ["romantic", "funny"] });
        await AddAsync(new Seed { Name = "Note match", Embedding = Vec(1, 0), CentralTags = ["time_travel"] });
        _embeddings.Vectors["twisty"] = Vec(1, 0);
        Intent(("search_text", "twisty"), ("include_tags", new[] { "romantic", "funny", "time_travel" }));
        _intents.RepliesByText["time travel"] = FakeSearchIntentClient.Json(("include_tags", new[] { "time_travel" }));

        // Two moods outweigh one tag when nothing says which one the person typed...
        Assert.Equal(["Mood match", "Note match"], await TitlesForAsync(new SearchRequest("romantic, funny, time travel", null, null)));
        // ...and not when the person's own notes named it.
        Assert.Equal(["Note match", "Mood match"], await TitlesForAsync(new SearchRequest("romantic, funny, time travel", null, null, Notes: "time travel")));
    }

    [Fact]
    public async Task Titles_with_none_of_the_asked_for_tags_are_left_out_rather_than_filling_the_page()
    {
        await AddAsync(new Seed { Name = "Has the tag", Embedding = Vec(1, 0), Tags = ["time_travel"] });
        await AddAsync(new Seed { Name = "Lacks the tag", Embedding = Vec(0.6f, 0.8f) });
        _embeddings.Vectors["twisty"] = Vec(1, 0);
        Intent(("search_text", "twisty"), ("include_tags", new[] { "time_travel" }));

        Assert.Equal(["Has the tag"], await TitlesAsync());
    }

    [Fact]
    public async Task One_of_several_asked_for_tags_is_enough_and_having_more_ranks_higher()
    {
        await AddAsync(new Seed { Name = "Only romantic", Embedding = Vec(1, 0), Votes = 9000, Tags = ["romantic"] });
        await AddAsync(new Seed { Name = "Both", Embedding = Vec(1, 0), Votes = 1000, Tags = ["romantic", "funny"] });
        await AddAsync(new Seed { Name = "Neither", Embedding = Vec(1, 0), Votes = 20000 });
        _embeddings.Vectors["rom-com"] = Vec(1, 0);
        Intent(("search_text", "rom-com"), ("include_tags", new[] { "romantic", "funny" }));

        Assert.Equal(["Both", "Only romantic"], await TitlesAsync());
    }

    [Fact]
    public async Task A_place_or_subject_match_can_lift_a_slightly_less_similar_title()
    {
        // 0.99 cosine similarity is a distance of 0.01, which a 0.03 place boost outweighs.
        await AddAsync(new Seed { Name = "Closer", Embedding = Vec(1, 0), Votes = 9000 });
        await AddAsync(new Seed { Name = "In Seoul", Embedding = Vec(0.99f, 0.141f), Places = ["Seoul"] });
        _embeddings.Vectors["city"] = Vec(1, 0);

        Intent(("search_text", "city"));
        Assert.Equal(["Closer", "In Seoul"], await TitlesAsync());

        Intent(("search_text", "city"), ("places", new[] { "Seoul" }));
        Assert.Equal(["In Seoul", "Closer"], await TitlesAsync());
    }

    [Fact]
    public async Task Both_the_text_and_the_reference_pull_the_ranking()
    {
        await AddAsync(new Seed { Name = "Reference", Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Like the reference", Embedding = Vec(0.9f, 0.1f) });
        await AddAsync(new Seed { Name = "Like the text", Embedding = Vec(0.1f, 0.9f) });
        _embeddings.Vectors["moody"] = Vec(0, 1);
        Intent(("search_text", "moody"), ("reference_titles", new[] { new { title = "Reference", year = (int?)null } }));

        _options.TextWeight = 0.1;
        _options.ReferenceWeight = 0.9;
        Assert.Equal(["Like the reference", "Like the text"], await TitlesAsync());

        _options.TextWeight = 0.9;
        _options.ReferenceWeight = 0.1;
        Assert.Equal(["Like the text", "Like the reference"], await TitlesAsync());
    }

    [Fact]
    public async Task Without_any_vector_the_most_voted_come_first()
    {
        await AddAsync(new Seed { Name = "Quiet", Votes = 10 });
        await AddAsync(new Seed { Name = "Popular", Votes = 9000 });
        Intent();

        Assert.Equal(["Popular", "Quiet"], await TitlesAsync());
        Assert.Equal(0, _embeddings.Calls);
    }

    [Fact]
    public async Task A_failed_embedding_call_still_gives_results()
    {
        await AddAsync(new Seed { Name = "Quiet", Votes = 10, Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Popular", Votes = 9000, Embedding = Vec(0, 1) });
        _embeddings.Fail = true;
        Intent(("search_text", "dark"));

        Assert.Equal(["Popular", "Quiet"], await TitlesAsync());
    }

    [Theory]
    [InlineData("rating", new[] { "C", "A", "B" })]
    [InlineData("newest", new[] { "B", "A", "C" })]
    [InlineData("popular", new[] { "A", "B", "C" })]
    public async Task Another_sort_replaces_relevance_and_skips_the_embedding_call(string sort, string[] expected)
    {
        await SeedCatalogAsync();
        _embeddings.Vectors["x"] = Vec(1, 0);
        Intent(("sort", sort), ("search_text", "x"));

        var titles = await TitlesAsync();

        Assert.Equal(expected, titles.Select(t => t[..1]));
        Assert.Equal(0, _embeddings.Calls);
    }

    [Fact]
    public async Task Results_come_in_pages_and_say_whether_another_follows()
    {
        _options.PageSize = 2;
        await AddAsync(new Seed { Name = "One", Votes = 300 });
        await AddAsync(new Seed { Name = "Two", Votes = 200 });
        await AddAsync(new Seed { Name = "Three", Votes = 100 });
        Intent();

        var first = await SearchAsync(page: 1);
        var second = await SearchAsync(page: 2);

        Assert.Equal(["One", "Two"], first.Titles.Select(t => t.Title));
        Assert.True(first.HasMore);
        Assert.Equal(["Three"], second.Titles.Select(t => t.Title));
        Assert.False(second.HasMore);
        Assert.Equal(2, second.Page);
    }

    [Fact]
    public async Task The_intent_comes_back_as_slugs()
    {
        Intent(("kind", "tv"), ("origin_countries", new[] { "KR" }), ("include_genres", new[] { "thriller" }),
            ("exclude_content_warnings", new[] { "animal_harm" }), ("streaming_services", new[] { "netflix" }),
            ("search_text", "dark"));
        _embeddings.Vectors["dark"] = Vec(1, 0);

        var intent = (await SearchAsync(country: "KR")).Intent;

        Assert.Equal(Kind.Tv, intent.Kind);
        Assert.Equal(["KR"], intent.OriginCountries);
        Assert.Equal(["thriller"], intent.IncludeGenres);
        Assert.Equal(["animal_harm"], intent.ExcludeContentWarnings);
        Assert.Equal(["netflix"], intent.StreamingServices);
        Assert.Equal("dark", intent.SearchText);
    }

    // ----- Validation -----

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_text_is_a_validation_error(string? text)
    {
        Assert.Contains("text", await SearchErrorsAsync(text));
        Assert.Equal(0, _intents.Calls);
    }

    [Fact]
    public async Task Text_over_the_limit_is_a_validation_error()
    {
        Assert.Contains("text", await SearchErrorsAsync(new string('a', _options.MaxQueryLength + 1)));
    }

    [Fact]
    public async Task A_bad_page_or_country_is_a_validation_error()
    {
        Assert.Contains("page", await SearchErrorsAsync("dark", page: 0));
        Assert.Contains("country", await SearchErrorsAsync("dark", country: "ZZ"));
    }

    // ----- A signed-in person's saved defaults -----

    private async Task AddUserAsync(string? homeCountry = "KR", short? minRating = null, int? minVotes = null,
        string[]? services = null, string[]? exclusions = null)
    {
        await using var ctx = NewContext();
        var user = new User { CognitoSub = Sub, HomeCountry = homeCountry, DefaultMinRating = minRating, DefaultMinVotes = minVotes };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();
        foreach (var slug in services ?? [])
            ctx.UserServices.Add(new UserService { UserId = user.UserId, ServiceId = await IdOf("streaming_service", slug) });
        foreach (var slug in exclusions ?? [])
            ctx.UserDefaultExclusions.Add(new UserDefaultExclusion { UserId = user.UserId, ContentWarningId = await IdOf("content_warning", slug) });
        await ctx.SaveChangesAsync();
    }

    [Fact]
    public async Task The_home_country_stands_in_for_a_missing_one()
    {
        await SeedCatalogAsync();
        await AddUserAsync(homeCountry: "KR");
        Intent(("streaming_services", new[] { "netflix" }));

        Assert.Equal(["A Seoul thriller"], await TitlesAsync(Sub));
        Assert.Empty(await TitlesAsync(Sub, country: "US"));
    }

    [Fact]
    public async Task The_saved_minimum_rating_applies_unless_the_search_names_one()
    {
        await SeedCatalogAsync();
        await AddUserAsync(minRating: 7);   // B is 7.0, A 8.0, C 9.0
        Intent();
        Assert.Equal(["A", "B", "C"], (await TitlesAsync(Sub)).Select(t => t[..1]));

        await db.ExecAsync($"""UPDATE account."user" SET default_min_rating = 8 WHERE cognito_sub = '{Sub}'""");
        Assert.Equal(["A", "C"], (await TitlesAsync(Sub)).Select(t => t[..1]));

        Intent(("min_imdb_rating", 8.5));
        Assert.Equal(["C"], (await TitlesAsync(Sub)).Select(t => t[..1]));
        Assert.Equal(["C"], (await TitlesAsync()).Select(t => t[..1]));
    }

    [Fact]
    public async Task The_saved_minimum_votes_apply_to_a_signed_in_person_only()
    {
        await SeedCatalogAsync();
        await AddUserAsync(minVotes: 3500);
        Intent();

        Assert.Equal(["A", "B"], (await TitlesAsync(Sub)).Select(t => t[..1]));
        Assert.Equal(["A", "B", "C"], (await TitlesAsync()).Select(t => t[..1]));
    }

    [Fact]
    public async Task Saved_services_apply_unless_the_search_names_some()
    {
        await SeedCatalogAsync();
        await AddUserAsync(services: ["prime-video"]);   // A and B stream there

        Intent();
        Assert.Equal(["A", "B"], (await TitlesAsync(Sub)).Select(t => t[..1]));
        Assert.Equal(["A", "B", "C"], (await TitlesAsync()).Select(t => t[..1]));

        Intent(("streaming_services", new[] { "netflix" }));
        Assert.Equal(["A"], (await TitlesAsync(Sub)).Select(t => t[..1]));
    }

    [Fact]
    public async Task Saved_content_warnings_are_left_out_and_so_are_the_ones_the_search_adds()
    {
        await SeedCatalogAsync();
        await AddAsync(new Seed { Name = "D gory", Votes = 10, Warnings = ["graphic_violence_or_gore"] });
        await AddUserAsync(exclusions: ["animal_harm"]);

        Intent();
        Assert.Equal(["B", "C", "D"], (await TitlesAsync(Sub)).Select(t => t[..1]));
        Assert.Equal(["A", "B", "C", "D"], (await TitlesAsync()).Select(t => t[..1]));

        Intent(("exclude_content_warnings", new[] { "graphic_violence_or_gore" }));
        Assert.Equal(["B", "C"], (await TitlesAsync(Sub)).Select(t => t[..1]));
    }

    [Fact]
    public async Task A_person_with_no_account_yet_just_gets_no_defaults()
    {
        await SeedCatalogAsync();
        Intent();

        Assert.Equal(3, (await TitlesAsync("someone-new")).Length);
    }

    // ----- Several reference titles: close to ANY of them counts -----

    [Fact]
    public async Task A_title_close_to_any_one_reference_beats_one_between_them()
    {
        await AddAsync(new Seed { Name = "Ref one", Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Ref two", Embedding = Vec(0, 1) });
        await AddAsync(new Seed { Name = "Between them", Embedding = Vec(0.7f, 0.7f), Votes = 9000 });
        await AddAsync(new Seed { Name = "Near one", Embedding = Vec(0.95f, 0.05f), Votes = 10 });
        await AddAsync(new Seed { Name = "Near two", Embedding = Vec(0.05f, 0.95f), Votes = 20 });
        Intent(("reference_titles", new[]
        {
            new { title = "Ref one", year = (int?)null },
            new { title = "Ref two", year = (int?)null },
        }));

        var titles = await TitlesAsync();

        // The mean of the two references points at "Between them", which is not close to either.
        Assert.Equal(["Between them"], titles.TakeLast(1));
        Assert.Equal(["Near one", "Near two"], titles.Take(2).Order());
    }

    // ----- IMDb rating nudges relevance -----

    [Fact]
    public async Task A_better_rated_title_wins_when_relevance_is_equal()
    {
        await AddAsync(new Seed { Name = "Meh", Embedding = Vec(1, 0), Rating = 5m, Votes = 9000 });
        await AddAsync(new Seed { Name = "Great", Embedding = Vec(1, 0), Rating = 9m, Votes = 10 });
        _embeddings.Vectors["twisty"] = Vec(1, 0);
        Intent(("search_text", "twisty"));

        Assert.Equal(["Great", "Meh"], await TitlesAsync());
    }

    [Fact]
    public async Task A_rating_does_not_outrank_a_clearly_closer_title()
    {
        await AddAsync(new Seed { Name = "Close but plain", Embedding = Vec(1, 0), Rating = 5m });
        await AddAsync(new Seed { Name = "Far but great", Embedding = Vec(0.8f, 0.6f), Rating = 10m });
        _embeddings.Vectors["twisty"] = Vec(1, 0);
        Intent(("search_text", "twisty"));

        Assert.Equal(["Close but plain", "Far but great"], await TitlesAsync());
    }

    [Fact]
    public async Task Without_anything_to_measure_distance_to_rating_does_not_replace_popularity()
    {
        await AddAsync(new Seed { Name = "Beloved by few", Rating = 9.5m, Votes = 10 });
        await AddAsync(new Seed { Name = "Watched by many", Rating = 5m, Votes = 9000 });
        Intent();

        Assert.Equal(["Watched by many", "Beloved by few"], await TitlesAsync());
    }

    // ----- What a signed-in person thinks of titles -----

    private async Task ReactAsync(long titleId, Rating? rating, DateTimeOffset? at = null, bool didNotFinish = false, bool favorite = false) =>
        await db.ExecAsync($"""
            INSERT INTO account.user_title_reaction (user_id, title_id, rating, did_not_finish, is_favorite, updated_at)
            SELECT user_id, {titleId}, {(rating is { } r ? $"'{r.ToDb()}'" : "NULL")}, {didNotFinish}, {favorite}, '{(at ?? DateTimeOffset.UtcNow):O}'
            FROM account."user" WHERE cognito_sub = '{Sub}'
            """);

    /// <summary>A 1024-dimension vector with only its first three values set.</summary>
    private static float[] Vec3(float x, float y, float z)
    {
        var v = new float[1024];
        v[0] = x;
        v[1] = y;
        v[2] = z;
        return v;
    }

    [Theory]
    [InlineData(Rating.Liked, false, false)]
    [InlineData(Rating.Okay, false, false)]
    [InlineData(Rating.Disliked, false, false)]
    [InlineData(Rating.Okay, true, false)]   // a rating wins over "did not finish"
    [InlineData(null, true, true)]
    public async Task Titles_the_person_has_rated_are_left_out_but_not_those_they_only_did_not_finish(Rating? rating, bool didNotFinish, bool shown)
    {
        await AddUserAsync();
        var reacted = await AddAsync(new Seed { Name = "Reacted to", Votes = 9000 });
        await AddAsync(new Seed { Name = "Untouched", Votes = 10 });
        await ReactAsync(reacted, rating, didNotFinish: didNotFinish);
        Intent();

        Assert.Equal(shown ? ["Reacted to", "Untouched"] : ["Untouched"], await TitlesAsync(Sub));
        Assert.Equal(["Reacted to", "Untouched"], await TitlesAsync());   // a visitor has no reactions
    }

    [Fact]
    public async Task One_persons_reactions_do_not_leave_titles_out_for_another()
    {
        await AddUserAsync();
        var reacted = await AddAsync(new Seed { Name = "Reacted to" });
        await ReactAsync(reacted, Rating.Liked);
        Intent();

        Assert.Equal(["Reacted to"], await TitlesAsync("someone-else"));
    }

    // ----- Standing settings -----

    private Task SetAsync(string column, string value) =>
        db.ExecAsync($"""UPDATE account."user" SET {column} = {value} WHERE cognito_sub = '{Sub}'""");

    [Fact]
    public async Task English_subtitles_keep_only_titles_made_in_english()
    {
        await AddUserAsync();
        await AddAsync(new Seed { Name = "Seoul drama", Language = "ko" });
        await AddAsync(new Seed { Name = "London drama", Language = "en", Country = "GB" });
        Intent();

        Assert.Equal(2, (await TitlesAsync(Sub)).Length);
        await SetAsync("subtitles", "'english'");

        Assert.Equal(["London drama"], await TitlesAsync(Sub));
        Assert.Equal(2, (await TitlesAsync()).Length);   // a visitor has no settings
    }

    [Theory]
    [InlineData(false, new[] { "Fresh" })]
    [InlineData(true, new[] { "Seen", "Fresh" })]
    public async Task Rated_titles_come_back_only_when_the_person_includes_seen_ones(bool includeSeen, string[] expected)
    {
        await AddUserAsync();
        var seen = await AddAsync(new Seed { Name = "Seen", Votes = 9000 });
        await AddAsync(new Seed { Name = "Fresh", Votes = 10 });
        await ReactAsync(seen, Rating.Liked);
        await SetAsync("include_seen", includeSeen ? "true" : "false");
        Intent();

        Assert.Equal(expected, await TitlesAsync(Sub));
    }

    [Theory]
    [InlineData(true, new[] { "Saved", "Other" })]
    [InlineData(false, new[] { "Other" })]
    public async Task Watchlist_titles_come_back_only_when_the_person_includes_them(bool includeWatchlist, string[] expected)
    {
        await AddUserAsync();
        var saved = await AddAsync(new Seed { Name = "Saved", Votes = 9000 });
        var removed = await AddAsync(new Seed { Name = "Other", Votes = 10 });
        await db.ExecAsync($"""
            INSERT INTO account.watchlist_item (user_id, title_id, is_deleted, deleted_at)
            SELECT user_id, {saved}, false, NULL FROM account."user" WHERE cognito_sub = '{Sub}'
            """);
        await db.ExecAsync($"""
            INSERT INTO account.watchlist_item (user_id, title_id, is_deleted, deleted_at)
            SELECT user_id, {removed}, true, now() FROM account."user" WHERE cognito_sub = '{Sub}'
            """);
        await SetAsync("include_watchlist", includeWatchlist ? "true" : "false");
        Intent();

        // A title taken off the watchlist is not on it, so it stays either way.
        Assert.Equal(expected, await TitlesAsync(Sub));
    }

    /// <summary>A liked title along the x axis, 8 well-rated titles near it, and 3 far from it (y axis), the best rated of those named Far 1.</summary>
    private async Task SeedSurpriseCatalogAsync()
    {
        var liked = await AddAsync(new Seed { Name = "Liked", Embedding = Vec(1, 0), Votes = 1 });
        await ReactAsync(liked, Rating.Liked);
        for (var i = 1; i <= 8; i++)
            await AddAsync(new Seed { Name = $"Near {i}", Embedding = Vec(1, 0.05f * i), Votes = 5000 - i, Rating = 7m });
        await AddAsync(new Seed { Name = "Far 1", Embedding = Vec(0, 1), Votes = 100, Rating = 9m });
        await AddAsync(new Seed { Name = "Far 2", Embedding = Vec(0, 1), Votes = 100, Rating = 8m });
        await AddAsync(new Seed { Name = "Far 3", Embedding = Vec(0, 1), Votes = 100, Rating = 6m });
        _embeddings.Vectors["mood"] = Vec(1, 0.3f);
        Intent(("search_text", "mood"));
    }

    [Fact]
    public async Task Two_surprises_from_outside_their_taste_are_mixed_into_page_one()
    {
        await AddUserAsync();
        await SeedSurpriseCatalogAsync();

        var titles = (await SearchAsync(Sub)).Titles.Select(t => t.Title).ToArray();

        Assert.Equal("Far 1", titles[2]);
        Assert.Equal("Far 2", titles[5]);
        Assert.Equal(titles.Length, titles.Distinct().Count());
        Assert.DoesNotContain("Far 3", titles.Take(8));   // only the two best are reserved
    }

    [Fact]
    public async Task Surprises_never_repeat_on_a_later_page()
    {
        await AddUserAsync();
        await SeedSurpriseCatalogAsync();
        _options.PageSize = 6;

        var first = (await SearchAsync(Sub, page: 1)).Titles.Select(t => t.Title).ToArray();
        var second = (await SearchAsync(Sub, page: 2)).Titles.Select(t => t.Title).ToArray();

        Assert.Equal(6, first.Length);
        Assert.Equal(["Far 1", "Far 2"], first.Where(t => t.StartsWith("Far", StringComparison.Ordinal) && t != "Far 3"));
        Assert.Empty(second.Intersect(first));
        Assert.DoesNotContain("Far 1", second);
        Assert.DoesNotContain("Far 2", second);
    }

    [Fact]
    public async Task No_surprises_when_the_person_turns_them_off_has_no_taste_or_is_a_visitor()
    {
        await AddUserAsync();
        await SeedSurpriseCatalogAsync();

        await SetAsync("include_surprises", "false");
        var off = (await SearchAsync(Sub)).Titles.Select(t => t.Title).ToArray();
        Assert.DoesNotContain("Far 1", off.Take(8));

        await SetAsync("include_surprises", "true");
        Assert.Contains("Far 1", (await SearchAsync(Sub)).Titles.Take(3).Select(t => t.Title));
        var visitor = (await SearchAsync()).Titles.Select(t => t.Title).ToArray();
        Assert.DoesNotContain("Far 1", visitor.Take(8));

        // Nothing liked: taste is inactive, so there is nothing to be outside of.
        await db.ExecAsync($"""DELETE FROM account.user_title_reaction WHERE user_id = (SELECT user_id FROM account."user" WHERE cognito_sub = '{Sub}')""");
        Assert.DoesNotContain("Far 1", (await SearchAsync(Sub)).Titles.Take(8).Select(t => t.Title));
    }

    /// <summary>L is what the person likes. P and Q are equally close to L and to the search text, so only a dislike or a did-not-finish can split them.</summary>
    private async Task<(long Liked, long P, long Q)> SeedTasteCatalogAsync()
    {
        var liked = await AddAsync(new Seed { Name = "Liked", Embedding = Vec3(1, 0, 0) });
        var p = await AddAsync(new Seed { Name = "P", Embedding = Vec3(0.8f, 0.6f, 0), Votes = 9000 });
        var q = await AddAsync(new Seed { Name = "Q", Embedding = Vec3(0.8f, 0, 0.6f), Votes = 10 });
        _embeddings.Vectors["mood"] = Vec3(1, 0.5f, 0.5f);
        Intent(("search_text", "mood"));
        return (liked, p, q);
    }

    [Fact]
    public async Task Titles_close_to_what_the_person_liked_move_up()
    {
        await AddUserAsync();
        var liked = await AddAsync(new Seed { Name = "Liked", Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Like it", Embedding = Vec(0.8f, 0.6f), Votes = 10 });
        await AddAsync(new Seed { Name = "Not like it", Embedding = Vec(0.6f, 0.8f), Votes = 9000 });
        _embeddings.Vectors["mood"] = Vec(0.7071f, 0.7071f);   // as far from one as from the other
        Intent(("search_text", "mood"));

        // A visitor, and a person who has not liked anything yet: votes split the tie.
        Assert.Equal(["Not like it", "Like it"], (await TitlesAsync()).Where(t => t != "Liked"));
        Assert.Equal(["Not like it", "Like it"], (await TitlesAsync(Sub)).Where(t => t != "Liked"));

        await ReactAsync(liked, Rating.Liked);

        Assert.Equal(["Like it", "Not like it"], await TitlesAsync(Sub));
    }

    [Fact]
    public async Task Tags_and_genres_the_favorites_share_lift_a_title_even_when_its_vector_is_no_closer()
    {
        await AddUserAsync();
        var first = await AddAsync(new Seed { Name = "Fave one", Country = "US", Language = "en", Embedding = Vec(1, 0), Tags = ["time_travel"], Genres = ["comedy"] });
        var second = await AddAsync(new Seed { Name = "Fave two", Country = "US", Language = "en", Embedding = Vec(1, 0), Tags = ["time_travel"], Genres = ["comedy", "drama"] });
        await AddAsync(new Seed { Name = "Popular, nothing shared", Country = "US", Language = "en", Embedding = Vec(1, 0), Votes = 9000 });
        await AddAsync(new Seed { Name = "Shares their tag and genre", Country = "US", Language = "en", Embedding = Vec(1, 0), Votes = 10, Tags = ["time_travel"], Genres = ["comedy"] });
        _embeddings.Vectors["mood"] = Vec(1, 0);
        Intent(("search_text", "mood"));

        // No taste yet: votes decide.
        Assert.Equal(["Popular, nothing shared", "Shares their tag and genre"], (await TitlesAsync(Sub)).Where(t => !t.StartsWith("Fave")));

        await ReactAsync(first, Rating.Liked, favorite: true);
        await ReactAsync(second, Rating.Liked, favorite: true);

        Assert.Equal(["Shares their tag and genre", "Popular, nothing shared"], await TitlesAsync(Sub));
    }

    [Fact]
    public async Task A_title_from_another_country_than_the_favorites_is_nudged_up()
    {
        await AddUserAsync();
        var favorite = await AddAsync(new Seed { Name = "Favorite", Country = "US", Language = "en", Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "Same country", Country = "US", Language = "en", Embedding = Vec(1, 0), Votes = 9000 });
        await AddAsync(new Seed { Name = "Elsewhere", Country = "KR", Embedding = Vec(1, 0), Votes = 10 });
        _embeddings.Vectors["mood"] = Vec(1, 0);
        Intent(("search_text", "mood"));
        await ReactAsync(favorite, Rating.Liked);   // liked, not a favorite: no countries to stay away from

        Assert.Equal(["Same country", "Elsewhere"], await TitlesAsync(Sub));

        await db.ExecAsync($"UPDATE account.user_title_reaction SET is_favorite = true WHERE title_id = {favorite}");

        Assert.Equal(["Elsewhere", "Same country"], await TitlesAsync(Sub));
    }

    [Theory]
    [InlineData(Rating.Disliked, false)]
    [InlineData(null, true)]
    public async Task Titles_close_to_what_the_person_disliked_or_did_not_finish_move_down(Rating? rating, bool didNotFinish)
    {
        await AddUserAsync();
        var (liked, _, _) = await SeedTasteCatalogAsync();
        var other = await AddAsync(new Seed { Name = "Other", Embedding = Vec3(0, 1, 0), Votes = 1 });
        await ReactAsync(liked, Rating.Liked);

        Assert.Equal(["P", "Q"], (await TitlesAsync(Sub)).Where(t => t is "P" or "Q"));   // only the vote tie-break

        await ReactAsync(other, rating, didNotFinish: didNotFinish);   // P is close to Other, Q is not

        Assert.Equal(["Q", "P"], (await TitlesAsync(Sub)).Where(t => t is "P" or "Q"));
    }

    [Fact]
    public async Task Without_a_liked_title_taste_does_nothing_even_with_dislikes()
    {
        await AddUserAsync();
        var (_, _, _) = await SeedTasteCatalogAsync();
        var other = await AddAsync(new Seed { Name = "Other", Embedding = Vec3(0, 1, 0), Votes = 1 });
        await ReactAsync(other, Rating.Disliked);

        Assert.Equal(["P", "Q"], (await TitlesAsync(Sub)).Where(t => t is "P" or "Q"));
    }

    [Fact]
    public async Task Only_the_best_titles_by_relevance_are_re_ranked_by_taste()
    {
        await AddUserAsync();
        var liked = await AddAsync(new Seed { Name = "Liked", Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "First", Embedding = Vec(0.9f, 0.1f) });
        await AddAsync(new Seed { Name = "Second", Embedding = Vec(0.7f, 0.3f) });
        await AddAsync(new Seed { Name = "Third", Embedding = Vec(0.2f, 0.8f) });
        await ReactAsync(liked, Rating.Liked);
        _embeddings.Vectors["mood"] = Vec(1, 0.1f);
        Intent(("search_text", "mood"));
        _options.TastePoolSize = 2;

        Assert.Equal(["First", "Second"], await TitlesAsync(Sub));
    }

    [Fact]
    public async Task Pages_of_taste_ranked_results_follow_on_from_each_other()
    {
        await AddUserAsync();
        var liked = await AddAsync(new Seed { Name = "Liked", Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "One", Embedding = Vec(0.9f, 0.1f) });
        await AddAsync(new Seed { Name = "Two", Embedding = Vec(0.8f, 0.2f) });
        await AddAsync(new Seed { Name = "Three", Embedding = Vec(0.7f, 0.3f) });
        await ReactAsync(liked, Rating.Liked);
        _embeddings.Vectors["mood"] = Vec(1, 0);
        Intent(("search_text", "mood"));
        _options.PageSize = 2;

        var first = await SearchAsync(Sub, page: 1);
        var second = await SearchAsync(Sub, page: 2);

        Assert.Equal(["One", "Two"], first.Titles.Select(t => t.Title));
        Assert.True(first.HasMore);
        Assert.Equal(["Three"], second.Titles.Select(t => t.Title));
        Assert.False(second.HasMore);
    }

    [Fact]
    public async Task Taste_does_not_apply_to_another_sort()
    {
        await AddUserAsync();
        var liked = await AddAsync(new Seed { Name = "Liked", Embedding = Vec(1, 0) });
        await AddAsync(new Seed { Name = "High", Embedding = Vec(0, 1), Rating = 9m });
        await AddAsync(new Seed { Name = "Low", Embedding = Vec(1, 0), Rating = 5m });
        await ReactAsync(liked, Rating.Liked);
        Intent(("sort", "rating"));

        Assert.Equal(["High", "Low"], await TitlesAsync(Sub));
    }

    // ----- Why each title fits, and the search run saved for debugging -----

    [Fact]
    public async Task Every_result_says_why_it_fits()
    {
        await AddAsync(new Seed { Name = "First", Votes = 20 });
        await AddAsync(new Seed { Name = "Second", Votes = 10 });
        Intent();

        var response = await SearchAsync();

        Assert.Equal(["Why: First", "Why: Second"], response.Titles.Select(t => t.Why));
        Assert.Equal(["First", "Second"], _why.Inputs.Single().Titles.Select(t => t.Title));
    }

    [Fact]
    public async Task The_model_is_told_which_liked_title_each_result_is_nearest_to()
    {
        await AddUserAsync();
        var west = await AddAsync(new Seed { Name = "Liked west", Embedding = Vec(1, 0) });
        var north = await AddAsync(new Seed { Name = "Liked north", Embedding = Vec(0, 1) });
        await AddAsync(new Seed { Name = "Near west", Embedding = Vec(0.9f, 0.1f) });
        await AddAsync(new Seed { Name = "Near north", Embedding = Vec(0.1f, 0.9f) });
        await ReactAsync(west, Rating.Liked);
        await ReactAsync(north, Rating.Liked);
        _embeddings.Vectors["mood"] = Vec(1, 1);
        Intent(("search_text", "mood"));

        await SearchAsync(Sub, text: RunText);

        var input = _why.Inputs.Single();
        Assert.Equal(RunText, input.SearchText);
        Assert.Equal(["Liked north", "Liked west"], input.LikedTitles.Order());
        Assert.Equal("Liked west", input.Titles.Single(t => t.Title == "Near west").ClosestLiked);
        Assert.Equal("Liked north", input.Titles.Single(t => t.Title == "Near north").ClosestLiked);
    }

    [Fact]
    public async Task A_long_page_is_explained_in_batches_that_are_put_back_together()
    {
        _options.WhyBatchSize = 2;
        foreach (var votes in new[] { 50, 40, 30, 20, 10 })
            await AddAsync(new Seed { Name = $"Title {votes}", Votes = votes });
        Intent();

        var response = await SearchAsync(text: RunText);

        Assert.Equal([2, 2, 1], _why.Inputs.Select(i => i.Titles.Count));
        Assert.Equal(["Why: Title 50", "Why: Title 40", "Why: Title 30", "Why: Title 20", "Why: Title 10"], response.Titles.Select(t => t.Why));
        var call = await db.ScalarAsync<string>($"SELECT why_call::text FROM catalog.search_run WHERE search_text = '{RunText}'");
        Assert.Contains("\"calls\": 3", call);
    }

    [Fact]
    public async Task A_visitor_gets_reasons_with_no_liked_titles()
    {
        await AddAsync(new Seed { Name = "Only" });
        Intent();

        await SearchAsync();

        var input = _why.Inputs.Single();
        Assert.Empty(input.LikedTitles);
        Assert.Null(input.Titles.Single().ClosestLiked);
    }

    [Fact]
    public async Task Results_still_come_back_when_the_why_call_fails()
    {
        await AddAsync(new Seed { Name = "Only" });
        Intent();
        _why.Fail = true;

        var response = await SearchAsync(text: RunText);

        Assert.Equal(["Only"], response.Titles.Select(t => t.Title));
        Assert.Null(response.Titles.Single().Why);
        var call = await db.ScalarAsync<string>($"SELECT why_call::text FROM catalog.search_run WHERE search_text = '{RunText}'");
        Assert.Contains("The model request failed.", call);
    }

    [Fact]
    public async Task No_why_call_is_made_when_nothing_matches()
    {
        Intent(("kind", "movie"), ("year_min", 3000));

        await SearchAsync();

        Assert.Empty(_why.Inputs);
    }

    [Fact]
    public async Task Each_search_is_saved_with_what_came_back()
    {
        await AddUserAsync();
        var userId = await db.ScalarAsync<int>($"""SELECT user_id FROM account."user" WHERE cognito_sub = '{Sub}'""");
        await AddAsync(new Seed { Name = "Saved result", Tagline = "A hook" });
        Intent();

        await SearchAsync(Sub, text: RunText, country: "KR");

        Assert.Equal(1, await db.ScalarAsync<long>($"SELECT count(*) FROM catalog.search_run WHERE search_text = '{RunText}'"));
        Assert.Equal(userId, await db.ScalarAsync<int>($"SELECT user_id FROM catalog.search_run WHERE search_text = '{RunText}'"));
        Assert.Equal("KR", await db.ScalarAsync<string>($"SELECT country FROM catalog.search_run WHERE search_text = '{RunText}'"));
        var results = await db.ScalarAsync<string>($"SELECT results::text FROM catalog.search_run WHERE search_text = '{RunText}'");
        Assert.Contains("Saved result", results);
        Assert.Contains("Why: Saved result", results);
        var call = await db.ScalarAsync<string>($"SELECT why_call::text FROM catalog.search_run WHERE search_text = '{RunText}'");
        Assert.Contains("\"model\": \"fake\"", call);
    }

    // ----- Account and request filters -----

    private async Task<string[]> TitlesForAsync(SearchRequest request, string? sub = null)
    {
        await using var ctx = NewContext();
        var result = await NewService(ctx).SearchAsync(sub ?? NewPersonSub, request, CancellationToken.None);
        Assert.Null(result.Errors);
        return [.. result.Value!.Titles.Select(t => t.Title)];
    }

    [Fact]
    public async Task A_person_with_no_account_row_gets_one()
    {
        Intent();

        await SearchAsync(NewPersonSub);

        Assert.Equal(1, await db.ScalarAsync<long>($"""SELECT count(*) FROM account."user" WHERE cognito_sub = '{NewPersonSub}'"""));
    }

    [Fact]
    public async Task Kind_FromRequest_OverridesIntent()
    {
        await SeedCatalogAsync();
        Intent(("kind", "tv"));

        var titles = await TitlesForAsync(new SearchRequest("anything", null, null, Kind: Kind.Movie));

        Assert.Equal(["C Hollywood film"], titles);
    }

    [Fact]
    public async Task YoungestViewer_ExcludesTitlesRatedAboveBand()
    {
        await AddAsync(new Seed { Name = "Gentle", AgeRatings = ["US:TV-Y7"] });
        await AddAsync(new Seed { Name = "Grown up", AgeRatings = ["US:TV-MA"] });
        Intent();

        var titles = await TitlesForAsync(new SearchRequest("anything", null, null, YoungestViewer: "7-9"));

        Assert.Equal(["Gentle"], titles);
    }

    [Fact]
    public async Task YoungestViewer_UsesSearchCountryRatingBeforeUs()
    {
        // Rated 18 in the UK but TV-Y7 in the US: for a UK search the UK rating decides.
        await AddAsync(new Seed { Name = "UK strict", AgeRatings = ["US:TV-Y7", "GB:18"] });
        await AddAsync(new Seed { Name = "UK fine", AgeRatings = ["US:TV-MA", "GB:12"] });
        // No UK rating at all: the US one is used.
        await AddAsync(new Seed { Name = "US only", AgeRatings = ["US:TV-Y7"] });
        Intent();

        var uk = await TitlesForAsync(new SearchRequest("anything", "GB", null, YoungestViewer: "13-15"));
        var us = await TitlesForAsync(new SearchRequest("anything", "US", null, YoungestViewer: "13-15"));

        Assert.Equal(["UK fine", "US only"], uk.Order());
        Assert.Equal(["UK strict", "US only"], us.Order());
    }

    [Fact]
    public async Task YoungestViewer_ExcludesUnratedTitles()
    {
        await AddAsync(new Seed { Name = "Unrated" });
        await AddAsync(new Seed { Name = "Rated", AgeRatings = ["US:TV-Y7"] });
        Intent();

        Assert.Empty(await TitlesForAsync(new SearchRequest("anything", null, null, YoungestViewer: "under-7")));
        Assert.Equal(["Rated"], await TitlesForAsync(new SearchRequest("anything", null, null, YoungestViewer: "7-9")));
        Assert.Equal(["Rated", "Unrated"], (await TitlesAsync()).Order());
    }

    [Fact]
    public async Task MinEpisodes_ExcludesShortSeries_KeepsMovies()
    {
        await AddAsync(new Seed { Name = "Short", EpisodeCount = 8 });
        await AddAsync(new Seed { Name = "Long", EpisodeCount = 30 });
        await AddAsync(new Seed { Name = "Unknown count" });
        await AddAsync(new Seed { Name = "A film", Kind = Kind.Movie });
        Intent();

        var titles = await TitlesForAsync(new SearchRequest("anything", null, null, MinEpisodes: 20));

        Assert.Equal(["A film", "Long"], titles.Order());
    }

    [Fact]
    public async Task Subtitles_FromRequest_OverridesTheSavedChoice()
    {
        await AddUserAsync();
        await AddAsync(new Seed { Name = "Korean", Language = "ko" });
        await AddAsync(new Seed { Name = "English", Language = "en", Country = "US" });
        Intent();

        Assert.Equal(["English", "Korean"], (await TitlesForAsync(new SearchRequest("anything", null, null), Sub)).Order());
        Assert.Equal(["English"], await TitlesForAsync(new SearchRequest("anything", null, null, Subtitles: Subtitles.English), Sub));
    }

    [Fact]
    public async Task UnknownAgeBand_ReturnsValidationProblem()
    {
        var errors = await SearchErrorsAsync(new SearchRequest("anything", null, null, YoungestViewer: "toddler"));

        Assert.Equal(["Not a known age band: toddler."], errors["youngestViewer"]);
    }

    [Fact]
    public async Task UnsupportedMinEpisodes_ReturnsValidationProblem()
    {
        var errors = await SearchErrorsAsync(new SearchRequest("anything", null, null, MinEpisodes: 7));

        Assert.Equal(["Pick one of: 6, 10, 20."], errors["minEpisodes"]);
    }
}
