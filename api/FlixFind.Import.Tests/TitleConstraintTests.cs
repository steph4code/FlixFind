using FlixFind.Tests.Shared;
using Npgsql;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class TitleConstraintTests(PostgresFixture db) : IAsyncLifetime
{
    private const string Check = "23514", Unique = "23505", ForeignKey = "23503", Generated = "428C9";

    public async Task InitializeAsync()
    {
        await db.ExecAsync("DELETE FROM catalog.title");
        await db.ExecAsync("""
            INSERT INTO catalog.language (code, english_name) VALUES ('ko', 'Korean'), ('en', 'English')
            ON CONFLICT DO NOTHING
            """);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string Insert(
        string kind = "movie", int tmdbId = 1, string imdbId = "tt0000001", string status = "released",
        string language = "ko", string origin = "ARRAY['KR']::text[]", bool limited = false,
        string seasons = "NULL", string episodes = "NULL", string extraColumns = "", string extraValues = "") => $"""
        INSERT INTO catalog.title (kind, tmdb_id, imdb_id, display_title, original_title, original_language,
                                   origin_countries, status, is_limited_series, season_count, episode_count{extraColumns})
        VALUES ('{kind}', {tmdbId}, '{imdbId}', 'T', 'T', '{language}', {origin}, '{status}', {limited}, {seasons}, {episodes}{extraValues})
        """;

    private async Task AssertRejected(string sqlState, string sql)
    {
        var ex = await Assert.ThrowsAsync<PostgresException>(() => db.ExecAsync(sql));
        Assert.Equal(sqlState, ex.SqlState);
    }

    [Fact]
    public async Task Valid_movie_is_accepted_and_defaults_apply()
    {
        await db.ExecAsync(Insert());
        Assert.True(await db.ScalarAsync<bool>("SELECT is_active FROM catalog.title"));
        Assert.True(await db.ScalarAsync<bool>("SELECT created_at <= now() AND updated_at <= now() FROM catalog.title"));
    }

    [Fact]
    public async Task Valid_tv_show_is_accepted()
        => await db.ExecAsync(Insert(kind: "tv", status: "ongoing", seasons: "3", episodes: "24", limited: true));

    [Fact]
    public async Task Same_tmdb_id_is_allowed_across_kinds()
    {
        await db.ExecAsync(Insert(kind: "movie", tmdbId: 5, imdbId: "tt0000005"));
        await db.ExecAsync(Insert(kind: "tv", tmdbId: 5, imdbId: "tt0000006", status: "ended"));
    }

    [Fact]
    public Task Movie_with_season_count_is_rejected() => AssertRejected(Check, Insert(seasons: "2"));

    [Fact]
    public Task Movie_with_episode_count_is_rejected() => AssertRejected(Check, Insert(episodes: "2"));

    [Fact]
    public Task Movie_marked_limited_series_is_rejected() => AssertRejected(Check, Insert(limited: true));

    [Fact]
    public Task Tv_with_released_status_is_rejected() => AssertRejected(Check, Insert(kind: "tv", status: "released"));

    [Fact]
    public Task Movie_with_ongoing_status_is_rejected() => AssertRejected(Check, Insert(status: "ongoing"));

    [Fact]
    public Task Unknown_kind_is_rejected() => AssertRejected(Check, Insert(kind: "podcast"));

    [Fact]
    public Task Empty_origin_countries_is_rejected() => AssertRejected(Check, Insert(origin: "ARRAY[]::text[]"));

    [Fact]
    public async Task Duplicate_kind_and_tmdb_id_is_rejected()
    {
        await db.ExecAsync(Insert());
        await AssertRejected(Unique, Insert(imdbId: "tt0000002"));
    }

    [Fact]
    public async Task Duplicate_imdb_id_is_rejected()
    {
        await db.ExecAsync(Insert());
        await AssertRejected(Unique, Insert(tmdbId: 2));
    }

    [Fact]
    public Task Unknown_original_language_is_rejected() => AssertRejected(ForeignKey, Insert(language: "zz"));

    [Fact]
    public Task Explicit_title_id_is_rejected() =>
        AssertRejected(Generated, Insert(extraColumns: ", title_id", extraValues: ", 99"));
}
