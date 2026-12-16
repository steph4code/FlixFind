using FlixFind.Data;
using FlixFind.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pgvector;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class TitleEnrichmentTests(PostgresFixture db) : IAsyncLifetime
{
    private const string Check = "23514", Unique = "23505", ForeignKey = "23503";

    private long _titleId;
    private long _personId;

    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("DELETE FROM catalog.person");
        await db.ExecAsync("""
            INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING;
            INSERT INTO catalog.country (code, name) VALUES ('US', 'United States') ON CONFLICT DO NOTHING
            """);
        _titleId = await db.ScalarAsync<long>("""
            INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language, origin_countries, status)
            VALUES ('movie', 1, 'tt0000001', 'T', 'T', 'en', ARRAY['US'], 'released') RETURNING title_id
            """);
        _personId = await db.ScalarAsync<long>(
            "INSERT INTO catalog.person (tmdb_person_id, name) VALUES (10, 'A Person') RETURNING person_id");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task AssertRejected(string sqlState, string sql)
    {
        var ex = await Assert.ThrowsAsync<PostgresException>(() => db.ExecAsync(sql));
        Assert.Equal(sqlState, ex.SqlState);
    }

    private string Credit(string role, long? personId = null) =>
        $"INSERT INTO catalog.title_credit (title_id, person_id, role) VALUES ({_titleId}, {personId ?? _personId}, '{role}')";

    [Fact]
    public async Task New_title_has_empty_arrays_and_no_embedding()
    {
        Assert.Equal(0, await db.ScalarAsync<int>(
            "SELECT cardinality(story_elements) + cardinality(about_people) + cardinality(about_events) + cardinality(about_places) + cardinality(about_subjects) FROM catalog.title"));
        Assert.True(await db.ScalarAsync<bool>("SELECT embedding IS NULL AND embedding_model IS NULL FROM catalog.title"));
    }

    [Fact]
    public async Task Embedding_round_trips_with_its_model()
    {
        var vector = new HalfVector(Enumerable.Range(0, 1024).Select(i => (Half)(i / 1024f)).ToArray());
        await using var ctx = new FlixFindDbContext(
            new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);

        var title = await ctx.Titles.SingleAsync();
        title.Embedding = vector;
        title.EmbeddingModel = "voyage-4@1024";
        title.AboutPlaces = ["Seoul"];
        await ctx.SaveChangesAsync();

        await using var read = new FlixFindDbContext(
            new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);
        var saved = await read.Titles.SingleAsync();
        Assert.Equal(1024, saved.Embedding!.ToArray().Length);
        Assert.Equal("voyage-4@1024", saved.EmbeddingModel);
        Assert.Equal(["Seoul"], saved.AboutPlaces);
    }

    [Fact]
    public Task Embedding_model_without_embedding_is_rejected() =>
        AssertRejected(Check, "UPDATE catalog.title SET embedding_model = 'voyage-4@1024'");

    [Fact]
    public async Task Embedding_without_model_is_rejected()
    {
        var zeros = "[" + string.Join(",", Enumerable.Repeat("0", 1024)) + "]";
        await AssertRejected(Check, $"UPDATE catalog.title SET embedding = '{zeros}'::halfvec");
    }

    [Fact]
    public async Task Person_can_hold_several_roles_but_not_the_same_one_twice()
    {
        await db.ExecAsync(Credit("director"));
        await db.ExecAsync(Credit("writer"));
        await AssertRejected(Unique, Credit("director"));
    }

    [Fact]
    public Task Unknown_credit_role_is_rejected() => AssertRejected(Check, Credit("producer"));

    [Fact]
    public Task Credit_for_unknown_person_is_rejected() => AssertRejected(ForeignKey, Credit("cast", personId: 999999));

    [Fact]
    public Task Duplicate_tmdb_person_is_rejected() =>
        AssertRejected(Unique, "INSERT INTO catalog.person (tmdb_person_id, name) VALUES (10, 'Again')");

    [Fact]
    public async Task Deleting_a_title_removes_its_credits_ratings_and_providers()
    {
        await db.ExecAsync(Credit("cast"));
        await db.ExecAsync($"INSERT INTO catalog.title_age_rating (title_id, country, raw_rating, min_age) VALUES ({_titleId}, 'US', 'TV-MA', 17)");
        await db.ExecAsync($"""
            INSERT INTO avail.title_provider (title_id, country, service_id, first_seen)
            SELECT {_titleId}, 'US', min(service_id), current_date FROM avail.streaming_service
            """);

        await db.ExecAsync($"DELETE FROM catalog.title WHERE title_id = {_titleId}");

        Assert.Equal(0L, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.title_credit"));
        Assert.Equal(0L, await db.ScalarAsync<long>("SELECT count(*) FROM catalog.title_age_rating"));
        Assert.Equal(0L, await db.ScalarAsync<long>("SELECT count(*) FROM avail.title_provider"));
    }

    [Fact]
    public async Task Age_rating_is_one_per_title_and_country_and_min_age_may_be_null()
    {
        await db.ExecAsync($"INSERT INTO catalog.title_age_rating (title_id, country, raw_rating) VALUES ({_titleId}, 'US', 'NR')");
        await AssertRejected(Unique,
            $"INSERT INTO catalog.title_age_rating (title_id, country, raw_rating, min_age) VALUES ({_titleId}, 'US', 'R', 17)");
    }

    [Fact]
    public Task Age_rating_for_unknown_country_is_rejected() => AssertRejected(ForeignKey,
        $"INSERT INTO catalog.title_age_rating (title_id, country, raw_rating) VALUES ({_titleId}, 'ZZ', 'R')");

    [Fact]
    public async Task Provider_rows_are_unique_per_title_country_and_service_and_the_service_must_exist()
    {
        var insert = $"""
            INSERT INTO avail.title_provider (title_id, country, service_id, first_seen)
            SELECT {_titleId}, 'US', min(service_id), current_date FROM avail.streaming_service
            """;
        await db.ExecAsync(insert);
        await AssertRejected(Unique, insert);
        await AssertRejected(ForeignKey,
            $"INSERT INTO avail.title_provider (title_id, country, service_id, first_seen) VALUES ({_titleId}, 'US', 32000, current_date)");
    }
}
