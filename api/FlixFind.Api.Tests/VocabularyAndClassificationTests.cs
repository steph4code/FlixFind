using FlixFind.Tests.Shared;
using Npgsql;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class VocabularyAndClassificationTests(PostgresFixture db) : IAsyncLifetime
{
    private const int TmdbId = 9_000_001;

    public Task InitializeAsync() => Cleanup();
    public Task DisposeAsync() => Cleanup();

    private Task Cleanup() => db.ExecAsync($"DELETE FROM catalog.title WHERE tmdb_id = {TmdbId}");

    private async Task<long> InsertTitleAsync(string extraColumn = "", string extraValue = "")
    {
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
        return await db.ScalarAsync<long>($"""
            INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language, origin_countries, status{extraColumn})
            VALUES ('movie', {TmdbId}, 'tt9000001', 'T', 'T', 'en', ARRAY['US'], 'released'{extraValue})
            RETURNING title_id
            """);
    }

    [Theory]
    [InlineData("format", 10)]
    [InlineData("audience", 5)]
    [InlineData("based_on", 9)]
    [InlineData("protagonist_age", 7)]
    [InlineData("ending", 6)]
    [InlineData("time_period", 21)]
    [InlineData("genre", 20)]
    [InlineData("content_warning", 36)]
    [InlineData("tag_category", 8)]
    [InlineData("tag", 271)]
    public async Task Vocabulary_is_seeded(string table, long expected) =>
        Assert.Equal(expected, await db.ScalarAsync<long>($"SELECT count(*) FROM catalog.{table}"));

    [Fact]
    public async Task Time_periods_sort_chronologically()
    {
        var first = await db.ScalarAsync<string>("SELECT slug FROM catalog.time_period ORDER BY sort_order LIMIT 1");
        var last = await db.ScalarAsync<string>("SELECT slug FROM catalog.time_period ORDER BY sort_order DESC LIMIT 1");

        Assert.Equal("prehistoric", first);
        Assert.Equal("timeless_or_secondary_world", last);
    }

    [Fact]
    public async Task A_title_takes_a_known_format_and_starts_unclassified()
    {
        var id = await InsertTitleAsync();
        Assert.Null(await db.ScalarAsync<short?>($"SELECT format_id FROM catalog.title WHERE title_id = {id}"));

        await db.ExecAsync($"UPDATE catalog.title SET format_id = (SELECT format_id FROM catalog.format WHERE slug = 'anime') WHERE title_id = {id}");

        Assert.Equal("anime", await db.ScalarAsync<string>(
            $"SELECT f.slug FROM catalog.title t JOIN catalog.format f USING (format_id) WHERE t.title_id = {id}"));
    }

    [Fact]
    public async Task A_title_rejects_an_unknown_format()
    {
        var ex = await Assert.ThrowsAsync<PostgresException>(() => InsertTitleAsync(", format_id", ", 9999"));

        Assert.Equal("23503", ex.SqlState);
    }

    [Fact]
    public async Task A_title_cannot_carry_the_same_tag_twice()
    {
        var id = await InsertTitleAsync();
        await db.ExecAsync($"INSERT INTO catalog.title_tag (title_id, tag_id, is_central) VALUES ({id}, 1, true)");

        var ex = await Assert.ThrowsAsync<PostgresException>(() =>
            db.ExecAsync($"INSERT INTO catalog.title_tag (title_id, tag_id) VALUES ({id}, 1)"));

        Assert.Equal("23505", ex.SqlState);
    }

    [Fact]
    public async Task Genres_default_to_not_central_and_cascade_with_the_title()
    {
        var id = await InsertTitleAsync();
        await db.ExecAsync($"INSERT INTO catalog.title_genre (title_id, genre_id) VALUES ({id}, 1)");
        Assert.False(await db.ScalarAsync<bool>($"SELECT is_central FROM catalog.title_genre WHERE title_id = {id}"));

        await db.ExecAsync($"DELETE FROM catalog.title WHERE title_id = {id}");

        Assert.Equal(0L, await db.ScalarAsync<long>($"SELECT count(*) FROM catalog.title_genre WHERE title_id = {id}"));
    }

    [Fact]
    public async Task Only_present_warnings_exclude_a_title_from_an_avoid_query()
    {
        var id = await InsertTitleAsync();
        await db.ExecAsync($"""
            INSERT INTO catalog.title_content_warning (title_id, content_warning_id, is_present) VALUES
              ({id}, 1, false), ({id}, 2, true)
            """);

        Assert.Equal(0L, await db.ScalarAsync<long>(AvoidQuery(id, 2)));
        Assert.Equal(1L, await db.ScalarAsync<long>(AvoidQuery(id, 1)));   // checked and absent
        Assert.Equal(1L, await db.ScalarAsync<long>(AvoidQuery(id, 3)));   // never assessed
    }

    private static string AvoidQuery(long titleId, int warningId) => $"""
        SELECT count(*) FROM catalog.title t
        WHERE t.title_id = {titleId}
          AND NOT EXISTS (SELECT 1 FROM catalog.title_content_warning w
                          WHERE w.title_id = t.title_id AND w.content_warning_id = {warningId} AND w.is_present)
        """;
}
