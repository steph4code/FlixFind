using FlixFind.Api.FilterOptions;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class FilterOptionsEndpointTests(PostgresFixture db) : IAsyncLifetime
{
    // The migration seeds content warnings 21-28. Tests add their own tags from 100 up and remove them after.
    public Task InitializeAsync() => Cleanup();
    public Task DisposeAsync() => Cleanup();

    private Task Cleanup() => db.ExecAsync("DELETE FROM catalog.tag WHERE tag_id >= 100");

    private async Task<FilterOptionsDto> GetAsync()
    {
        var options = new DbContextOptionsBuilder<FlixFindDbContext>().UseNpgsql(db.DataSource).Options;
        await using var ctx = new FlixFindDbContext(options);
        var result = await FilterOptionsEndpoints.GetFilterOptions(new FilterOptionsService(ctx), CancellationToken.None);
        return Assert.IsType<Ok<FilterOptionsDto>>(result).Value!;
    }

    [Fact]
    public async Task Age_bands_come_back_youngest_first_and_leave_no_gaps()
    {
        var bands = (await GetAsync()).AgeBands;

        Assert.Equal(["under-7", "7-9", "10-12", "13-15", "16-plus"], bands.Select(b => b.Slug));
        for (var i = 1; i < bands.Length; i++)
            Assert.Equal(bands[i - 1].MaxAge + 1, bands[i].MinAge);
        Assert.Null(bands[^1].MaxAge);
    }

    [Fact]
    public async Task Thresholds_come_back_lowest_first()
    {
        var options = await GetAsync();

        Assert.Equal([6, 7, 8], options.MinRatings);
        Assert.Equal([1_000, 10_000, 100_000], options.MinVotes);
        Assert.Equal([6, 10, 20], options.MinEpisodes);
    }

    [Fact]
    public async Task Content_warnings_are_the_seeded_ones_in_display_order()
    {
        var warnings = (await GetAsync()).ContentWarnings;

        Assert.Equal(
            ["sexual-violence", "child-abuse", "graphic-violence", "animal-harm", "self-harm-suicide", "drug-use", "jump-scares", "strong-language"],
            warnings.Select(w => w.Slug));
        Assert.All(warnings, w => Assert.Equal(TagType.ContentWarning, w.TagType));
    }

    [Fact]
    public async Task Retired_warnings_and_other_tag_types_are_left_out()
    {
        await db.ExecAsync("""
            INSERT INTO catalog.tag (tag_id, slug, tag_type, label, description, sort_order, is_active) VALUES
              (100, 'retired-warning', 'content_warning', 'Retired', 'x', 5, false),
              (101, 'a-mood', 'mood', 'A mood', 'x', 5, true)
            """);

        var slugs = (await GetAsync()).ContentWarnings.Select(w => w.Slug).ToArray();

        Assert.DoesNotContain("retired-warning", slugs);
        Assert.DoesNotContain("a-mood", slugs);
    }

    [Fact]
    public async Task A_new_warning_appears_where_sort_order_puts_it()
    {
        await db.ExecAsync("""
            INSERT INTO catalog.tag (tag_id, slug, tag_type, label, description, sort_order)
            VALUES (102, 'flashing-lights', 'content_warning', 'Flashing lights', 'x', 15)
            """);

        var slugs = (await GetAsync()).ContentWarnings.Select(w => w.Slug).ToArray();

        Assert.Equal(["sexual-violence", "flashing-lights", "child-abuse"], slugs.Take(3));
    }
}
