using FlixFind.Tests.Shared;
using FlixFind.Import.Tests.Tmdb;
using FlixFind.Import.Imdb;
using FlixFind.Import.Pipeline;
using FlixFind.Import.Tmdb;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class SeedAndRefreshStepTests(PostgresFixture db) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("DELETE FROM catalog.country");
        await db.ExecAsync("DELETE FROM catalog.language");
        await db.ExecAsync("CREATE SCHEMA IF NOT EXISTS staging");
        await db.ExecAsync("DROP TABLE IF EXISTS staging.candidate");
        await db.ExecAsync("CREATE TABLE staging.candidate (imdb_id text, imdb_rating numeric(3,1), imdb_votes int)");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static TmdbTestHost TmdbWith(string languages, string countries) =>
        new(FakeTmdbHandler.Routes(new()
        {
            ["/3/configuration/languages"] = languages,
            ["/3/configuration/countries"] = countries,
        }));

    private const string Languages = """
        [{"iso_639_1":"en","english_name":"English","name":"English"},
         {"iso_639_1":"ko","english_name":"Korean","name":"한국어/조선말"}]
        """;

    private const string Countries = """
        [{"iso_3166_1":"US","english_name":"United States of America","native_name":"United States"},
         {"iso_3166_1":"KR","english_name":"South Korea","native_name":"한국"}]
        """;

    [Fact]
    public async Task Seed_upserts_is_idempotent_and_keeps_region()
    {
        await db.ExecAsync("INSERT INTO catalog.country (code, name, region) VALUES ('KR', 'Korea', 'East Asia')");
        using var tmdb = TmdbWith(Languages, Countries);
        var step = new SeedReferenceDataStep(tmdb.Client, db.DataSource);

        var ctx = new ImportContext { RunId = Guid.NewGuid() };
        await step.ExecuteAsync(ctx, default);
        await step.ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default);

        Assert.Equal(2, ctx.Stats.LanguagesSeeded);
        Assert.Equal(2, ctx.Stats.CountriesSeeded);
        Assert.Equal(2, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.language"));
        Assert.Equal(2, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.country"));
        Assert.Equal("South Korea", await db.ScalarAsync<string>("SELECT name FROM catalog.country WHERE code = 'KR'"));
        Assert.Equal("East Asia", await db.ScalarAsync<string>("SELECT region FROM catalog.country WHERE code = 'KR'"));
        Assert.Equal("Korean", await db.ScalarAsync<string>("SELECT english_name FROM catalog.language WHERE code = 'ko'"));
    }

    [Fact]
    public async Task Seed_refuses_an_empty_answer_from_tmdb()
    {
        using var tmdb = TmdbWith("[]", "[]");
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new SeedReferenceDataStep(tmdb.Client, db.DataSource).ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default));
    }

    [Fact]
    public async Task Refresh_changes_only_titles_whose_rating_or_votes_differ()
    {
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English')");
        await db.ExecAsync("""
            INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language,
                                       origin_countries, status, imdb_rating, imdb_votes, updated_at)
            VALUES ('movie', 1, 'tt1', 'Changed', 'Changed', 'en', ARRAY['US'], 'released', 6.0, 100, '2020-01-01'),
                   ('movie', 2, 'tt2', 'Same', 'Same', 'en', ARRAY['US'], 'released', 7.0, 200, '2020-01-01'),
                   ('movie', 3, 'tt3', 'Not a candidate', 'Not a candidate', 'en', ARRAY['US'], 'released', 5.0, 300, '2020-01-01')
            """);
        await db.ExecAsync("""
            INSERT INTO staging.candidate VALUES ('tt1', 8.1, 150), ('tt2', 7.0, 200), ('tt9', 9.0, 900)
            """);

        var ctx = new ImportContext { RunId = Guid.NewGuid() };
        await new RefreshImdbDataStep(db.DataSource).ExecuteAsync(ctx, default);

        Assert.Equal(1, ctx.Stats.Updated);
        Assert.Equal(8.1m, await db.ScalarAsync<decimal>("SELECT imdb_rating FROM catalog.title WHERE imdb_id = 'tt1'"));
        Assert.Equal(150, await db.ScalarAsync<int>("SELECT imdb_votes FROM catalog.title WHERE imdb_id = 'tt1'"));
        Assert.Equal("Changed", await db.ScalarAsync<string>("SELECT display_title FROM catalog.title WHERE imdb_id = 'tt1'"));
        Assert.True(await db.ScalarAsync<bool>("SELECT updated_at > '2021-01-01' FROM catalog.title WHERE imdb_id = 'tt1'"));
        Assert.True(await db.ScalarAsync<bool>("SELECT updated_at < '2021-01-01' FROM catalog.title WHERE imdb_id = 'tt2'"));
        Assert.Equal(5.0m, await db.ScalarAsync<decimal>("SELECT imdb_rating FROM catalog.title WHERE imdb_id = 'tt3'"));

        // A second run has nothing left to change.
        var again = new ImportContext { RunId = Guid.NewGuid() };
        await new RefreshImdbDataStep(db.DataSource).ExecuteAsync(again, default);
        Assert.Equal(0, again.Stats.Updated);
    }
}
