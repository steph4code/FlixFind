using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Matching;
using FlixFind.Import.Pipeline;
using FlixFind.Import.Tests.Tmdb;
using FlixFind.Import.Tmdb;
using FlixFind.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class AgeRatingStorageTests(PostgresFixture db) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("DELETE FROM catalog.country"); // takes age_rating with it
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('US', 'United States'), ('GB', 'United Kingdom')");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
        await db.ExecAsync("INSERT INTO catalog.age_rating (country, rating, min_age) VALUES ('US', 'PG-13', 13)");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private TitlePageWriter Writer()
    {
        var services = new ServiceCollection();
        services.AddDbContext<FlixFindDbContext>(o => o.UseFlixFindNpgsql(db.DataSource));
        var scopes = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        return new TitlePageWriter(scopes, db.DataSource, TimeProvider.System, new TitleEnrichmentWriter(TimeProvider.System), NullLogger<TitlePageWriter>.Instance);
    }

    private static Title NewTitle(int tmdbId) => new()
    {
        Kind = Kind.Movie, TmdbId = tmdbId, ImdbId = $"tt{tmdbId}", DisplayTitle = $"Title {tmdbId}",
        OriginalTitle = $"Title {tmdbId}", OriginalLanguage = "en", OriginCountries = ["US"], Status = Title.Statuses.Released,
    };

    private static IReadOnlyDictionary<(Kind, int), IReadOnlyList<AgeRatingKey>> Ratings(int tmdbId, params AgeRatingKey[] keys) =>
        new Dictionary<(Kind, int), IReadOnlyList<AgeRatingKey>> { [(Kind.Movie, tmdbId)] = keys };

    private Task<long> Count(string sql) => db.ScalarAsync<long>(sql);

    [Fact]
    public async Task Links_a_saved_title_to_a_known_rating()
    {
        var saved = await Writer().SavePageAsync([NewTitle(1)], [], default, Ratings(1, new AgeRatingKey("US", "PG-13")));

        Assert.Equal(1, saved);
        Assert.Equal(1, await Count("""
            SELECT count(*) FROM catalog.title_age_rating tar
            JOIN catalog.age_rating ar USING (age_rating_id)
            JOIN catalog.title t USING (title_id)
            WHERE t.tmdb_id = 1 AND ar.country = 'US' AND ar.rating = 'PG-13' AND ar.min_age = 13
            """));
        Assert.Equal(1, await Count("SELECT count(*) FROM catalog.age_rating"));
    }

    [Fact]
    public async Task An_unseen_rating_is_added_with_the_age_its_text_implies_or_null()
    {
        await Writer().SavePageAsync([NewTitle(1)], [], default, Ratings(1, new AgeRatingKey("GB", "12"), new AgeRatingKey("GB", "Exempt")));

        Assert.Equal(12, await db.ScalarAsync<short>("SELECT min_age FROM catalog.age_rating WHERE country = 'GB' AND rating = '12'"));
        Assert.Null(await db.ScalarAsync<short?>("SELECT min_age FROM catalog.age_rating WHERE country = 'GB' AND rating = 'Exempt'"));
        Assert.Equal(2, await Count("SELECT count(*) FROM catalog.title_age_rating"));
    }

    [Fact]
    public async Task A_rating_for_a_country_the_catalog_lacks_is_skipped_without_failing_the_page()
    {
        var saved = await Writer().SavePageAsync([NewTitle(1)], [], default, Ratings(1, new("ZZ", "X"), new AgeRatingKey("US", "PG-13")));

        Assert.Equal(1, saved);
        Assert.Equal(1, await Count("SELECT count(*) FROM catalog.title_age_rating"));
        Assert.Equal(0, await Count("SELECT count(*) FROM catalog.age_rating WHERE country = 'ZZ'"));
    }

    [Fact]
    public async Task Two_titles_can_share_a_rating_and_a_title_can_have_several_countries()
    {
        var ratings = new Dictionary<(Kind, int), IReadOnlyList<AgeRatingKey>>
        {
            [(Kind.Movie, 1)] = [new("US", "PG-13"), new("GB", "12A")],
            [(Kind.Movie, 2)] = [new("US", "PG-13")],
        };

        await Writer().SavePageAsync([NewTitle(1), NewTitle(2)], [], default, ratings);

        Assert.Equal(3, await Count("SELECT count(*) FROM catalog.title_age_rating"));
        Assert.Equal(2, await Count("SELECT count(*) FROM catalog.age_rating"));
    }

    [Fact]
    public async Task Saving_without_ratings_works_as_before()
    {
        var saved = await Writer().SavePageAsync([NewTitle(1)], [], default);

        Assert.Equal(1, saved);
        Assert.Equal(0, await Count("SELECT count(*) FROM catalog.title_age_rating"));
    }

    [Fact]
    public async Task Deleting_a_title_removes_its_links_but_keeps_the_rating()
    {
        await Writer().SavePageAsync([NewTitle(1)], [], default, Ratings(1, new AgeRatingKey("US", "PG-13")));

        await db.ExecAsync("DELETE FROM catalog.title");

        Assert.Equal(0, await Count("SELECT count(*) FROM catalog.title_age_rating"));
        Assert.Equal(1, await Count("SELECT count(*) FROM catalog.age_rating"));
    }

    private static TmdbTestHost Tmdb(string movie, string tv) => new(FakeTmdbHandler.Routes(new()
    {
        ["/3/certification/movie/list"] = movie,
        ["/3/certification/tv/list"] = tv,
    }));

    [Fact]
    public async Task The_seed_step_adds_missing_ratings_and_never_changes_existing_ones()
    {
        await db.ExecAsync("UPDATE catalog.age_rating SET min_age = 99 WHERE rating = 'PG-13'"); // a hand-set value
        using var tmdb = Tmdb(
            """{"certifications":{"US":[{"certification":"PG-13"},{"certification":"R"}],"GB":[{"certification":"15"}],"ZZ":[{"certification":"X"}]}}""",
            """{"certifications":{"US":[{"certification":"TV-MA"},{"certification":"R"}],"GB":[{"certification":"NR"}]}}""");
        var ctx = new ImportContext { RunId = Guid.NewGuid() };

        await new SeedAgeRatingsStep(tmdb.Client, db.DataSource, NullLogger<SeedAgeRatingsStep>.Instance).ExecuteAsync(ctx, default);

        Assert.Equal(99, await db.ScalarAsync<short>("SELECT min_age FROM catalog.age_rating WHERE country = 'US' AND rating = 'PG-13'"));
        Assert.Equal(15, await db.ScalarAsync<short>("SELECT min_age FROM catalog.age_rating WHERE country = 'GB' AND rating = '15'"));
        Assert.Null(await db.ScalarAsync<short?>("SELECT min_age FROM catalog.age_rating WHERE country = 'US' AND rating = 'TV-MA'"));
        Assert.Equal(0, await Count("SELECT count(*) FROM catalog.age_rating WHERE country = 'ZZ'"));
        Assert.Equal(1, await Count("SELECT count(*) FROM catalog.age_rating WHERE country = 'US' AND rating = 'R'"));
        // Added: US R, US TV-MA, GB 15, GB NR. Without an age: US R, US TV-MA, GB NR.
        Assert.Equal(4, ctx.Stats.AgeRatingsAdded);
        Assert.Equal(3, ctx.Stats.AgeRatingsWithoutAge);
    }

    [Fact]
    public async Task The_seed_step_is_idempotent()
    {
        using var tmdb = Tmdb("""{"certifications":{"GB":[{"certification":"15"}]}}""", """{"certifications":{}}""");
        var step = new SeedAgeRatingsStep(tmdb.Client, db.DataSource, NullLogger<SeedAgeRatingsStep>.Instance);

        await step.ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default);
        var again = new ImportContext { RunId = Guid.NewGuid() };
        await step.ExecuteAsync(again, default);

        Assert.Equal(0, again.Stats.AgeRatingsAdded);
        Assert.Equal(1, await Count("SELECT count(*) FROM catalog.age_rating WHERE country = 'GB'"));
    }

    [Fact]
    public async Task The_seed_step_refuses_an_empty_answer_from_tmdb()
    {
        using var tmdb = Tmdb("""{"certifications":{}}""", """{"certifications":{}}""");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new SeedAgeRatingsStep(tmdb.Client, db.DataSource, NullLogger<SeedAgeRatingsStep>.Instance)
                .ExecuteAsync(new ImportContext { RunId = Guid.NewGuid() }, default));
    }
}

/// <summary>
/// The seed from the migration, checked on a database of its own: other tests empty catalog.country,
/// which takes the seeded ratings with it.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class AgeRatingSeedMigrationTests(PostgresFixture db)
{
    private async Task<NpgsqlDataSource> FreshDatabaseAsync()
    {
        var name = $"age_seed_{Guid.NewGuid():N}";
        await db.ExecAsync($"CREATE DATABASE {name}");
        var connection = new NpgsqlConnectionStringBuilder(db.ConnectionString) { Database = name }.ConnectionString;
        var source = FlixFindDbOptions.CreateDataSource(connection);
        var options = new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(source).Options;
        await using var context = new FlixFindDbContext(options);
        await context.Database.MigrateAsync();
        return source;
    }

    private static async Task<short?> MinAge(NpgsqlDataSource source, string country, string rating)
    {
        await using var cmd = source.CreateCommand("SELECT min_age FROM catalog.age_rating WHERE country = @c AND rating = @r");
        cmd.Parameters.AddWithValue("c", country);
        cmd.Parameters.AddWithValue("r", rating);
        var value = await cmd.ExecuteScalarAsync();
        return value is null or DBNull ? null : (short)value;
    }

    [Fact]
    public async Task The_migration_seeds_each_countrys_ratings_with_their_ages()
    {
        await using var source = await FreshDatabaseAsync();

        Assert.Equal((short)14, await MinAge(source, "US", "TV-14"));
        Assert.Equal((short)13, await MinAge(source, "US", "PG-13"));
        Assert.Equal((short)7, await MinAge(source, "US", "TV-Y7"));
        Assert.Equal((short)12, await MinAge(source, "GB", "12A"));
        Assert.Equal((short)18, await MinAge(source, "GB", "18"));
        Assert.Equal((short)12, await MinAge(source, "CA", "PG"));
        Assert.Equal((short)14, await MinAge(source, "CA", "14A"));
        Assert.Equal((short)18, await MinAge(source, "CA", "18A"));
        Assert.Equal((short)16, await MinAge(source, "DE", "16"));
        Assert.Equal((short)10, await MinAge(source, "FR", "10"));
        Assert.Equal((short)15, await MinAge(source, "AU", "MA15+"));
        Assert.Equal((short)13, await MinAge(source, "NZ", "R13"));
        Assert.Equal((short)14, await MinAge(source, "BR", "14"));
        Assert.Equal((short)15, await MinAge(source, "JP", "R15+"));
        Assert.Equal((short)19, await MinAge(source, "KR", "19"));
        Assert.Equal((short)18, await MinAge(source, "IN", "A"));
    }

    [Fact]
    public async Task Ratings_that_carry_no_age_are_seeded_as_null()
    {
        await using var source = await FreshDatabaseAsync();

        Assert.Null(await MinAge(source, "US", "NR"));
        Assert.Null(await MinAge(source, "IN", "S"));
        await using var cmd = source.CreateCommand("SELECT count(*) FROM catalog.age_rating WHERE rating IN ('NR', 'S')");
        Assert.Equal(2L, await cmd.ExecuteScalarAsync());
    }

    [Fact]
    public async Task Every_seeded_country_exists_and_every_rating_is_unique_per_country()
    {
        await using var source = await FreshDatabaseAsync();

        await using var countries = source.CreateCommand("SELECT count(DISTINCT country) FROM catalog.age_rating");
        Assert.Equal(11L, await countries.ExecuteScalarAsync());
        await using var dupes = source.CreateCommand("""
            SELECT count(*) FROM (SELECT 1 FROM catalog.age_rating GROUP BY country, rating HAVING count(*) > 1) d
            """);
        Assert.Equal(0L, await dupes.ExecuteScalarAsync());
    }

    [Fact]
    public async Task The_title_link_table_holds_only_the_title_and_the_rating()
    {
        await using var source = await FreshDatabaseAsync();

        await using var cmd = source.CreateCommand("""
            SELECT string_agg(column_name, ',' ORDER BY column_name) FROM information_schema.columns
            WHERE table_schema = 'catalog' AND table_name = 'title_age_rating'
            """);
        Assert.Equal("age_rating_id,title_id", await cmd.ExecuteScalarAsync());
    }
}
