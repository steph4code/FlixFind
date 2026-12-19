using FlixFind.Tests.Shared;
using FlixFind.Api.Tags;
using FlixFind.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class TagEndpointTests(PostgresFixture db) : IAsyncLifetime
{
    // The migration seeds the vocabulary tags (ids 1 and up); tests add their own from 10000 up and remove them after.
    public Task InitializeAsync() => Cleanup();
    public Task DisposeAsync() => Cleanup();

    private Task Cleanup() => db.ExecAsync("DELETE FROM catalog.tag WHERE tag_id >= 10000");

    private async Task<Results<Ok<TagDto[]>, ValidationProblem>> CallAsync(string? category)
    {
        var options = new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options;
        await using var ctx = new FlixFindDbContext(options);
        return await TagEndpoints.GetTags(new TagService(ctx), category, CancellationToken.None);
    }

    private async Task<TagDto[]> GetAsync(string? category = null) =>
        ((Ok<TagDto[]>)(await CallAsync(category)).Result).Value!;

    private Task InsertAsync(int id, string slug, string category, int sortOrder = 0, bool active = true) =>
        db.ExecAsync($"""
            INSERT INTO catalog.tag (tag_id, tag_category_id, slug, label, description, sort_order, is_active)
            SELECT {id}, tag_category_id, '{slug}', '{slug}', 'x', {sortOrder}, {active}
            FROM catalog.tag_category WHERE slug = '{category}'
            """);

    [Fact]
    public async Task Seeded_emotional_register_tags_come_back_in_vocabulary_order()
    {
        var tags = await GetAsync("emotional_register");

        Assert.Equal(
            ["feel_good", "funny", "romantic", "heartwarming", "inspiring", "nostalgic", "sad", "thought_provoking", "epic",
             "tense", "scary", "disturbing", "dark_humor"],
            tags.Select(t => t.Slug).Take(13));
        Assert.All(tags, t => Assert.Equal("emotional_register", t.Category));
    }

    [Fact]
    public async Task Without_a_category_every_active_tag_comes_back_grouped_by_category_order()
    {
        var tags = await GetAsync();

        Assert.Equal("story_elements_and_tropes", tags[0].Category);
        Assert.Equal("spoilers", tags[^1].Category);
    }

    [Fact]
    public async Task Retired_tags_are_hidden()
    {
        await InsertAsync(10000, "retired-tag", "themes", sortOrder: 5, active: false);

        Assert.DoesNotContain(await GetAsync("themes"), t => t.Slug == "retired-tag");
    }

    [Fact]
    public async Task New_tags_appear_where_sort_order_puts_them()
    {
        await InsertAsync(10001, "test-new-mood", "emotional_register", sortOrder: 15);

        var slugs = (await GetAsync("emotional_register")).Select(t => t.Slug).ToArray();

        Assert.Equal(["feel_good", "test-new-mood", "funny"], slugs.Take(3));
    }

    [Theory]
    [InlineData("themes")]
    [InlineData("Themes")]
    [InlineData(" themes ")]
    public async Task Category_filter_accepts_any_casing_of_a_known_category(string category)
    {
        Assert.IsType<Ok<TagDto[]>>((await CallAsync(category)).Result);
    }

    [Theory]
    [InlineData("vibes")]
    [InlineData("1")]
    public async Task Unknown_category_filter_is_a_validation_problem(string category)
    {
        var problem = Assert.IsType<ValidationProblem>((await CallAsync(category)).Result);
        Assert.Contains("category", problem.ProblemDetails.Errors.Keys);
    }

    [Fact]
    public async Task A_tag_with_an_unknown_category_is_rejected_by_the_database()
    {
        var ex = await Assert.ThrowsAsync<PostgresException>(() => db.ExecAsync("""
            INSERT INTO catalog.tag (tag_id, tag_category_id, slug, label, description)
            VALUES (10002, 9999, 'bad', 'Bad', 'x')
            """));

        Assert.Equal("23503", ex.SqlState);
    }
}
