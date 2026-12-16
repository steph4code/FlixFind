using FlixFind.Api.Account;
using FlixFind.Api.Catalog;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class StreamingServiceTests(PostgresFixture db) : IAsyncLifetime
{
    private const string Sub = "streaming-service-tests";

    // The migration seeds services 1-17 with no countries. Tests give a few of them countries, and put them back after.
    public async Task InitializeAsync()
    {
        await Cleanup();
        // Own country rows (ZQ, ZR), because other test classes reset catalog.country.
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('ZQ', 'Test one'), ('ZR', 'Test two') ON CONFLICT DO NOTHING");
    }
    public async Task DisposeAsync() => await Cleanup();

    private async Task Cleanup()
    {
        await db.ExecAsync($"""DELETE FROM account."user" WHERE cognito_sub = '{Sub}'""");
        await db.ExecAsync("UPDATE avail.streaming_service SET country_codes = '{}'");
        await db.ExecAsync("DELETE FROM catalog.country WHERE code IN ('ZQ', 'ZR')");
    }

    private FlixFindDbContext NewContext() =>
        new(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);

    private async Task Offer(short serviceId, params string[] countries)
    {
        var codes = string.Join(",", countries.Select(c => $"'{c}'"));
        await db.ExecAsync($"UPDATE avail.streaming_service SET country_codes = ARRAY[{codes}]::text[] WHERE service_id = {serviceId}");
    }

    private async Task<StreamingServiceDto[]> ListAsync(string? country)
    {
        await using var ctx = NewContext();
        var result = await CatalogEndpoints.GetStreamingServices(new CatalogService(ctx), country, CancellationToken.None);
        return ((Ok<StreamingServiceDto[]>)result.Result).Value!;
    }

    [Fact]
    public async Task Services_are_filtered_by_country_and_come_back_in_display_order()
    {
        await Offer(3, "GB", "US");   // Disney+
        await Offer(1, "GB", "US");   // Netflix
        await Offer(5, "US");         // Hulu

        Assert.Equal(["netflix", "disney-plus"], (await ListAsync("GB")).Select(s => s.Slug));
        Assert.Equal(["netflix", "disney-plus", "hulu"], (await ListAsync("us")).Select(s => s.Slug));
        Assert.Empty(await ListAsync("FR"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("USA")]
    public async Task A_missing_or_malformed_country_is_a_validation_problem(string? country)
    {
        await using var ctx = NewContext();
        var result = await CatalogEndpoints.GetStreamingServices(new CatalogService(ctx), country, CancellationToken.None);
        Assert.IsType<ValidationProblem>(result.Result);
    }

    [Fact]
    public async Task Countries_come_back_sorted_by_name()
    {
        await using var ctx = NewContext();
        var names = (await CatalogEndpoints.GetCountries(new CatalogService(ctx), CancellationToken.None)).Value!.Select(c => c.Name).ToArray();
        Assert.Equal(names.Order(StringComparer.Ordinal), names);
    }

    [Fact]
    public async Task Saving_replaces_country_and_services_and_leaves_subtitles_alone()
    {
        await Offer(1, "ZQ");
        await Offer(2, "ZQ");
        await using var ctx = NewContext();
        var accounts = new AccountService(ctx);
        await accounts.SavePreferencesAsync(Sub, new SavePreferencesRequest(Subtitles.English, "ZR"), CancellationToken.None);

        var first = await accounts.SaveServicesAsync(Sub, new SaveServicesRequest("ZQ", [2, 1, 1]), CancellationToken.None);
        Assert.Equal(new short[] { 1, 2 }, first.Value!.ServiceIds);

        var second = await accounts.SaveServicesAsync(Sub, new SaveServicesRequest("zq", [2]), CancellationToken.None);
        Assert.Equal(new short[] { 2 }, second.Value!.ServiceIds);
        Assert.Equal(new short[] { 2 }, (await accounts.GetServicesAsync(Sub, CancellationToken.None)).ServiceIds);

        var profile = await accounts.GetAsync(Sub, CancellationToken.None);
        Assert.Equal("ZQ", profile.HomeCountry);
        Assert.Equal(Subtitles.English, profile.Subtitles);
    }

    [Fact]
    public async Task Skipping_saves_the_country_with_no_services()
    {
        await using var ctx = NewContext();
        var accounts = new AccountService(ctx);

        var result = await accounts.SaveServicesAsync(Sub, new SaveServicesRequest("ZQ", []), CancellationToken.None);

        Assert.Empty(result.Value!.ServiceIds);
        Assert.Equal("ZQ", (await accounts.GetAsync(Sub, CancellationToken.None)).HomeCountry);
    }

    [Fact]
    public async Task A_service_not_offered_in_the_country_is_rejected_and_nothing_is_written()
    {
        await Offer(5, "ZR");   // Hulu is offered in ZR only
        await using var ctx = NewContext();
        var accounts = new AccountService(ctx);

        var result = await accounts.SaveServicesAsync(Sub, new SaveServicesRequest("ZQ", [5]), CancellationToken.None);

        Assert.Contains("serviceIds", result.Errors!.Keys);
        Assert.Empty((await accounts.GetServicesAsync(Sub, CancellationToken.None)).ServiceIds);
        Assert.Null((await accounts.GetAsync(Sub, CancellationToken.None)).HomeCountry);
    }

    [Fact]
    public async Task An_unknown_country_is_rejected()
    {
        await using var ctx = NewContext();
        var result = await new AccountService(ctx)
            .SaveServicesAsync(Sub, new SaveServicesRequest("ZZ", []), CancellationToken.None);

        Assert.Contains("homeCountry", result.Errors!.Keys);
    }

    [Fact]
    public void Every_access_model_round_trips_through_its_database_text()
    {
        foreach (var model in Enum.GetValues<AccessModel>())
            Assert.Equal(model, AccessModelColumn.FromDb(model.ToDb()));
        Assert.Throws<ArgumentOutOfRangeException>(() => AccessModelColumn.FromDb("free"));
    }
}
