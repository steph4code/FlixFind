using System.Web;
using FlixFind.Import.Pipeline;
using FlixFind.Import.Tests.Tmdb;
using FlixFind.Import.Tmdb;
using FlixFind.Tests.Shared;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class RefreshStreamingAvailabilityStepTests(PostgresFixture db) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("DELETE FROM catalog.country");
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('GB', 'United Kingdom'), ('US', 'United States')");
        await db.ExecAsync("UPDATE avail.streaming_service SET country_codes = '{}', logo_path = NULL");
    }

    public async Task DisposeAsync()
    {
        await db.ExecAsync("UPDATE avail.streaming_service SET country_codes = '{}', logo_path = NULL");
        await db.ExecAsync("DELETE FROM catalog.country");
    }

    /// <summary>Answers /watch/providers/{kind}?watch_region=XX from a table of (kind, region) to JSON.</summary>
    private static TmdbTestHost TmdbWith(Dictionary<(string Kind, string Region), string> lists) =>
        new(new FakeTmdbHandler(req =>
        {
            var kind = req.RequestUri!.AbsolutePath.Split('/')[^1];
            var region = HttpUtility.ParseQueryString(req.RequestUri.Query)["watch_region"]!;
            return FakeTmdbHandler.Json(lists.GetValueOrDefault((kind, region), """{"results":[]}"""));
        }));

    // Provider 8 and 1796 are both Netflix; 15 is Hulu; 4242 is not one of ours.
    private static readonly Dictionary<(string, string), string> Lists = new()
    {
        [("movie", "GB")] = """{"results":[{"provider_id":8,"provider_name":"Netflix","logo_path":"/n.jpg"},{"provider_id":4242,"provider_name":"Other","logo_path":"/o.jpg"}]}""",
        [("tv", "GB")] = """{"results":[{"provider_id":1796,"provider_name":"Netflix basic with Ads","logo_path":"/nb.jpg"}]}""",
        [("movie", "US")] = """{"results":[{"provider_id":8,"provider_name":"Netflix","logo_path":"/n.jpg"},{"provider_id":15,"provider_name":"Hulu","logo_path":"/h.jpg"}]}""",
    };

    [Fact]
    public async Task Records_where_each_service_streams_across_all_its_provider_ids()
    {
        using var tmdb = TmdbWith(Lists);
        var ctx = new ImportContext { RunId = Guid.NewGuid() };

        await new RefreshStreamingAvailabilityStep(tmdb.Client, db.DataSource).ExecuteAsync(ctx, default);

        Assert.Equal(17, ctx.Stats.ServicesRefreshed);
        Assert.Equal("{GB,US}", await db.ScalarAsync<string>("SELECT country_codes::text FROM avail.streaming_service WHERE slug = 'netflix'"));
        Assert.Equal("{US}", await db.ScalarAsync<string>("SELECT country_codes::text FROM avail.streaming_service WHERE slug = 'hulu'"));
        Assert.Equal("{}", await db.ScalarAsync<string>("SELECT country_codes::text FROM avail.streaming_service WHERE slug = 'mubi'"));
        Assert.Equal("/h.jpg", await db.ScalarAsync<string>("SELECT logo_path FROM avail.streaming_service WHERE slug = 'hulu'"));
    }

    [Fact]
    public async Task Running_twice_changes_nothing()
    {
        using var tmdb = TmdbWith(Lists);
        var step = new RefreshStreamingAvailabilityStep(tmdb.Client, db.DataSource);

        await step.ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default);
        await step.ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default);

        Assert.Equal("{GB,US}", await db.ScalarAsync<string>("SELECT country_codes::text FROM avail.streaming_service WHERE slug = 'netflix'"));
    }

    [Fact]
    public async Task Refuses_an_answer_that_lists_none_of_our_services_and_keeps_what_is_there()
    {
        await db.ExecAsync("UPDATE avail.streaming_service SET country_codes = '{GB}' WHERE slug = 'netflix'");
        using var tmdb = TmdbWith([]);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new RefreshStreamingAvailabilityStep(tmdb.Client, db.DataSource).ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default));

        Assert.Equal("{GB}", await db.ScalarAsync<string>("SELECT country_codes::text FROM avail.streaming_service WHERE slug = 'netflix'"));
    }

    [Fact]
    public async Task Refuses_to_run_without_countries()
    {
        await db.ExecAsync("DELETE FROM catalog.country");
        using var tmdb = TmdbWith(Lists);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new RefreshStreamingAvailabilityStep(tmdb.Client, db.DataSource).ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default));
    }
}
