using System.Text.Json;
using FlixFind.Data;
using FlixFind.Import.Pairings;
using FlixFind.Import.Pipeline;
using FlixFind.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace FlixFind.Import.Tests.Pairings;

[Collection(PostgresCollection.Name)]
public sealed class ImportCuratedPairingsStepTests(PostgresFixture db) : IAsyncLifetime, IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"pairings-{Guid.NewGuid():N}.json");

    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.curated_pairing");
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
        await InsertTitle(1, "Gossip Girl", "tv", 2007, "US");
        await InsertTitle(2, "Elite", "tv", 2018, "ES");
        await InsertTitle(3, "Amélie", "movie", 2001, "FR");
        await InsertTitle(4, "La La Land", "movie", 2016, "US");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => File.Delete(_path);

    private Task InsertTitle(int tmdbId, string name, string kind, int year, string country)
    {
        var sqlName = name.Replace("'", "''");
        var countries = "{" + country + "}";
        var status = kind == "movie" ? "released" : "ended";
        return db.ExecAsync(
            "INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language, origin_countries, status, release_date) " +
            $"VALUES ('{kind}', {tmdbId}, 'tt{tmdbId:D7}', '{sqlName}', '{sqlName}', 'en', '{countries}', '{status}', '{year}-06-01')");
    }

    private static PairingEntry Entry(string liked, int likedYear, string likedKind, string rec, int recYear, string recKind, string country, string reason = "A reason.") =>
        new(liked, likedYear, likedKind, rec, recYear, recKind, country, reason);

    private static readonly PairingEntry GossipToElite = Entry("Gossip Girl", 2007, "tv", "Elite", 2018, "tv", "ES", "Scheming teens in a posh school.");
    private static readonly PairingEntry LaLaToAmelie = Entry("La La Land", 2016, "movie", "amelie", 2001, "movie", "FR");

    private async Task<ImportContext> RunAsync(params PairingEntry[] entries)
    {
        await File.WriteAllTextAsync(_path, JsonSerializer.Serialize(entries, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        return await RunFileAsync();
    }

    private async Task<ImportContext> RunFileAsync()
    {
        var services = new ServiceCollection();
        services.AddSingleton(db.DataSource);
        services.AddDbContext<FlixFindDbContext>(o => o.UseFlixFindNpgsql(db.DataSource));
        using var provider = services.BuildServiceProvider();

        var ctx = new ImportContext { RunId = Guid.NewGuid() };
        var step = new ImportCuratedPairingsStep(
            provider.GetRequiredService<IServiceScopeFactory>(), new CuratedPairingsFile(_path), NullLogger<ImportCuratedPairingsStep>.Instance);
        await step.ExecuteAsync(ctx, default);
        return ctx;
    }

    private Task<long> Count(string where = "TRUE") => db.ScalarAsync<long>($"SELECT count(*) FROM catalog.curated_pairing WHERE {where}");

    [Fact]
    public async Task Adds_a_row_for_each_matched_pair_with_its_reason()
    {
        var ctx = await RunAsync(GossipToElite, LaLaToAmelie);

        Assert.Equal(2, ctx.Stats.PairingsAdded);
        Assert.Empty(ctx.Stats.PairingIssues);
        Assert.Equal(2, await Count("is_active"));
        Assert.Equal("Scheming teens in a posh school.", await db.ScalarAsync<string>(
            "SELECT p.reason FROM catalog.curated_pairing p JOIN catalog.title t ON t.title_id = p.liked_title_id WHERE t.display_title = 'Gossip Girl'"));
    }

    [Fact]
    public async Task Running_twice_changes_nothing()
    {
        await RunAsync(GossipToElite, LaLaToAmelie);
        var second = await RunAsync(GossipToElite, LaLaToAmelie);

        Assert.Equal(0, second.Stats.PairingsAdded + second.Stats.PairingsUpdated + second.Stats.PairingsDeactivated);
        Assert.Equal(2, await Count());
    }

    [Fact]
    public async Task An_edited_reason_updates_the_existing_row()
    {
        await RunAsync(GossipToElite);
        var ctx = await RunAsync(GossipToElite with { ReasonWhy = "A sharper reason." });

        Assert.Equal(1, ctx.Stats.PairingsUpdated);
        Assert.Equal(0, ctx.Stats.PairingsAdded);
        Assert.Equal(1, await Count());
        Assert.Equal("A sharper reason.", await db.ScalarAsync<string>("SELECT reason FROM catalog.curated_pairing"));
    }

    [Fact]
    public async Task A_pair_removed_from_the_file_is_deactivated_not_deleted_and_comes_back_when_re_added()
    {
        await RunAsync(GossipToElite, LaLaToAmelie);

        var removed = await RunAsync(GossipToElite);
        Assert.Equal(1, removed.Stats.PairingsDeactivated);
        Assert.Equal(2, await Count());
        Assert.Equal(1, await Count("is_active"));

        var restored = await RunAsync(GossipToElite, LaLaToAmelie);
        Assert.Equal(1, restored.Stats.PairingsUpdated);
        Assert.Equal(2, await Count("is_active"));
    }

    [Fact]
    public async Task Unmatched_lines_are_reported_and_skipped_without_stopping_the_others()
    {
        var ctx = await RunAsync(
            GossipToElite,
            Entry("Gossip Girl", 2007, "tv", "Not In The Catalog", 2020, "tv", "ES"),
            Entry("Gossip Girl", 2007, "tv", "Elite", 2018, "tv", "KR"),
            Entry("Gossip Girl", 1990, "tv", "Elite", 2018, "tv", "ES"));

        Assert.Equal(1, ctx.Stats.PairingsAdded);
        Assert.Equal(1, await Count());
        Assert.Equal(
            [PairingIssueKind.NotFound, PairingIssueKind.CountryMismatch, PairingIssueKind.NotFound],
            ctx.Stats.PairingIssues.Select(i => i.Kind));
        Assert.Contains("ES", ctx.Stats.PairingIssues[1].Detail);
        Assert.Contains("KR", ctx.Stats.PairingIssues[1].Detail);
    }

    [Fact]
    public async Task The_same_pair_twice_is_reported_as_a_duplicate()
    {
        var ctx = await RunAsync(GossipToElite, GossipToElite);

        Assert.Equal(1, await Count());
        Assert.Equal(PairingIssueKind.Duplicate, Assert.Single(ctx.Stats.PairingIssues).Kind);
    }

    [Fact]
    public async Task Invalid_lines_are_reported()
    {
        var ctx = await RunAsync(
            Entry("Gossip Girl", 2007, "series", "Elite", 2018, "tv", "ES"),
            Entry("", 2007, "tv", "Elite", 2018, "tv", "ES"),
            Entry("Gossip Girl", 2007, "tv", "Elite", 2018, "tv", "Spain"));

        Assert.Equal(0, await Count());
        Assert.All(ctx.Stats.PairingIssues, i => Assert.Equal(PairingIssueKind.Invalid, i.Kind));
        Assert.Equal(3, ctx.Stats.PairingIssues.Count);
    }

    [Fact]
    public async Task A_title_that_leaves_the_catalog_deactivates_its_pairing()
    {
        await RunAsync(GossipToElite);
        await db.ExecAsync("UPDATE catalog.title SET is_active = false WHERE display_title = 'Elite'");

        var ctx = await RunAsync(GossipToElite);

        Assert.Equal(1, ctx.Stats.PairingsDeactivated);
        Assert.Equal(PairingIssueKind.NotFound, Assert.Single(ctx.Stats.PairingIssues).Kind);
        Assert.Equal(0, await Count("is_active"));
    }

    [Fact]
    public async Task The_summary_lists_every_issue()
    {
        var ctx = await RunAsync(Entry("Gossip Girl", 2007, "tv", "Not In The Catalog", 2020, "tv", "ES"));

        var summary = ctx.Stats.Describe();

        Assert.Contains("1 lines not imported", summary);
        Assert.Contains("Not In The Catalog", summary);
    }

    [Fact]
    public async Task A_malformed_file_fails_loudly()
    {
        await File.WriteAllTextAsync(_path, "{ not json");

        await Assert.ThrowsAsync<InvalidOperationException>(RunFileAsync);
    }

    [Fact]
    public async Task A_missing_file_fails_loudly()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(RunFileAsync);
    }
}
