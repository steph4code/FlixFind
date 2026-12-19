using System.Runtime.CompilerServices;
using System.Text.Json;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Classification;
using FlixFind.Import.Pipeline;
using FlixFind.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tests.Classification;

/// <summary>The submit and collect steps against a real database and a fake Anthropic.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ClassificationPipelineTests(PostgresFixture db) : IAsyncLifetime
{
    private const string Model = "claude-sonnet-5-5";
    private const string Fallback = "claude-sonnet-5";

    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("DELETE FROM catalog.import_run");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    // ---- fakes and setup ----

    private sealed class FakeClient : IClassificationClient
    {
        public List<(string Id, string Model, List<ClassificationRequest> Requests)> Created { get; } = [];
        public Dictionary<string, BatchState> States { get; } = [];
        public Dictionary<string, List<BatchItem>> Results { get; } = [];
        public int Reads { get; private set; }

        public Task<string> CreateBatchAsync(
            ClassificationPrompt prompt, string model, IReadOnlyList<ClassificationRequest> requests, CancellationToken ct)
        {
            var id = $"msgbatch_{Created.Count + 1}";
            Created.Add((id, model, requests.ToList()));
            States[id] = BatchState.InProgress;
            return Task.FromResult(id);
        }

        public Task<BatchState> GetBatchStateAsync(string batchId, CancellationToken ct) =>
            Task.FromResult(States.GetValueOrDefault(batchId, BatchState.Missing));

        public async IAsyncEnumerable<BatchItem> StreamResultsAsync(string batchId, [EnumeratorCancellation] CancellationToken ct)
        {
            Reads++;
            // Results come back in any order.
            foreach (var item in Results[batchId].AsEnumerable().Reverse())
            {
                await Task.Yield();
                yield return item;
            }
        }
    }

    private sealed record Harness(
        FakeClient Client, SubmitClassificationStep Submit, CollectClassificationStep Collect, ClassificationAudit Audit,
        SubmitWarningCheckStep Warnings);

    private Harness Build(ClassificationOptions? options = null, int batchSize = 500)
    {
        options ??= new ClassificationOptions { Model = Model, FallbackModel = Fallback };
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<FlixFindDbContext>(o => o.UseFlixFindNpgsql(db.DataSource));
        services.AddScoped<ClassificationPromptBuilder>();
        services.AddSingleton<ClassificationResultMapper>();
        var provider = services.BuildServiceProvider();
        var scopes = provider.GetRequiredService<IServiceScopeFactory>();

        var client = new FakeClient();
        var audit = new ClassificationAudit(scopes);
        var opts = Options.Create(options);
        return new Harness(
            client,
            new SubmitClassificationStep(client, audit, scopes, opts, TimeProvider.System, NullLogger<SubmitClassificationStep>.Instance),
            new CollectClassificationStep(client, audit, scopes, Options.Create(new CatalogImportOptions { BatchSize = batchSize }),
                TimeProvider.System, NullLogger<CollectClassificationStep>.Instance),
            audit,
            new SubmitWarningCheckStep(client, audit, scopes, opts, NullLogger<SubmitWarningCheckStep>.Instance));
    }

    private async Task<ImportContext> NewRun(int? limit = null)
    {
        var runId = Guid.NewGuid();
        await db.ExecAsync($"""
            INSERT INTO catalog.import_run (run_id, started_at, status, min_votes, matched, not_found, errors, inserted, updated)
            VALUES ('{runId}', now() + interval '{DateTime.Now.Ticks % 100000} microseconds', 'running', 100, 0, 0, 0, 0, 0)
            """);
        return new ImportContext { RunId = runId, ClassifyCount = limit };
    }

    private async Task<long> AddTitle(int number, int? votes, bool active = true, string overview = "TMDB text", string country = "US")
    {
        await db.ExecAsync($"""
            INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language,
                                       origin_countries, status, imdb_votes, is_active, overview)
            VALUES ('movie', {number}, 'tt{number}', 'Title {number}', 'Title {number}', 'en', ARRAY['{country}'], 'released',
                    {(votes?.ToString() ?? "NULL")}, {active.ToString().ToLowerInvariant()}, '{overview}')
            """);
        return await db.ScalarAsync<long>($"SELECT title_id FROM catalog.title WHERE imdb_id = 'tt{number}'");
    }

    private static string Answer(string? overview = "A spoiler-free setup.", string format = "live_action", bool vomit = false, string? vomitStatus = null) =>
        JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["knowledge"] = "well_known",
            ["format"] = format,
            ["audience"] = "adult",
            ["based_on"] = "original",
            ["protagonist_age"] = "adult",
            ["ending"] = "happy",
            ["time_period"] = "2010s",
            ["central_genres"] = new[] { "drama" },
            ["other_genres"] = new[] { "comedy" },
            ["central_tags"] = new[] { "love_triangle" },
            ["other_tags"] = new[] { "friendship" },
            ["story_elements"] = new[] { "two brothers" },
            ["people"] = Array.Empty<string>(),
            ["events"] = Array.Empty<string>(),
            ["places"] = new[] { "Seoul" },
            ["subjects"] = Array.Empty<string>(),
            ["overview"] = overview,
            ["tagline"] = "Two brothers, one love. Tense and tender.",
            ["content_warnings"] = new Dictionary<string, object>
            {
                ["vomit"] = new { status = vomitStatus ?? (vomit ? "present" : "absent"), note = "A scene.", source = "own knowledge" },
            },
            ["uncertain"] = new[] { "ending: chose happy over bittersweet" },
            ["missing_vocabulary"] = new[] { "heist chess" },
        });

    private static BatchItem Done(long id, string text) => new(id, BatchItemKind.Succeeded, "end_turn", text);

    /// <summary>Submits one batch for everything waiting, then returns the harness and the batch id.</summary>
    private async Task<(Harness H, ImportContext Submitted, string BatchId)> SubmitOne(params long[] _)
    {
        var h = Build();
        var ctx = await NewRun();
        await h.Submit.ExecuteAsync(ctx, default);
        return (h, ctx, h.Client.Created.Single().Id);
    }

    private async Task<ImportRun> ReadRun(Guid runId)
    {
        await using var ctx = new FlixFindDbContext(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);
        return await ctx.ImportRuns.AsNoTracking().SingleAsync(r => r.RunId == runId);
    }

    private Task<long> Count(string table, long titleId) => db.ScalarAsync<long>($"SELECT count(*) FROM {table} WHERE title_id = {titleId}");

    // ---- submit ----

    [Fact]
    public async Task Submit_sends_the_most_voted_unclassified_active_titles_and_records_the_batch()
    {
        var low = await AddTitle(1, 100);
        var high = await AddTitle(2, 9000);
        var none = await AddTitle(3, null);
        await AddTitle(4, 99999, active: false);
        var done = await AddTitle(5, 50000);
        await db.ExecAsync($"UPDATE catalog.title SET format_id = (SELECT min(format_id) FROM catalog.format) WHERE title_id = {done}");

        var (h, ctx, batchId) = await SubmitOne();

        Assert.Equal([high, low, none], h.Client.Created.Single().Requests.Select(r => r.TitleId));
        Assert.Equal(Model, h.Client.Created.Single().Model);
        Assert.Equal(3, ctx.Stats.ClassificationSubmitted);

        var saved = (await ReadRun(ctx.RunId)).ClassificationBatches.Single();
        Assert.Equal(batchId, saved.ExternalId);
        Assert.Equal(ClassificationBatch.Statuses.Open, saved.Status);
        Assert.Equal([high, low, none], saved.TitleIds);
    }

    [Fact]
    public async Task Submit_lets_countries_take_turns_so_one_country_cannot_fill_the_run()
    {
        var us = new List<long>();
        for (var i = 1; i <= 4; i++) us.Add(await AddTitle(i, 1000 - i * 10, country: "US")); // 990, 980, 970, 960
        var kr1 = await AddTitle(11, 500, country: "KR");
        var kr2 = await AddTitle(12, 400, country: "KR");
        var tiny = await AddTitle(21, 300, country: "TV"); // a country with one title joins the shared group

        var h = Build(new ClassificationOptions { Model = Model, FallbackModel = Fallback, MinCountryTitles = 2 });
        await h.Submit.ExecuteAsync(await NewRun(limit: 5), default);

        // Turn 1: US's best, KR's best, the shared group's best. Turn 2: US's second, then KR's second.
        Assert.Equal([us[0], kr1, tiny, us[1], kr2], h.Client.Created.Single().Requests.Select(r => r.TitleId));
    }

    [Fact]
    public async Task Submit_respects_the_per_run_cap_and_the_classify_count()
    {
        for (var i = 1; i <= 5; i++) await AddTitle(i, i * 100);

        var h = Build(new ClassificationOptions { Model = Model, FallbackModel = Fallback, MaxTitlesPerRun = 3 });
        await h.Submit.ExecuteAsync(await NewRun(), default);
        Assert.Equal(3, h.Client.Created.Single().Requests.Count);

        var h2 = Build(new ClassificationOptions { Model = Model, FallbackModel = Fallback, MaxTitlesPerRun = 4 });
        await h2.Submit.ExecuteAsync(await NewRun(limit: 2), default);
        Assert.Equal(2, h2.Client.Created.Single().Requests.Count);
    }

    [Fact]
    public async Task Classify_count_is_how_many_more_to_send_whatever_is_already_classified()
    {
        var ids = new List<long>();
        for (var i = 1; i <= 6; i++) ids.Add(await AddTitle(i, i * 100));
        var done = await AddTitle(7, 50);
        await db.ExecAsync($"UPDATE catalog.title SET format_id = (SELECT min(format_id) FROM catalog.format) WHERE title_id = {done}");

        // Two more: the two most voted unclassified titles, however many are classified already.
        var h = Build();
        await h.Submit.ExecuteAsync(new ImportContext { RunId = (await NewRun()).RunId, ClassifyCount = 2 }, default);
        Assert.Equal([ids[5], ids[4]], h.Client.Created.Single().Requests.Select(r => r.TitleId));

        // The same command again sends two more: the two titles in the open batch are left out, the next two go.
        await h.Submit.ExecuteAsync(new ImportContext { RunId = (await NewRun()).RunId, ClassifyCount = 2 }, default);
        Assert.Equal([ids[3], ids[2]], h.Client.Created.Last().Requests.Select(r => r.TitleId));
    }

    [Fact]
    public async Task Excluded_country_titles_are_not_classified()
    {
        var us = await AddTitle(1, 900, country: "US");
        var kr = await AddTitle(2, 100, country: "KR");

        var h = Build();
        await h.Submit.ExecuteAsync(new ImportContext { RunId = (await NewRun()).RunId, ClassifyCount = 5, ClassifyExcludeCountry = "US" }, default);

        Assert.Equal([kr], h.Client.Created.Single().Requests.Select(r => r.TitleId));
        Assert.DoesNotContain(us, h.Client.Created.Single().Requests.Select(r => r.TitleId));
    }

    [Fact]
    public async Task Only_titles_of_the_chosen_kind_are_classified()
    {
        var movie = await AddTitle(1, 900);
        var series = await AddTitle(2, 100);
        await db.ExecAsync($"UPDATE catalog.title SET kind = 'tv', status = 'ended' WHERE title_id = {series}");

        var h = Build();
        await h.Submit.ExecuteAsync(new ImportContext { RunId = (await NewRun()).RunId, ClassifyCount = 5, Kind = Kind.Tv }, default);

        Assert.Equal([series], h.Client.Created.Single().Requests.Select(r => r.TitleId));
        Assert.DoesNotContain(movie, h.Client.Created.Single().Requests.Select(r => r.TitleId));
    }

    [Fact]
    public async Task Submit_does_not_resubmit_titles_in_an_open_batch()
    {
        await AddTitle(1, 300);
        await AddTitle(2, 200);
        var (h, _, _) = await SubmitOne();
        await AddTitle(3, 100);

        await h.Submit.ExecuteAsync(await NewRun(), default);

        Assert.Equal(2, h.Client.Created.Count);
        Assert.Single(h.Client.Created[1].Requests);
    }

    [Fact]
    public async Task Submit_skips_titles_that_failed_max_attempts_times()
    {
        var tired = await AddTitle(1, 900);
        var fresh = await AddTitle(2, 100);
        var failedOnce = await AddTitle(3, 500);
        await SeedFailures(tired, 3, refusal: false);
        await SeedFailures(failedOnce, 1, refusal: false);

        var h = Build(new ClassificationOptions { Model = Model, FallbackModel = Fallback, MaxAttempts = 3 });
        await h.Submit.ExecuteAsync(await NewRun(), default);

        Assert.Equal([failedOnce, fresh], h.Client.Created.Single().Requests.Select(r => r.TitleId));
    }

    [Fact]
    public async Task Submit_sends_a_title_whose_last_attempt_was_refused_to_the_fallback_model()
    {
        var refused = await AddTitle(1, 900);
        var normal = await AddTitle(2, 100);
        await SeedFailures(refused, 1, refusal: true);

        var h = Build();
        await h.Submit.ExecuteAsync(await NewRun(), default);

        Assert.Equal(2, h.Client.Created.Count);
        Assert.Equal(Model, h.Client.Created[0].Model);
        Assert.Equal([normal], h.Client.Created[0].Requests.Select(r => r.TitleId));
        Assert.Equal(Fallback, h.Client.Created[1].Model);
        Assert.Equal([refused], h.Client.Created[1].Requests.Select(r => r.TitleId));
    }

    private async Task SeedFailures(long titleId, int count, bool refusal)
    {
        var ctx = await NewRun();
        for (var i = 0; i < count; i++)
            ctx.ClassificationResults.Add(new ClassificationResult
            {
                TitleId = titleId, Status = ClassificationResult.Statuses.Failed, Model = Model,
                RefusalCategory = refusal ? "cyber" : null, Error = "failed",
            });
        await Build().Audit.SaveRunAsync(ctx, default);
    }

    // ---- collect ----

    [Fact]
    public async Task Collect_saves_a_successful_answer_and_leaves_the_tmdb_overview_alone()
    {
        var id = await AddTitle(1, 100);
        await db.ExecAsync($"""
            UPDATE catalog.title SET embedding = array_fill(0.1::real, ARRAY[1024])::vector::halfvec(1024), embedding_model = 'voyage-4@1024'
            WHERE title_id = {id}
            """);
        var (h, submitted, batchId) = await SubmitOne();
        h.Client.States[batchId] = BatchState.Ended;
        h.Client.Results[batchId] = [Done(id, Answer(vomit: true))];

        var ctx = await NewRun();
        await h.Collect.ExecuteAsync(ctx, default);

        Assert.Equal("TMDB text", await db.ScalarAsync<string>($"SELECT overview FROM catalog.title WHERE title_id = {id}"));
        Assert.Equal("A spoiler-free setup.", await db.ScalarAsync<string>($"SELECT search_overview FROM catalog.title WHERE title_id = {id}"));
        Assert.Equal("Two brothers, one love. Tense and tender.", await db.ScalarAsync<string>($"SELECT tagline FROM catalog.title WHERE title_id = {id}"));
        Assert.NotNull(await db.ScalarAsync<short?>($"SELECT format_id FROM catalog.title WHERE title_id = {id}"));
        Assert.Equal(["Seoul"], await db.ScalarAsync<string[]>($"SELECT about_places FROM catalog.title WHERE title_id = {id}"));
        Assert.Null(await db.ScalarAsync<string>($"SELECT embedding_model FROM catalog.title WHERE title_id = {id}"));
        Assert.Equal(0, await db.ScalarAsync<long>($"SELECT count(*) FROM catalog.title WHERE title_id = {id} AND embedding IS NOT NULL"));
        Assert.Equal(2, await Count("catalog.title_genre", id));
        Assert.Equal(2, await Count("catalog.title_tag", id));
        Assert.Equal(1, await Count("catalog.title_content_warning", id));
        Assert.Equal(1, await db.ScalarAsync<long>($"SELECT count(*) FROM catalog.title_tag WHERE title_id = {id} AND is_central"));

        Assert.Equal(1, ctx.Stats.Classified);
        var run = await ReadRun(ctx.RunId);
        var result = run.ClassificationResults.Single();
        Assert.Equal(ClassificationResult.Statuses.Succeeded, result.Status);
        Assert.Equal(batchId, result.BatchId);
        Assert.Equal(["heist chess"], result.MissingVocabulary);
        Assert.Equal("present", result.Warnings.Single(w => w.Slug == "vomit").Status);
        Assert.Equal(8, result.Warnings.Count);

        var origin = (await ReadRun(submitted.RunId)).ClassificationBatches.Single();
        Assert.Equal(ClassificationBatch.Statuses.Ended, origin.Status);
        Assert.NotNull(origin.EndedAt);
    }

    [Fact]
    public async Task Collect_keeps_a_blank_search_overview_null()
    {
        var id = await AddTitle(1, 100);
        var (h, _, batchId) = await SubmitOne();
        h.Client.States[batchId] = BatchState.Ended;
        h.Client.Results[batchId] = [Done(id, Answer(overview: "  "))];

        await h.Collect.ExecuteAsync(await NewRun(), default);

        Assert.Null(await db.ScalarAsync<string>($"SELECT search_overview FROM catalog.title WHERE title_id = {id}"));
        Assert.Equal("TMDB text", await db.ScalarAsync<string>($"SELECT overview FROM catalog.title WHERE title_id = {id}"));
    }

    [Fact]
    public async Task Collect_records_every_kind_of_failure_and_does_not_mark_the_title_classified()
    {
        var ids = new List<long>();
        for (var i = 1; i <= 8; i++) ids.Add(await AddTitle(i, 1000 - i));
        var (h, _, batchId) = await SubmitOne();
        h.Client.States[batchId] = BatchState.Ended;
        h.Client.Results[batchId] =
        [
            new(ids[0], BatchItemKind.Succeeded, "refusal", null, "cyber"),
            new(ids[1], BatchItemKind.Succeeded, "max_tokens", "{"),
            new(ids[2], BatchItemKind.Succeeded, "pause_turn"),
            new(ids[3], BatchItemKind.Errored, Error: "overloaded"),
            new(ids[4], BatchItemKind.Expired, Error: "expired"),
            new(ids[5], BatchItemKind.Canceled, Error: "canceled"),
            Done(ids[6], "not json"),
            Done(ids[7], Answer(format: "no_such_format")),
        ];

        var ctx = await NewRun();
        await h.Collect.ExecuteAsync(ctx, default);

        var results = (await ReadRun(ctx.RunId)).ClassificationResults;
        Assert.Equal(8, results.Count);
        Assert.All(results, r => Assert.Equal(ClassificationResult.Statuses.Failed, r.Status));
        Assert.Equal("cyber", results.Single(r => r.TitleId == ids[0]).RefusalCategory);
        Assert.Null(results.Single(r => r.TitleId == ids[1]).RefusalCategory);
        Assert.Contains("max_tokens", results.Single(r => r.TitleId == ids[1]).Error);
        Assert.Contains("pause_turn", results.Single(r => r.TitleId == ids[2]).Error);
        Assert.Equal(8, ctx.Stats.ClassificationFailed);
        Assert.Equal(1, ctx.Stats.ClassificationRefused);
        Assert.Equal(0, ctx.Stats.Classified);
        Assert.Equal(0, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.title WHERE format_id IS NOT NULL"));
    }

    [Fact]
    public async Task Collecting_the_same_batch_twice_changes_nothing()
    {
        var id = await AddTitle(1, 100);
        var (h, submitted, batchId) = await SubmitOne();
        h.Client.States[batchId] = BatchState.Ended;
        h.Client.Results[batchId] = [Done(id, Answer())];
        var first = await NewRun();
        await h.Collect.ExecuteAsync(first, default);

        // Pretend the first run died before the batch was marked ended.
        await db.ExecAsync($$"""
            UPDATE catalog.import_run SET classification_batches = jsonb_set(classification_batches, '{0,status}', '"open"')
            WHERE run_id = '{{submitted.RunId}}'
            """);
        var second = await NewRun();
        await h.Collect.ExecuteAsync(second, default);

        Assert.Equal(2, await Count("catalog.title_genre", id));
        Assert.Equal(2, await Count("catalog.title_tag", id));
        Assert.Equal(1, await db.ScalarAsync<long>($"SELECT count(*) FROM catalog.title WHERE title_id = {id} AND format_id IS NOT NULL"));
        Assert.Empty((await ReadRun(second.RunId)).ClassificationResults);
        Assert.Equal(0, second.Stats.Classified);
        Assert.Equal(ClassificationBatch.Statuses.Ended, (await ReadRun(submitted.RunId)).ClassificationBatches.Single().Status);
    }

    [Fact]
    public async Task Re_applying_an_answer_replaces_the_rows_instead_of_adding_to_them()
    {
        var id = await AddTitle(1, 100);
        var (h, _, batchId) = await SubmitOne();
        h.Client.States[batchId] = BatchState.Ended;
        h.Client.Results[batchId] = [Done(id, Answer(vomit: true))];
        await h.Collect.ExecuteAsync(await NewRun(), default);

        // A second answer for the same title (a re-classification) overwrites the first.
        await db.ExecAsync($"UPDATE catalog.title SET format_id = NULL WHERE title_id = {id}");
        var again = await NewRun();
        await h.Submit.ExecuteAsync(again, default);
        var second = h.Client.Created[1].Id;
        h.Client.States[second] = BatchState.Ended;
        h.Client.Results[second] = [Done(id, Answer(vomit: false))];
        await h.Collect.ExecuteAsync(await NewRun(), default);

        Assert.Equal(2, await Count("catalog.title_genre", id));
        Assert.Equal(0, await Count("catalog.title_content_warning", id));
    }

    [Fact]
    public async Task Collect_leaves_a_batch_that_is_still_processing_open()
    {
        await AddTitle(1, 100);
        var (h, submitted, _) = await SubmitOne();

        var ctx = await NewRun();
        await h.Collect.ExecuteAsync(ctx, default);

        Assert.Equal(0, h.Client.Reads);
        Assert.Empty(ctx.ClassificationResults);
        Assert.Equal(ClassificationBatch.Statuses.Open, (await ReadRun(submitted.RunId)).ClassificationBatches.Single().Status);
    }

    [Fact]
    public async Task Collect_records_a_failure_for_each_title_when_the_batch_no_longer_exists()
    {
        var a = await AddTitle(1, 200);
        var b = await AddTitle(2, 100);
        var (h, submitted, batchId) = await SubmitOne();
        h.Client.States.Remove(batchId);

        var ctx = await NewRun();
        await h.Collect.ExecuteAsync(ctx, default);

        Assert.Equal(new[] { a, b }.Order(), ctx.ClassificationResults.Select(r => r.TitleId).Order());
        Assert.All(ctx.ClassificationResults, r => Assert.Equal(ClassificationResult.Statuses.Failed, r.Status));
        Assert.Equal(ClassificationBatch.Statuses.Ended, (await ReadRun(submitted.RunId)).ClassificationBatches.Single().Status);
    }

    [Fact]
    public async Task Collect_pages_through_a_big_batch()
    {
        var ids = new List<long>();
        for (var i = 1; i <= 5; i++) ids.Add(await AddTitle(i, 100 + i));
        var h = Build(batchSize: 2);
        var submitted = await NewRun();
        await h.Submit.ExecuteAsync(submitted, default);
        var batchId = h.Client.Created.Single().Id;
        h.Client.States[batchId] = BatchState.Ended;
        h.Client.Results[batchId] = ids.Select(id => Done(id, Answer())).ToList();

        var ctx = await NewRun();
        await h.Collect.ExecuteAsync(ctx, default);

        Assert.Equal(5, ctx.Stats.Classified);
        Assert.Equal(5, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.title WHERE format_id IS NOT NULL"));
    }

    // ---- planner ----

    [Fact]
    public void Planner_splits_by_request_count_and_by_size_and_keeps_order()
    {
        var prompt = new ClassificationPrompt(new string('a', 100), new string('b', 100), TestVocabulary.Create(), "v");
        var requests = Enumerable.Range(1, 5).Select(i => new ClassificationRequest(i, "msg")).ToList();

        var byCount = ClassificationBatchPlanner.Split(requests, prompt, maxRequests: 2);
        Assert.Equal([2, 2, 1], byCount.Select(b => b.Count));

        // Each request is about 1,230 bytes: two fit in 2,500, three do not.
        var bySize = ClassificationBatchPlanner.Split(requests, prompt, maxBytes: 2_500);
        Assert.Equal([2, 2, 1], bySize.Select(b => b.Count));
        Assert.Equal([1L, 2, 3, 4, 5], bySize.SelectMany(b => b).Select(r => r.TitleId));

        // A single oversized request still gets a batch of its own.
        Assert.Equal(5, ClassificationBatchPlanner.Split(requests, prompt, maxBytes: 10).Count);
    }

    // ---- warning check (second pass, with web search) ----

    private static ClassificationOptions SearchOptions(int maxAttempts = 3) => new()
    {
        Model = Model, FallbackModel = Fallback, MaxAttempts = maxAttempts,
        WebSearch = new WebSearchOptions { Enabled = true },
    };

    private static string WarningAnswer(string slug, string status, string note = "A hanging in episode 3.", string source = "kids-in-mind.com") =>
        JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["content_warnings"] = new Dictionary<string, object> { [slug] = new { status, note, source } },
        });

    /// <summary>Classifies one title (its vomit warning answered, the other seven left unknown) and returns the harness.</summary>
    private async Task<(Harness H, long Id)> ClassifiedTitle(ClassificationOptions options, int number = 1)
    {
        var id = await AddTitle(number, 100);
        var h = Build(options);
        await h.Submit.ExecuteAsync(await NewRun(), default);
        var batch = h.Client.Created.Single().Id;
        h.Client.States[batch] = BatchState.Ended;
        h.Client.Results[batch] = [Done(id, Answer())];
        await h.Collect.ExecuteAsync(await NewRun(), default);
        return (h, id);
    }

    [Fact]
    public async Task Warning_check_does_nothing_when_search_is_off()
    {
        var (h, _) = await ClassifiedTitle(new ClassificationOptions { Model = Model, FallbackModel = Fallback });

        await h.Warnings.ExecuteAsync(await NewRun(), default);

        Assert.Single(h.Client.Created);
    }

    [Fact]
    public async Task Warning_check_asks_only_about_the_warnings_that_are_unknown()
    {
        var (h, id) = await ClassifiedTitle(SearchOptions());
        await AddTitle(2, 50); // not classified yet

        var ctx = await NewRun();
        await h.Warnings.ExecuteAsync(ctx, default);

        var (_, _, requests) = h.Client.Created.Last();
        var request = Assert.Single(requests);
        Assert.Equal(id, request.TitleId);
        Assert.Contains("Check only: ", request.UserMessage);
        Assert.Contains("self_harm_or_suicide", request.UserMessage);
        Assert.DoesNotContain("vomit", request.UserMessage); // pass 1 answered "absent"
        Assert.Equal(1, ctx.Stats.WarningChecksSubmitted);
        Assert.Equal(ClassificationBatch.Kinds.Warnings, ctx.ClassificationBatches.Single().Kind);
    }

    [Fact]
    public async Task Warning_check_collects_found_warnings_without_removing_any_and_is_not_asked_twice()
    {
        var (h, id) = await ClassifiedTitle(SearchOptions());
        await db.ExecAsync($"INSERT INTO catalog.title_content_warning (title_id, content_warning_id) SELECT {id}, content_warning_id FROM catalog.content_warning WHERE slug = 'vomit'");

        var submit = await NewRun();
        await h.Warnings.ExecuteAsync(submit, default);
        var batch = h.Client.Created.Last().Id;
        h.Client.States[batch] = BatchState.Ended;
        h.Client.Results[batch] = [Done(id, WarningAnswer("self_harm_or_suicide", "present"))];

        var collect = await NewRun();
        await h.Collect.ExecuteAsync(collect, default);

        Assert.Equal(2, await Count("catalog.title_content_warning", id));
        Assert.Equal(1, collect.Stats.WarningChecksCollected);
        Assert.Equal(1, collect.Stats.WarningsFound);
        Assert.Equal(0, collect.Stats.Classified);
        var result = Assert.Single((await ReadRun(collect.RunId)).ClassificationResults);
        Assert.Equal(ClassificationBatch.Kinds.Warnings, result.Kind);
        Assert.Equal("present", result.Warnings.Single(w => w.Slug == "self_harm_or_suicide").Status);

        // Collecting again changes nothing, and the title is not asked about again.
        await h.Collect.ExecuteAsync(await NewRun(), default);
        Assert.Equal(2, await Count("catalog.title_content_warning", id));
        var created = h.Client.Created.Count;
        await h.Warnings.ExecuteAsync(await NewRun(), default);
        Assert.Equal(created, h.Client.Created.Count);
    }

    [Fact]
    public async Task Warning_check_ignores_a_present_that_rests_on_the_models_own_knowledge()
    {
        var (h, id) = await ClassifiedTitle(SearchOptions());
        await h.Warnings.ExecuteAsync(await NewRun(), default);
        var batch = h.Client.Created.Last().Id;
        h.Client.States[batch] = BatchState.Ended;
        h.Client.Results[batch] = [Done(id, WarningAnswer("self_harm_or_suicide", "present", source: "own knowledge"))];

        await h.Collect.ExecuteAsync(await NewRun(), default);

        Assert.Equal(0, await Count("catalog.title_content_warning", id));
    }

    [Fact]
    public async Task A_failed_warning_check_does_not_use_up_the_titles_classification_attempts()
    {
        var (h, id) = await ClassifiedTitle(SearchOptions(maxAttempts: 1));
        await h.Warnings.ExecuteAsync(await NewRun(), default);
        var batch = h.Client.Created.Last().Id;
        h.Client.States[batch] = BatchState.Ended;
        h.Client.Results[batch] = [new BatchItem(id, BatchItemKind.Succeeded, "pause_turn")];

        var collect = await NewRun();
        await h.Collect.ExecuteAsync(collect, default);

        Assert.Equal(0, collect.Stats.ClassificationFailed);
        Assert.Empty(await h.Audit.FailureHistoryAsync(default));
        Assert.Single(await h.Audit.FailureHistoryAsync(ClassificationBatch.Kinds.Warnings, default));

        // At its own attempt limit, the title is left alone.
        var created = h.Client.Created.Count;
        await h.Warnings.ExecuteAsync(await NewRun(), default);
        Assert.Equal(created, h.Client.Created.Count);
    }
}
