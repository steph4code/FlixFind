using FlixFind.Tests.Shared;
using System.Net;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import;
using FlixFind.Import.Matching;
using FlixFind.Import.Pipeline;
using FlixFind.Import.Tmdb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class MatchNewTitlesStepTests(PostgresFixture db) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("DELETE FROM catalog.tmdb_match_failure");
        await db.ExecAsync("""
            INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English'), ('ko', 'Korean')
            ON CONFLICT DO NOTHING
            """);
        await db.ExecAsync("CREATE SCHEMA IF NOT EXISTS staging");
        await db.ExecAsync("DROP TABLE IF EXISTS staging.candidate");
        await db.ExecAsync("""
            CREATE TABLE staging.candidate (
                imdb_id text, title_type text, primary_title text, original_title text, start_year int, end_year int,
                runtime_minutes int, imdb_rating numeric(3,1), imdb_votes int, season_count int, episode_count int)
            """);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private sealed class FakeMatcher(Func<Candidate, MatchResult> respond) : ITitleMatcher
    {
        private int _calls;
        public int Calls => _calls;
        public List<string> Order { get; } = [];

        public Task<MatchResult> MatchAsync(Candidate candidate, CancellationToken ct)
        {
            Interlocked.Increment(ref _calls);
            lock (Order) Order.Add(candidate.ImdbId);
            return Task.FromResult(respond(candidate));
        }
    }

    private static MatchResult.Matched Match(int tmdbId, string language = "en", string[]? countries = null, Kind kind = Kind.Movie) =>
        new(new TitleDetails
        {
            Kind = kind, TmdbId = tmdbId, DisplayTitle = $"Title {tmdbId}", OriginalTitle = $"Title {tmdbId}",
            OriginalLanguage = language, OriginCountries = countries ?? ["US"],
        }, CrossList: false);

    /// <summary>Candidate tt{n} has n as its TMDB id when matched with <see cref="ByNumber"/>.</summary>
    private static int Num(Candidate c) => int.Parse(c.ImdbId[2..]);

    private static MatchResult ByNumber(Candidate c) => Match(Num(c));

    private async Task Stage(params (int Number, int Votes)[] rows)
    {
        foreach (var (n, votes) in rows)
            await db.ExecAsync($"""
                INSERT INTO staging.candidate (imdb_id, title_type, primary_title, original_title, imdb_rating, imdb_votes)
                VALUES ('tt{n}', 'movie', 'Candidate {n}', 'Candidate {n}', 7.5, {votes})
                """);
    }

    private (MatchNewTitlesStep Step, ImportContext Ctx) Build(
        FakeMatcher matcher, int batchSize = 500, int concurrency = 1, int retryDays = 30, int? limit = null)
    {
        var services = new ServiceCollection();
        services.AddDbContext<FlixFindDbContext>(o => o.UseFlixFindNpgsql(db.DataSource));
        services.AddSingleton<ITitleMatcher>(matcher);
        var provider = services.BuildServiceProvider();

        var options = Options.Create(new CatalogImportOptions
        {
            BatchSize = batchSize, MaxConcurrency = concurrency, RetryDays = retryDays,
        });
        var scopes = provider.GetRequiredService<IServiceScopeFactory>();
        var step = new MatchNewTitlesStep(
            scopes, db.DataSource, options, TimeProvider.System,
            new CandidateQueue(db.DataSource, options, TimeProvider.System),
            new TitlePageWriter(scopes, db.DataSource, TimeProvider.System, new TitleEnrichmentWriter(TimeProvider.System), NullLogger<TitlePageWriter>.Instance),
            NullLogger<MatchNewTitlesStep>.Instance);
        // New titles point at their run, so the run's row has to exist.
        var runId = Guid.NewGuid();
        db.ExecAsync($"""
            INSERT INTO catalog.import_run (run_id, started_at, status, min_votes, matched, not_found, errors, inserted, updated)
            VALUES ('{runId}', now(), 'running', 100, 0, 0, 0, 0, 0)
            """).GetAwaiter().GetResult();
        return (step, new ImportContext { RunId = runId, MatchCount = limit });
    }

    private Task<long> Count(string table) => db.ScalarAsync<long>($"SELECT count(*) FROM {table}");

    [Fact]
    public async Task Inserts_matched_titles_in_vote_order_and_counts_them()
    {
        await Stage((1, 500), (2, 9000), (3, 100), (4, 500));
        var matcher = new FakeMatcher(ByNumber);
        var (step, ctx) = Build(matcher);

        await step.ExecuteAsync(ctx, default);

        Assert.Equal(["tt2", "tt1", "tt4", "tt3"], matcher.Order);
        Assert.Equal(4, await Count("catalog.title"));
        Assert.Equal(4, ctx.Stats.Matched);
        Assert.Equal(4, ctx.Stats.Inserted);
        Assert.Equal(7.5m, await db.ScalarAsync<decimal>("SELECT imdb_rating FROM catalog.title WHERE imdb_id = 'tt1'"));
        Assert.Equal(0, await Count("catalog.tmdb_match_failure"));
    }

    [Fact]
    public async Task A_chosen_kind_matches_only_that_kind_and_pages_on_by_votes()
    {
        await Stage((1, 900), (3, 700), (5, 500));
        foreach (var (n, votes) in new[] { (2, 800), (4, 600) })
            await db.ExecAsync($"""
                INSERT INTO staging.candidate (imdb_id, title_type, primary_title, original_title, imdb_rating, imdb_votes)
                VALUES ('tt{n}', 'tvSeries', 'Series {n}', 'Series {n}', 7.5, {votes})
                """);
        var matcher = new FakeMatcher(c => Match(Num(c), kind: Kind.Tv));
        var (step, ctx) = Build(matcher, batchSize: 1);

        await step.ExecuteAsync(new ImportContext { RunId = ctx.RunId, Kind = Kind.Tv }, default);

        Assert.Equal(["tt2", "tt4"], matcher.Order);
        Assert.Equal(2, await Count("catalog.title"));
    }

    [Fact]
    public async Task New_titles_record_the_run_that_added_them()
    {
        await Stage((1, 500), (2, 400));
        var (step, ctx) = Build(new FakeMatcher(ByNumber));

        await step.ExecuteAsync(ctx, default);

        Assert.Equal(2, await db.ScalarAsync<long>($"SELECT count(*) FROM catalog.title WHERE created_by_run_id = '{ctx.RunId}'"));
    }

    [Fact]
    public async Task Pages_through_the_whole_queue()
    {
        await Stage((1, 100), (2, 100), (3, 100), (4, 100), (5, 100));
        var (step, ctx) = Build(new FakeMatcher(ByNumber), batchSize: 2);

        await step.ExecuteAsync(ctx, default);

        Assert.Equal(5, await Count("catalog.title"));
    }

    [Fact]
    public async Task Skips_existing_titles_and_recent_failures_but_retries_old_ones()
    {
        await Stage((1, 900), (2, 800), (3, 700), (4, 600));
        await db.ExecAsync("""
            INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language, origin_countries, status)
            VALUES ('movie', 1, 'tt1', 'Existing', 'Existing', 'en', ARRAY['US'], 'released')
            """);
        await db.ExecAsync($"""
            INSERT INTO catalog.tmdb_match_failure (imdb_id, attempted_at, error) VALUES
              ('tt2', now() - interval '2 days', 'recent'),
              ('tt3', now() - interval '60 days', 'old')
            """);
        var matcher = new FakeMatcher(ByNumber);
        var (step, ctx) = Build(matcher);

        await step.ExecuteAsync(ctx, default);

        Assert.Equal(["tt3", "tt4"], matcher.Order);
        Assert.Equal(["tt1", "tt3", "tt4"], await Ids());
        // The old failure row is cleared once the title matches; the recent one stays.
        Assert.Equal(["tt2"], await FailureIds());
    }

    [Fact]
    public async Task Records_not_found_but_not_transient_failures()
    {
        await Stage((1, 900), (2, 800), (3, 700));
        var matcher = new FakeMatcher(c => Num(c) switch
        {
            1 => new MatchResult.NotFound("No such title."),
            2 => new MatchResult.Failed("network down"),
            _ => Match(3),
        });
        var (step, ctx) = Build(matcher);

        await step.ExecuteAsync(ctx, default);

        Assert.Equal(1, ctx.Stats.NotFound);
        Assert.Equal(1, ctx.Stats.Errors);
        Assert.Equal(["tt3"], await Ids());
        Assert.Equal(["tt1"], await FailureIds());
        Assert.Equal("No such title.", await db.ScalarAsync<string>("SELECT error FROM catalog.tmdb_match_failure WHERE imdb_id = 'tt1'"));

        // The transient failure is retried on the next run.
        var second = new FakeMatcher(ByNumber);
        var (step2, ctx2) = Build(second);
        await step2.ExecuteAsync(ctx2, default);
        Assert.Equal(["tt2"], second.Order);
    }

    [Fact]
    public async Task Bad_rows_become_failures_without_losing_the_page()
    {
        await Stage((1, 900), (2, 800), (3, 700), (4, 600), (5, 500), (6, 400));
        await db.ExecAsync("""
            INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language, origin_countries, status)
            VALUES ('movie', 600, 'tt600', 'Owner', 'Owner', 'en', ARRAY['US'], 'released')
            """);
        var matcher = new FakeMatcher(c => Num(c) switch
        {
            1 => Match(1, language: "zz"),            // language not in the catalog
            2 => Match(2, countries: []),             // mapper refuses: no origin country
            3 => Match(600),                          // tmdb id already in the catalog
            4 => Match(40),
            5 => Match(40),                           // same tmdb id as tt4, earlier in the page
            _ => Match(6),
        });
        var (step, ctx) = Build(matcher);

        await step.ExecuteAsync(ctx, default);

        Assert.Equal(["tt4", "tt6", "tt600"], await Ids());
        Assert.Equal(["tt1", "tt2", "tt3", "tt5"], await FailureIds());
        Assert.Contains("tt600", await db.ScalarAsync<string>("SELECT error FROM catalog.tmdb_match_failure WHERE imdb_id = 'tt3'"));
        Assert.Contains("tt4", await db.ScalarAsync<string>("SELECT error FROM catalog.tmdb_match_failure WHERE imdb_id = 'tt5'"));
        Assert.Equal(2, ctx.Stats.Inserted);
    }

    [Fact]
    public async Task A_row_the_database_rejects_does_not_lose_the_rest_of_the_page()
    {
        await Stage((1, 900), (2, 800), (3, 700));
        // Someone else saves tt2 while the page is being matched, so the batch insert hits uq_title_imdb.
        var matcher = new FakeMatcher(c =>
        {
            if (c.ImdbId == "tt2")
                db.ExecAsync("""
                    INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language, origin_countries, status)
                    VALUES ('movie', 999, 'tt2', 'Raced', 'Raced', 'en', ARRAY['US'], 'released')
                    """).GetAwaiter().GetResult();
            return ByNumber(c);
        });
        var (step, ctx) = Build(matcher);

        await step.ExecuteAsync(ctx, default);

        Assert.Equal(["tt1", "tt2", "tt3"], await Ids());
        Assert.Equal("Raced", await db.ScalarAsync<string>("SELECT display_title FROM catalog.title WHERE imdb_id = 'tt2'"));
        Assert.Equal(["tt2"], await FailureIds());
        Assert.Equal(2, ctx.Stats.Inserted);
    }

    [Fact]
    public async Task Limit_stops_the_run_and_keeps_the_page_small()
    {
        await Stage((1, 900), (2, 800), (3, 700), (4, 600), (5, 500));
        var matcher = new FakeMatcher(ByNumber);
        var (step, ctx) = Build(matcher, limit: 2);

        await step.ExecuteAsync(ctx, default);

        Assert.Equal(2, matcher.Calls);
        Assert.Equal(2, ctx.Stats.Matched);
        Assert.Equal(["tt1", "tt2"], await Ids());
    }

    [Fact]
    public async Task Limit_counts_only_matches_so_misses_do_not_use_it_up()
    {
        await Stage((1, 900), (2, 800), (3, 700), (4, 600));
        var matcher = new FakeMatcher(c => Num(c) <= 2 ? new MatchResult.NotFound("no") : Match(Num(c)));
        var (step, ctx) = Build(matcher, limit: 2);

        await step.ExecuteAsync(ctx, default);

        Assert.Equal(["tt3", "tt4"], await Ids());
        Assert.Equal(["tt1", "tt2"], await FailureIds());
    }

    [Fact]
    public async Task Unauthorized_stops_the_run_and_keeps_pages_already_saved()
    {
        await Stage((1, 900), (2, 800), (3, 700), (4, 600));
        var matcher = new FakeMatcher(c => c.ImdbId == "tt3"
            ? throw new TmdbUnauthorizedException(HttpStatusCode.Unauthorized)
            : ByNumber(c));
        var (step, ctx) = Build(matcher, batchSize: 2);

        await Assert.ThrowsAsync<TmdbUnauthorizedException>(() => step.ExecuteAsync(ctx, default));

        Assert.Equal(["tt1", "tt2"], await Ids());
    }

    [Fact]
    public async Task Stops_when_tmdb_keeps_failing()
    {
        var rows = Enumerable.Range(1, 80).Select(n => (n, 1000 - n)).ToArray();
        await Stage(rows);
        var matcher = new FakeMatcher(_ => new MatchResult.Failed("down"));
        var (step, ctx) = Build(matcher);

        await Assert.ThrowsAsync<InvalidOperationException>(() => step.ExecuteAsync(ctx, default));

        Assert.InRange(matcher.Calls, MatchNewTitlesStep.MaxConsecutiveFailures, MatchNewTitlesStep.MaxConsecutiveFailures + 2);
        Assert.Equal(0, await Count("catalog.title"));
        Assert.Equal(0, await Count("catalog.tmdb_match_failure"));
    }

    private async Task<string[]> Ids() => await Column("SELECT imdb_id FROM catalog.title ORDER BY imdb_id");

    private async Task<string[]> FailureIds() => await Column("SELECT imdb_id FROM catalog.tmdb_match_failure ORDER BY imdb_id");

    private async Task<string[]> Column(string sql)
    {
        var list = new List<string>();
        await using var cmd = db.DataSource.CreateCommand(sql);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(r.GetString(0));
        return [.. list];
    }
}
