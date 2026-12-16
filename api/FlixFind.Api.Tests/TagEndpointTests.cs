using FlixFind.Tests.Shared;
using FlixFind.Api.Tags;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class TagEndpointTests(PostgresFixture db) : IAsyncLifetime
{
    // Migration seeds ids 1-8 (the starter moods); tests add their own tags from 100 up and remove them after.
    public Task InitializeAsync() => Cleanup();
    public Task DisposeAsync() => Cleanup();

    private Task Cleanup() => db.ExecAsync("DELETE FROM catalog.tag WHERE tag_id >= 100");

    private async Task<Results<Ok<TagDto[]>, ValidationProblem>> CallAsync(string? type)
    {
        var options = new DbContextOptionsBuilder<FlixFindDbContext>().UseNpgsql(db.DataSource).Options;
        await using var ctx = new FlixFindDbContext(options);
        return await TagEndpoints.GetTags(new TagService(ctx), type, CancellationToken.None);
    }

    private async Task<TagDto[]> GetAsync(TagType? type = null) =>
        ((Ok<TagDto[]>)(await CallAsync(type?.ToString())).Result).Value!;

    [Fact]
    public async Task Seeded_moods_come_back_in_sort_order()
    {
        var moods = await GetAsync(TagType.Mood);

        Assert.Equal(
            ["cozy", "dark", "funny", "tense", "romantic", "mind-bending", "feel-good", "epic"],
            moods.Select(m => m.Slug));
        Assert.All(moods, m => Assert.Equal(TagType.Mood, m.TagType));
    }

    [Fact]
    public async Task Retired_tags_are_hidden()
    {
        await db.ExecAsync("""
            INSERT INTO catalog.tag (tag_id, slug, tag_type, label, description, sort_order, is_active)
            VALUES (100, 'retired-mood', 'mood', 'Retired', 'x', 5, false)
            """);

        Assert.DoesNotContain(await GetAsync(TagType.Mood), m => m.Slug == "retired-mood");
    }

    [Fact]
    public async Task New_tags_appear_where_sort_order_puts_them()
    {
        await db.ExecAsync("""
            INSERT INTO catalog.tag (tag_id, slug, tag_type, label, description, sort_order)
            VALUES (101, 'heartwarming', 'mood', 'Heartwarming', 'x', 15)
            """);

        var slugs = (await GetAsync(TagType.Mood)).Select(m => m.Slug).ToArray();

        Assert.Equal(["cozy", "heartwarming", "dark"], slugs.Take(3));
    }

    [Fact]
    public async Task Type_filter_limits_results()
    {
        await db.ExecAsync("""
            INSERT INTO catalog.tag (tag_id, slug, tag_type, label, description)
            VALUES (102, 'slow-burn', 'pace', 'Slow burn', 'x')
            """);

        Assert.Equal(["slow-burn"], (await GetAsync(TagType.Pace)).Select(t => t.Slug));
        Assert.Contains(await GetAsync(), t => t.TagType == TagType.Pace);
    }

    [Theory]
    [InlineData("mood")]
    [InlineData("Mood")]
    [InlineData("contentWarning")]
    public async Task Type_filter_accepts_any_casing_of_a_known_type(string type)
    {
        Assert.IsType<Ok<TagDto[]>>((await CallAsync(type)).Result);
    }

    [Theory]
    [InlineData("vibes")]
    [InlineData("1")]
    [InlineData("content_warning")]
    public async Task Unknown_type_filter_is_a_validation_problem(string type)
    {
        var problem = Assert.IsType<ValidationProblem>((await CallAsync(type)).Result);
        Assert.Contains("type", problem.ProblemDetails.Errors.Keys);
    }

    [Fact]
    public async Task Every_tag_type_round_trips_through_its_database_text()
    {
        var all = Enum.GetValues<TagType>();
        for (var i = 0; i < all.Length; i++)
        {
            await db.ExecAsync($"""
                INSERT INTO catalog.tag (tag_id, slug, tag_type, label, description)
                VALUES ({200 + i}, 'rt-{i}', '{all[i].ToDb()}', 'x', 'x')
                """);
        }

        try
        {
            var seen = (await GetAsync()).Where(t => t.Slug.StartsWith("rt-")).Select(t => t.TagType);
            Assert.Equivalent(all, seen);
        }
        finally
        {
            await db.ExecAsync("DELETE FROM catalog.tag WHERE tag_id >= 200");
        }
    }

    [Fact]
    public void Content_warning_is_stored_as_snake_case()
    {
        Assert.Equal("content_warning", TagType.ContentWarning.ToDb());
        Assert.Equal(TagType.ContentWarning, TagTypeColumn.FromDb("content_warning"));
        Assert.Throws<ArgumentOutOfRangeException>(() => TagTypeColumn.FromDb("vibes"));
    }

    [Fact]
    public async Task Unknown_tag_type_is_rejected_by_the_database()
    {
        var ex = await Assert.ThrowsAsync<PostgresException>(() => db.ExecAsync("""
            INSERT INTO catalog.tag (tag_id, slug, tag_type, label, description)
            VALUES (103, 'bad', 'vibes', 'Bad', 'x')
            """));

        Assert.Equal("23514", ex.SqlState);
    }
}
