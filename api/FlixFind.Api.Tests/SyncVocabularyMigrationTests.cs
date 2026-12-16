using System.Text.Json;
using FlixFind.Data;
using FlixFind.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class SyncVocabularyMigrationTests(PostgresFixture db)
{
    private const string MigrationBefore = "20261216200054_AddTitleEnrichment";

    private static JsonElement Vocabulary()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "flixfind_vocabularies.json");
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement;
    }

    private static string[] Ids(JsonElement vocabulary, string key) =>
        vocabulary.GetProperty(key).EnumerateArray().Select(e => e.GetProperty("id").GetString()!).ToArray();

    private async Task<string[]> SlugsAsync(NpgsqlDataSource source, string sql)
    {
        var slugs = new List<string>();
        await using var cmd = source.CreateCommand(sql);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            slugs.Add(reader.GetString(0));
        return [.. slugs];
    }

    [Fact]
    public async Task Active_warnings_are_the_files_eight_in_its_order()
    {
        var slugs = await SlugsAsync(db.DataSource,
            "SELECT slug FROM catalog.content_warning WHERE is_active ORDER BY sort_order");

        Assert.Equal(Ids(Vocabulary(), "content_warnings"), slugs);
    }

    [Fact]
    public async Task Every_warning_says_what_does_not_count()
    {
        Assert.Equal(0L, await db.ScalarAsync<long>(
            "SELECT count(*) FROM catalog.content_warning WHERE does_not_count IS NULL"));
    }

    [Fact]
    public async Task Active_tags_are_the_files_tags()
    {
        var slugs = await SlugsAsync(db.DataSource, "SELECT slug FROM catalog.tag WHERE is_active");

        Assert.Equal(Ids(Vocabulary(), "tags").Order(), slugs.Order());
    }

    [Fact]
    public async Task Saved_choices_on_dropped_warnings_move_to_the_warnings_that_replace_them()
    {
        // Its own database, so the shared schema is never migrated down.
        var name = $"sync_vocabulary_{Guid.NewGuid():N}";
        await db.ExecAsync($"CREATE DATABASE {name}");
        try
        {
            var connection = new NpgsqlConnectionStringBuilder(db.ConnectionString) { Database = name }.ConnectionString;
            await using var source = FlixFindDbOptions.CreateDataSource(connection);
            var options = new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(source).Options;
            await using var ctx = new FlixFindDbContext(options);
            var migrator = ctx.GetService<IMigrator>();

            await migrator.MigrateAsync(MigrationBefore);
            // gore (9) and graphic_violence (3) both become 3; racist_abuse (27) and homophobia_or_transphobia (28)
            // both become 37; drug_use (6) has no replacement and goes.
            await using (var cmd = source.CreateCommand("""
                INSERT INTO account."user" (cognito_sub) VALUES ('test-sync');
                INSERT INTO account.user_default_exclusion (user_id, content_warning_id)
                SELECT user_id, w FROM account."user", unnest(ARRAY[3, 6, 9, 27, 28]) AS w WHERE cognito_sub = 'test-sync';
                """))
                await cmd.ExecuteNonQueryAsync();

            await migrator.MigrateAsync();

            var slugs = await SlugsAsync(source, """
                SELECT w.slug FROM account.user_default_exclusion e
                JOIN account."user" u USING (user_id)
                JOIN catalog.content_warning w USING (content_warning_id)
                WHERE u.cognito_sub = 'test-sync' ORDER BY w.slug
                """);
            Assert.Equal(["graphic_violence_or_gore", "slurs_and_hate_speech"], slugs);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await db.ExecAsync($"DROP DATABASE IF EXISTS {name} WITH (FORCE)");
        }
    }
}
