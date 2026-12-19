using FlixFind.Ai.Embedding;
using FlixFind.Data;
using FlixFind.Import.Embedding;
using FlixFind.Import.Pipeline;
using FlixFind.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tests.Embedding;

/// <summary>The embed step against a real database and a fake Voyage.</summary>
[Collection(PostgresCollection.Name)]
public sealed class EmbedTitlesStepTests(PostgresFixture db) : IAsyncLifetime
{
    private const string Model = "voyage-4@1024";

    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private sealed class FakeEmbeddings(bool fail = false) : IEmbeddingClient
    {
        public List<IReadOnlyList<string>> Calls { get; } = [];

        public Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> inputs, EmbeddingInputType type, CancellationToken ct)
        {
            Calls.Add(inputs);
            if (fail) throw new HttpRequestException("Response status code does not indicate success: 429 (Too Many Requests).");
            IReadOnlyList<float[]> vectors = inputs.Select(_ => Enumerable.Repeat(0.5f, 1024).ToArray()).ToList();
            return Task.FromResult(vectors);
        }
    }

    private EmbedTitlesStep Build(FakeEmbeddings client, VoyageOptions? options = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<FlixFindDbContext>(o => o.UseFlixFindNpgsql(db.DataSource));
        services.AddSingleton<IEmbeddingClient>(client);
        var scopes = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        return new EmbedTitlesStep(scopes, Options.Create(options ?? new VoyageOptions { ApiKey = "k" }), TimeProvider.System,
            NullLogger<EmbedTitlesStep>.Instance);
    }

    private static ImportContext Run(int? limit = null) => new() { RunId = Guid.NewGuid(), EmbedCount = limit };

    private async Task<long> AddTitle(int number, string? overview = "A spoiler-free setup.", int votes = 1000, bool active = true)
    {
        await db.ExecAsync($"""
            INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language,
                                       origin_countries, status, imdb_votes, is_active, search_overview)
            VALUES ('movie', {number}, 'tt{number}', 'Title {number}', 'Title {number}', 'en', ARRAY['US'], 'released',
                    {votes}, {active.ToString().ToLowerInvariant()}, {(overview is null ? "NULL" : $"'{overview}'")})
            """);
        return await db.ScalarAsync<long>($"SELECT title_id FROM catalog.title WHERE imdb_id = 'tt{number}'");
    }

    private Task<long> EmbeddedCount() =>
        db.ScalarAsync<long>($"SELECT count(*) FROM catalog.title WHERE embedding IS NOT NULL AND embedding_model = '{Model}'");

    [Fact]
    public async Task Embeds_only_active_titles_that_have_a_search_overview()
    {
        var good = await AddTitle(1);
        await AddTitle(2, overview: null);
        await AddTitle(3, active: false);
        var client = new FakeEmbeddings();
        var ctx = Run();

        await Build(client).ExecuteAsync(ctx, default);

        Assert.Equal(1, await EmbeddedCount());
        Assert.Equal(1, await db.ScalarAsync<long>($"SELECT count(*) FROM catalog.title WHERE title_id = {good} AND embedding IS NOT NULL"));
        Assert.Equal(1, ctx.Stats.Embedded);
    }

    [Fact]
    public async Task Embeds_in_batches_most_voted_first_and_stops_at_the_cap()
    {
        for (var i = 1; i <= 5; i++) await AddTitle(i, votes: i * 10);
        var client = new FakeEmbeddings();

        await Build(client, new VoyageOptions { ApiKey = "k", BatchSize = 2, MaxTitlesPerRun = 3 }).ExecuteAsync(Run(), default);

        Assert.Equal([2, 1], client.Calls.Select(c => c.Count));
        Assert.Equal(3, await EmbeddedCount());
        // The three with the most votes (tt5, tt4, tt3) are the ones that got embedded.
        Assert.Equal(0, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.title WHERE imdb_id IN ('tt1','tt2') AND embedding IS NOT NULL"));
    }

    [Fact]
    public async Task The_embed_count_caps_the_step()
    {
        for (var i = 1; i <= 3; i++) await AddTitle(i);

        await Build(new FakeEmbeddings()).ExecuteAsync(Run(limit: 2), default);

        Assert.Equal(2, await EmbeddedCount());
    }

    [Fact]
    public async Task A_second_run_does_nothing_when_everything_is_embedded()
    {
        await AddTitle(1);
        var client = new FakeEmbeddings();
        var step = Build(client);

        await step.ExecuteAsync(Run(), default);
        await step.ExecuteAsync(Run(), default);

        Assert.Single(client.Calls);
    }

    [Fact]
    public async Task A_title_embedded_by_another_model_is_embedded_again()
    {
        var id = await AddTitle(1);
        await db.ExecAsync($"UPDATE catalog.title SET embedding = array_fill(0.1::real, ARRAY[1024])::vector::halfvec(1024), embedding_model = 'voyage-3@1024' WHERE title_id = {id}");

        await Build(new FakeEmbeddings()).ExecuteAsync(Run(), default);

        Assert.Equal(Model, await db.ScalarAsync<string>($"SELECT embedding_model FROM catalog.title WHERE title_id = {id}"));
    }

    [Fact]
    public async Task A_failed_batch_stops_the_step_and_leaves_the_titles_for_next_time()
    {
        await AddTitle(1);
        var client = new FakeEmbeddings(fail: true);
        var ctx = Run();

        await Build(client).ExecuteAsync(ctx, default);

        Assert.Single(client.Calls);
        Assert.Equal(0, await EmbeddedCount());
        Assert.Equal(0, ctx.Stats.Embedded);
    }
}
