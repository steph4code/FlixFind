using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Matching;
using FlixFind.Import.Pipeline;
using FlixFind.Import.Tests.Tmdb;
using FlixFind.Import.Tmdb;
using FlixFind.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class EnrichTitlesStepTests(PostgresFixture db) : IAsyncLifetime
{
    private const string Embedded = "embedding = array_fill(0.1::real, ARRAY[1024])::halfvec, embedding_model = 'voyage-4@1024'";

    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("DELETE FROM catalog.person");
        await db.ExecAsync("DELETE FROM catalog.country");
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('US', 'United States'), ('GB', 'United Kingdom')");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
    }

    public async Task DisposeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("DELETE FROM catalog.person");
        await db.ExecAsync("DELETE FROM catalog.country");
    }

    private Task AddTitle(int tmdbId, string extra = "") => db.ExecAsync($"""
        INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language, origin_countries, status)
        VALUES ('movie', {tmdbId}, 'tt{tmdbId}', 'Title {tmdbId}', 'Title {tmdbId}', 'en', ARRAY['US'], 'released');
        {(extra == "" ? "" : $"UPDATE catalog.title SET {extra} WHERE tmdb_id = {tmdbId};")}
        """);

    private EnrichTitlesStep Step(TmdbTestHost tmdb, int refreshDays = 7)
    {
        var services = new ServiceCollection();
        services.AddDbContext<FlixFindDbContext>(o => o.UseFlixFindNpgsql(db.DataSource));
        var scopes = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        return new EnrichTitlesStep(
            tmdb.Client, scopes, new TitleEnrichmentWriter(TimeProvider.System),
            Options.Create(new CatalogImportOptions { EnrichRefreshDays = refreshDays, BatchSize = 2, MaxConcurrency = 2 }),
            TimeProvider.System, NullLogger<EnrichTitlesStep>.Instance);
    }

    private static string Movie(int id, string watch = "{}", string cast = "[]", string crew = "[]") =>
        "{\"id\":" + id + ",\"credits\":{\"cast\":" + cast + ",\"crew\":" + crew + "},\"watch/providers\":{\"results\":" + watch + "}}";

    private static TmdbTestHost Tmdb(Dictionary<string, string> movies) =>
        new(FakeTmdbHandler.Routes(movies.ToDictionary(m => $"/3/movie/{m.Key}", m => m.Value)));

    [Fact]
    public async Task Saves_streaming_and_credits_for_an_embedded_title_and_stamps_it()
    {
        await AddTitle(1, Embedded);
        using var tmdb = Tmdb(new()
        {
            ["1"] = Movie(1,
                // Netflix (8) streams in US and GB; 4242 is not ours; Fandango (7) rents in US; Netflix rent does not count.
                watch: """{"US":{"flatrate":[{"provider_id":8},{"provider_id":4242}],"rent":[{"provider_id":7},{"provider_id":8}]},"GB":{"flatrate":[{"provider_id":8}]},"FR":{"flatrate":[{"provider_id":8}]}}""",
                cast: "[" + string.Join(",", Enumerable.Range(0, 12).Select(i =>
                    $"{{\"id\":{100 + i},\"name\":\"Actor {i}\",\"known_for_department\":\"Acting\",\"character\":\"Role {i}\",\"order\":{i}}}")) + "]",
                crew: """[{"id":1,"name":"Dir","job":"Director","known_for_department":"Directing"}]"""),
        });
        var ctx = new ImportContext { RunId = Guid.NewGuid() };

        await Step(tmdb).ExecuteAsync(ctx, default);

        Assert.Equal(1, ctx.Stats.Enriched);
        Assert.Equal(
            "GB:netflix,US:fandango-at-home,US:netflix",
            string.Join(",", await Strings("""
                SELECT p.country || ':' || s.slug FROM avail.title_provider p JOIN avail.streaming_service s USING (service_id)
                ORDER BY 1
                """)));
        Assert.Equal(10, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.title_credit WHERE role = 'cast'"));
        Assert.Equal(1, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.title_credit WHERE role = 'director'"));
        Assert.Equal(11, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.person"));
        Assert.NotNull(await db.ScalarAsync<DateTime?>("SELECT tmdb_enriched_at FROM catalog.title WHERE tmdb_id = 1"));
    }

    [Fact]
    public async Task Leaves_alone_titles_without_an_embedding_and_titles_fetched_recently()
    {
        await AddTitle(1); // not embedded
        await AddTitle(2, Embedded + ", tmdb_enriched_at = now()"); // fresh
        using var tmdb = Tmdb([]);

        await Step(tmdb).ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default);

        Assert.Equal(0, tmdb.Handler.Requests);
    }

    [Fact]
    public async Task A_stale_title_is_fetched_again_and_loses_what_tmdb_dropped_but_keeps_first_seen()
    {
        await AddTitle(1, Embedded + ", tmdb_enriched_at = now() - interval '30 days'");
        await db.ExecAsync("""
            INSERT INTO avail.title_provider (title_id, country, service_id, first_seen)
            SELECT t.title_id, 'US', (SELECT service_id FROM avail.streaming_service WHERE slug = 'netflix'), DATE '2020-01-01' FROM catalog.title t;
            INSERT INTO avail.title_provider (title_id, country, service_id, first_seen)
            SELECT t.title_id, 'GB', (SELECT service_id FROM avail.streaming_service WHERE slug = 'netflix'), DATE '2020-01-01' FROM catalog.title t;
            """);
        using var tmdb = Tmdb(new() { ["1"] = Movie(1, watch: """{"US":{"flatrate":[{"provider_id":8}]}}""") });

        await Step(tmdb).ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default);

        Assert.Equal(1, await db.ScalarAsync<long>("SELECT count(*) FROM avail.title_provider"));
        Assert.Equal(new DateOnly(2020, 1, 1), await db.ScalarAsync<DateOnly>("SELECT first_seen FROM avail.title_provider WHERE country = 'US'"));
    }

    [Fact]
    public async Task A_title_tmdb_cannot_return_is_counted_and_left_for_the_next_run()
    {
        await AddTitle(1, Embedded);
        await AddTitle(2, Embedded);
        using var tmdb = Tmdb(new() { ["2"] = Movie(2, watch: """{"US":{"flatrate":[{"provider_id":8}]}}""") }); // 1 is a 404
        var ctx = new ImportContext { RunId = Guid.NewGuid() };

        await Step(tmdb).ExecuteAsync(ctx, default);

        Assert.Equal(1, ctx.Stats.Enriched);
        Assert.Equal(1, ctx.Stats.EnrichFailed);
        Assert.Null(await db.ScalarAsync<DateTime?>("SELECT tmdb_enriched_at FROM catalog.title WHERE tmdb_id = 1"));
        Assert.NotNull(await db.ScalarAsync<DateTime?>("SELECT tmdb_enriched_at FROM catalog.title WHERE tmdb_id = 2"));
    }

    [Fact]
    public async Task The_count_limits_how_many_titles_are_fetched()
    {
        await AddTitle(1, Embedded);
        await AddTitle(2, Embedded);
        await AddTitle(3, Embedded);
        using var tmdb = Tmdb(new() { ["1"] = Movie(1), ["2"] = Movie(2), ["3"] = Movie(3) });

        await Step(tmdb).ExecuteAsync(new ImportContext { RunId = Guid.NewGuid(), EnrichCount = 2 }, default);

        Assert.Equal(2, tmdb.Handler.Requests);
    }

    [Fact]
    public async Task A_title_saved_by_the_match_step_gets_its_credits_and_streaming_in_the_same_save()
    {
        var services = new ServiceCollection();
        services.AddDbContext<FlixFindDbContext>(o => o.UseFlixFindNpgsql(db.DataSource));
        var scopes = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var writer = new TitlePageWriter(scopes, db.DataSource, TimeProvider.System, new TitleEnrichmentWriter(TimeProvider.System), NullLogger<TitlePageWriter>.Instance);
        var title = new Title
        {
            Kind = Kind.Movie, TmdbId = 5, ImdbId = "tt5", DisplayTitle = "Five", OriginalTitle = "Five",
            OriginalLanguage = "en", OriginCountries = ["US"], Status = Title.Statuses.Released,
        };
        var enrichment = new Dictionary<(Kind, int), TitleEnrichment>
        {
            [(Kind.Movie, 5)] = new(
                [new CreditEntry(7, "Lead", "Acting", null, TitleCredit.Roles.Cast, "Hero", 0)],
                [new ProviderListing("US", 8, ProviderOffer.Stream)]),
        };

        await writer.SavePageAsync([title], [], default, enrichment: enrichment);

        Assert.Equal(1, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.title_credit WHERE character = 'Hero'"));
        Assert.Equal(1, await db.ScalarAsync<long>("SELECT count(*) FROM avail.title_provider"));
        Assert.NotNull(await db.ScalarAsync<DateTime?>("SELECT tmdb_enriched_at FROM catalog.title WHERE tmdb_id = 5"));
    }

    private async Task<List<string>> Strings(string sql)
    {
        await using var cmd = db.DataSource.CreateCommand(sql);
        await using var r = await cmd.ExecuteReaderAsync();
        var list = new List<string>();
        while (await r.ReadAsync()) list.Add(r.GetString(0));
        return list;
    }
}
