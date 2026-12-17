using FlixFind.Api.FilterOptions;
using FlixFind.Data;
using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class FilterOptionsEndpointTests(PostgresFixture db) : IAsyncLifetime
{
    // The migration seeds the content warnings (ids 1-5, 15, 36 and 37). Tests add their own from 10000 up and remove them after.
    public Task InitializeAsync() => Cleanup();
    public Task DisposeAsync() => Cleanup();

    private Task Cleanup() => db.ExecAsync("DELETE FROM catalog.content_warning WHERE content_warning_id >= 10000");

    private async Task<FilterOptionsDto> GetAsync()
    {
        var options = new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options;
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

        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8, 9], options.MinRatings);
        Assert.Equal([1_000, 10_000, 100_000], options.MinVotes);
        Assert.Equal([6, 10, 20], options.MinEpisodes);
    }

    [Fact]
    public async Task Content_warnings_are_the_seeded_ones_in_display_order()
    {
        var warnings = (await GetAsync()).ContentWarnings;

        Assert.Equal(8, warnings.Length);
        Assert.Equal(["sexual_violence", "vomit", "animal_harm"], warnings.Select(w => w.Slug).Take(3));
    }

    [Fact]
    public async Task Retired_warnings_are_left_out()
    {
        await db.ExecAsync("""
            INSERT INTO catalog.content_warning (content_warning_id, slug, label, description, sort_order, is_active)
            VALUES (10000, 'retired-warning', 'Retired', 'x', 5, false)
            """);

        Assert.DoesNotContain((await GetAsync()).ContentWarnings, w => w.Slug == "retired-warning");
    }

    [Fact]
    public async Task A_new_warning_appears_where_sort_order_puts_it()
    {
        await db.ExecAsync("""
            INSERT INTO catalog.content_warning (content_warning_id, slug, label, description, sort_order)
            VALUES (10001, 'a-new-warning', 'A new warning', 'x', 15)
            """);

        var slugs = (await GetAsync()).ContentWarnings.Select(w => w.Slug).ToArray();

        Assert.Equal(["sexual_violence", "a-new-warning", "vomit"], slugs.Take(3));
    }
}
