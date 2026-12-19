using FlixFind.Tests.Shared;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import;
using FlixFind.Import.Imdb;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class ImportRunTests(PostgresFixture db) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("DELETE FROM catalog.import_run");
        foreach (var table in new[] { "staging.title_basics", "staging.title_ratings", "staging.title_episode" })
            await db.ExecAsync($"DROP TABLE IF EXISTS {table}");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Serves a tiny file per dataset, with an ETag the test can change.</summary>
    private sealed class FakeDownloader : IDatasetDownloader
    {
        public Dictionary<string, string?> Etags { get; } = new()
        {
            ["title.basics.tsv.gz"] = "\"basics-1\"",
            ["title.ratings.tsv.gz"] = "\"ratings-1\"",
            ["title.episode.tsv.gz"] = "\"episode-1\"",
        };

        public List<string> Opened { get; } = [];

        public Task<string?> GetEtagAsync(StagingDataset ds, CancellationToken ct) => Task.FromResult(Etags[ds.FileName]);

        public Task<Stream> OpenAsync(StagingDataset ds, CancellationToken ct)
        {
            Opened.Add(ds.FileName);
            var header = string.Join("\t", ds.Columns);
            var row = string.Join("\t", ds.Columns.Select((_, i) => i == 0 ? "tt0000001" : "1"));
            return Task.FromResult<Stream>(ImportTestSupport.Gzip(ImportTestSupport.Tsv(header, row)));
        }
    }

    private sealed class ThrowingStep(string message) : IImportStep
    {
        public string Name => "Throws";
        public Task ExecuteAsync(ImportContext ctx, CancellationToken ct) => throw new InvalidOperationException(message);
    }

    private sealed class CountingStep : IImportStep
    {
        public string Name => "Counts";

        public Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
        {
            ctx.Stats.Matched = 7;
            ctx.Stats.NotFound = 2;
            ctx.Stats.Errors = 1;
            ctx.Stats.Inserted = 5;
            return Task.CompletedTask;
        }
    }

    private ImportOrchestrator Build(FakeDownloader downloader, params IImportStep[] extraSteps)
    {
        var services = new ServiceCollection();
        services.AddDbContext<FlixFindDbContext>(o => o.UseFlixFindNpgsql(db.DataSource));
        var scopes = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();

        var download = new DownloadAndStageStep(
            ImportTestSupport.CreateDatasets(), downloader, db.CreateLoader(), scopes, TimeProvider.System,
            NullLogger<DownloadAndStageStep>.Instance);
        return new ImportOrchestrator(
            [download, .. extraSteps], scopes, Options.Create(new CatalogImportOptions { MinVotes = 250 }),
            NullLogger<ImportOrchestrator>.Instance, TimeProvider.System);
    }

    private static ImportContext NewRun(int? limit = null, bool force = false) =>
        new() { RunId = Guid.NewGuid(), MatchCount = limit, ForceDownload = force };

    private async Task<ImportRun> ReadRunAsync(Guid runId)
    {
        await using var ctx = new FlixFindDbContext(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);
        return await ctx.ImportRuns.AsNoTracking().SingleAsync(r => r.RunId == runId);
    }

    [Fact]
    public async Task First_run_loads_every_file_and_records_the_etags()
    {
        var downloader = new FakeDownloader();
        var run = NewRun(limit: 100);

        await Build(downloader).RunAsync(run, default);

        Assert.Equal(3, downloader.Opened.Count);
        var saved = await ReadRunAsync(run.RunId);
        Assert.Equal(ImportRun.Statuses.Succeeded, saved.Status);
        Assert.Equal(100, saved.RowLimit);
        Assert.Equal(250, saved.MinVotes);
        Assert.NotNull(saved.FinishedAt);
        Assert.Equal(3, saved.Files.Count);
        Assert.All(saved.Files, f => Assert.Equal(ImportRunFile.Actions.Loaded, f.Action));
        var ratings = saved.Files.Single(f => f.File == "title.ratings.tsv.gz");
        Assert.Equal("\"ratings-1\"", ratings.Etag);
        Assert.Equal(1, ratings.Rows);
    }

    [Fact]
    public async Task Unchanged_files_are_skipped_on_the_next_run()
    {
        var downloader = new FakeDownloader();
        await Build(downloader).RunAsync(NewRun(), default);
        downloader.Opened.Clear();
        var second = NewRun();

        await Build(downloader).RunAsync(second, default);

        Assert.Empty(downloader.Opened);
        var saved = await ReadRunAsync(second.RunId);
        Assert.All(saved.Files, f => Assert.Equal(ImportRunFile.Actions.Skipped, f.Action));
        Assert.Equal(3, saved.Files.Count);
        Assert.Equal(1L, await db.ScalarAsync<long>("SELECT count(*) FROM staging.title_ratings"));
        Assert.Equal(3, second.Stats.StagedSkipped.Count);
    }

    [Fact]
    public async Task Only_the_file_whose_etag_changed_is_loaded_again()
    {
        var downloader = new FakeDownloader();
        await Build(downloader).RunAsync(NewRun(), default);
        downloader.Opened.Clear();
        downloader.Etags["title.ratings.tsv.gz"] = "\"ratings-2\"";
        var second = NewRun();

        await Build(downloader).RunAsync(second, default);

        Assert.Equal(["title.ratings.tsv.gz"], downloader.Opened);
        var saved = await ReadRunAsync(second.RunId);
        Assert.Equal(ImportRunFile.Actions.Loaded, saved.Files.Single(f => f.File == "title.ratings.tsv.gz").Action);
        Assert.Equal("\"ratings-2\"", saved.Files.Single(f => f.File == "title.ratings.tsv.gz").Etag);
        Assert.Equal(2, saved.Files.Count(f => f.Action == ImportRunFile.Actions.Skipped));

        // The new etag is what the run after that compares against.
        downloader.Opened.Clear();
        await Build(downloader).RunAsync(NewRun(), default);
        Assert.Empty(downloader.Opened);
    }

    [Fact]
    public async Task A_staging_table_that_was_emptied_is_loaded_again_even_with_the_same_etag()
    {
        var downloader = new FakeDownloader();
        await Build(downloader).RunAsync(NewRun(), default);
        downloader.Opened.Clear();
        await db.ExecAsync("TRUNCATE staging.title_ratings");

        await Build(downloader).RunAsync(NewRun(), default);

        Assert.Equal(["title.ratings.tsv.gz"], downloader.Opened);
        Assert.Equal(1L, await db.ScalarAsync<long>("SELECT count(*) FROM staging.title_ratings"));
    }

    [Fact]
    public async Task Force_download_loads_everything_again()
    {
        var downloader = new FakeDownloader();
        await Build(downloader).RunAsync(NewRun(), default);
        downloader.Opened.Clear();

        await Build(downloader).RunAsync(NewRun(force: true), default);

        Assert.Equal(3, downloader.Opened.Count);
    }

    [Fact]
    public async Task A_file_with_no_etag_is_always_loaded()
    {
        var downloader = new FakeDownloader();
        downloader.Etags["title.episode.tsv.gz"] = null;
        await Build(downloader).RunAsync(NewRun(), default);
        downloader.Opened.Clear();

        await Build(downloader).RunAsync(NewRun(), default);

        Assert.Equal(["title.episode.tsv.gz"], downloader.Opened);
    }

    [Fact]
    public async Task A_run_records_its_counters()
    {
        var run = NewRun();

        await Build(new FakeDownloader(), new CountingStep()).RunAsync(run, default);

        var saved = await ReadRunAsync(run.RunId);
        Assert.Equal((7, 2, 1, 5), (saved.Matched, saved.NotFound, saved.Errors, saved.Inserted));
    }

    private sealed class ClassificationStep(DateTimeOffset endedAt) : IImportStep
    {
        public string Name => "Classifies";

        public Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
        {
            ctx.ClassificationBatches.Add(new ClassificationBatch
            {
                ExternalId = "msgbatch_open",
                Model = "claude-sonnet-5-5",
                TitleIds = [11, 12, 13],
                Status = ClassificationBatch.Statuses.Open,
            });
            ctx.ClassificationBatches.Add(new ClassificationBatch
            {
                ExternalId = "msgbatch_ended",
                Model = "claude-sonnet-5-5",
                TitleIds = [21],
                Status = ClassificationBatch.Statuses.Ended,
                EndedAt = endedAt,
            });
            ctx.ClassificationResults.Add(new ClassificationResult
            {
                TitleId = 21,
                Status = ClassificationResult.Statuses.Succeeded,
                Model = "claude-sonnet-5-5",
                MissingVocabulary = ["heist crews", "k-pop idols"],
                Uncertain = ["ending: chose sad over bittersweet"],
            });
            ctx.ClassificationResults.Add(new ClassificationResult
            {
                TitleId = 22,
                Status = ClassificationResult.Statuses.Failed,
                Model = "claude-sonnet-5-5",
                Error = "Model refused.",
                RefusalCategory = "cyber",
            });
            ctx.Stats.Classified = 1;
            ctx.Stats.ClassificationFailed = 1;
            ctx.Stats.Embedded = 1;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task A_run_records_its_classification_batches_results_and_counters()
    {
        var endedAt = new DateTimeOffset(2026, 12, 17, 1, 2, 3, TimeSpan.Zero);
        var run = NewRun();

        await Build(new FakeDownloader(), new ClassificationStep(endedAt)).RunAsync(run, default);

        var saved = await ReadRunAsync(run.RunId);
        Assert.Equal((1, 1, 1), (saved.Classified, saved.ClassificationFailed, saved.Embedded));

        Assert.Equal(2, saved.ClassificationBatches.Count);
        var open = saved.ClassificationBatches.Single(b => b.ExternalId == "msgbatch_open");
        Assert.Equal("claude-sonnet-5-5", open.Model);
        Assert.Equal([11L, 12L, 13L], open.TitleIds);
        Assert.Equal(ClassificationBatch.Statuses.Open, open.Status);
        Assert.Null(open.EndedAt);
        var ended = saved.ClassificationBatches.Single(b => b.ExternalId == "msgbatch_ended");
        Assert.Equal(ClassificationBatch.Statuses.Ended, ended.Status);
        Assert.Equal(endedAt, ended.EndedAt);

        Assert.Equal(2, saved.ClassificationResults.Count);
        var ok = saved.ClassificationResults.Single(r => r.TitleId == 21);
        Assert.Equal(ClassificationResult.Statuses.Succeeded, ok.Status);
        Assert.Equal(["heist crews", "k-pop idols"], ok.MissingVocabulary);
        Assert.Equal(["ending: chose sad over bittersweet"], ok.Uncertain);
        Assert.Null(ok.Error);
        var failed = saved.ClassificationResults.Single(r => r.TitleId == 22);
        Assert.Equal(ClassificationResult.Statuses.Failed, failed.Status);
        Assert.Equal("Model refused.", failed.Error);
        Assert.Equal("cyber", failed.RefusalCategory);
        Assert.Empty(failed.MissingVocabulary);
    }

    [Fact]
    public async Task A_run_with_no_classification_has_empty_lists_and_zero_counters()
    {
        var run = NewRun();

        await Build(new FakeDownloader()).RunAsync(run, default);

        var saved = await ReadRunAsync(run.RunId);
        Assert.Empty(saved.ClassificationBatches);
        Assert.Empty(saved.ClassificationResults);
        Assert.Equal((0, 0, 0), (saved.Classified, saved.ClassificationFailed, saved.Embedded));
    }

    [Fact]
    public async Task A_failed_run_records_the_error_and_its_files_still_count_for_the_next_run()
    {
        var downloader = new FakeDownloader();
        var failing = NewRun();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Build(downloader, new ThrowingStep("TMDB is down")).RunAsync(failing, default));

        Assert.Equal("TMDB is down", ex.Message);
        var saved = await ReadRunAsync(failing.RunId);
        Assert.Equal(ImportRun.Statuses.Failed, saved.Status);
        Assert.Equal("TMDB is down", saved.ErrorMessage);
        Assert.NotNull(saved.FinishedAt);
        Assert.Equal(3, saved.Files.Count);

        // The files were staged before the failure, so a retry doesn't download them again.
        downloader.Opened.Clear();
        await Build(downloader).RunAsync(NewRun(), default);
        Assert.Empty(downloader.Opened);
    }

    [Fact]
    public async Task A_cancelled_run_is_recorded_as_cancelled()
    {
        using var cts = new CancellationTokenSource();
        var run = NewRun();
        var orchestrator = Build(new FakeDownloader(), new CancellingStep(cts));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => orchestrator.RunAsync(run, cts.Token));

        var saved = await ReadRunAsync(run.RunId);
        Assert.Equal(ImportRun.Statuses.Failed, saved.Status);
        Assert.Equal("Cancelled.", saved.ErrorMessage);
    }

    private sealed class CancellingStep(CancellationTokenSource cts) : IImportStep
    {
        public string Name => "Cancels";

        public Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
        {
            cts.Cancel();
            ct.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
    }
}
