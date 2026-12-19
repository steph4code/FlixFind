using System.Security.Claims;
using FlixFind.Api.Pairings;
using FlixFind.Api.Reactions;
using FlixFind.Api.Watchlist;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class PairingServiceTests(PostgresFixture db) : IAsyncLifetime
{
    private const int FirstTmdbId = 9_400_000;
    private int _nextTmdbId = FirstTmdbId;

    public async Task InitializeAsync()
    {
        await Cleanup();
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('US', 'United States') ON CONFLICT DO NOTHING");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
    }

    public Task DisposeAsync() => Cleanup();

    private async Task Cleanup()
    {
        await db.ExecAsync($"""
            DELETE FROM catalog.curated_pairing WHERE liked_title_id IN
                (SELECT title_id FROM catalog.title WHERE tmdb_id >= {FirstTmdbId} AND tmdb_id < {FirstTmdbId + 10_000})
            """);
        await db.ExecAsync($"DELETE FROM catalog.title WHERE tmdb_id >= {FirstTmdbId} AND tmdb_id < {FirstTmdbId + 10_000}");
        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub LIKE 'test-pairing-%'""");
    }

    private FlixFindDbContext NewContext() =>
        new(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);

    private static ClaimsPrincipal Principal(string sub) =>
        new(new ClaimsIdentity([new Claim("sub", sub)], "test"));

    private async Task<long> AddTitleAsync(bool active = true)
    {
        await using var ctx = NewContext();
        var tmdb = _nextTmdbId++;
        var title = new Title
        {
            Kind = Kind.Tv, TmdbId = tmdb, ImdbId = $"tt{tmdb}", DisplayTitle = $"Title {tmdb}", OriginalTitle = $"Title {tmdb}",
            OriginalLanguage = "en", OriginCountries = ["US"], Status = Title.Statuses.Ended, IsActive = active,
        };
        ctx.Titles.Add(title);
        await ctx.SaveChangesAsync();
        return title.TitleId;
    }

    private async Task<int> AddPairingAsync(long liked, long recommended, bool active = true)
    {
        await using var ctx = NewContext();
        var pairing = new CuratedPairing { LikedTitleId = liked, RecommendedTitleId = recommended, Reason = "Same feeling.", IsActive = active };
        ctx.CuratedPairings.Add(pairing);
        await ctx.SaveChangesAsync();
        return pairing.PairingId;
    }

    private async Task<PairingDto[]> GetAsync(string sub)
    {
        await using var ctx = NewContext();
        return (await PairingEndpoints.GetPairings(Principal(sub), new PairingService(ctx), CancellationToken.None)).Value!;
    }

    [Fact]
    public async Task Returns_active_pairs_with_both_titles()
    {
        var liked = await AddTitleAsync();
        var recommended = await AddTitleAsync();
        var id = await AddPairingAsync(liked, recommended);

        var result = (await GetAsync("test-pairing-a")).Single(p => p.PairingId == id);

        Assert.Equal("Same feeling.", result.Reason);
        Assert.Equal(liked, result.Liked.TitleId);
        Assert.Equal(recommended, result.Recommended.TitleId);
        Assert.Empty(result.Recommended.ServiceSlugs);
    }

    [Fact]
    public async Task Leaves_out_inactive_pairs_and_pairs_with_an_inactive_title()
    {
        var liked = await AddTitleAsync();
        var gone = await AddTitleAsync(active: false);
        var recommended = await AddTitleAsync();
        var inactivePair = await AddPairingAsync(liked, recommended, active: false);
        var goneTitlePair = await AddPairingAsync(liked, gone);

        var ids = (await GetAsync("test-pairing-b")).Select(p => p.PairingId);

        Assert.DoesNotContain(inactivePair, ids);
        Assert.DoesNotContain(goneTitlePair, ids);
    }

    [Fact]
    public async Task Leaves_out_a_pair_whose_suggestion_was_reacted_to_or_saved()
    {
        var liked = await AddTitleAsync();
        var rated = await AddTitleAsync();
        var saved = await AddTitleAsync();
        var ratedPair = await AddPairingAsync(liked, rated);
        var savedPair = await AddPairingAsync(liked, saved);
        const string sub = "test-pairing-c";

        await using (var ctx = NewContext())
        {
            var reactions = new ReactionService(ctx, Options.Create(new ReactionOptions()));
            await reactions.SaveAsync(sub, rated, new SaveReactionRequest(Rating.Liked), CancellationToken.None);
        }
        await using (var ctx = NewContext())
            await new WatchlistService(ctx).AddAsync(sub, saved, null, CancellationToken.None);

        var ids = (await GetAsync(sub)).Select(p => p.PairingId);

        Assert.DoesNotContain(ratedPair, ids);
        Assert.DoesNotContain(savedPair, ids);
    }

    [Fact]
    public async Task Lists_the_services_in_the_persons_home_country()
    {
        var liked = await AddTitleAsync();
        var recommended = await AddTitleAsync();
        var id = await AddPairingAsync(liked, recommended);
        const string sub = "test-pairing-d";
        await using (var ctx = NewContext())
            await new WatchlistService(ctx).AddAsync(sub, liked, null, CancellationToken.None); // creates the user
        await db.ExecAsync($"""UPDATE account."user" SET home_country = 'US' WHERE cognito_sub = '{sub}'""");
        var serviceId = await db.ScalarAsync<short>("SELECT service_id FROM avail.streaming_service WHERE slug = 'netflix'");
        await using (var ctx = NewContext())
        {
            ctx.TitleProviders.Add(new TitleProvider { TitleId = recommended, Country = "US", ServiceId = serviceId, FirstSeen = new DateOnly(2024, 1, 1) });
            await ctx.SaveChangesAsync();
        }

        var result = (await GetAsync(sub)).Single(p => p.PairingId == id);

        Assert.Equal(["netflix"], result.Recommended.ServiceSlugs);
    }

    private async Task<PairingDto[]> GetFeaturedAsync(string? country = null)
    {
        await using var ctx = NewContext();
        return (await PairingEndpoints.GetFeaturedPairings(new PairingService(ctx), country, CancellationToken.None)).Value!;
    }

    [Fact]
    public async Task Featured_pairs_are_the_active_pairs_without_streaming_services()
    {
        var liked = await AddTitleAsync();
        var recommended = await AddTitleAsync();
        var gone = await AddTitleAsync(active: false);
        var id = await AddPairingAsync(liked, recommended);
        var goneTitlePair = await AddPairingAsync(liked, gone);
        var serviceId = await db.ScalarAsync<short>("SELECT service_id FROM avail.streaming_service WHERE slug = 'netflix'");
        await using (var ctx = NewContext())
        {
            ctx.TitleProviders.Add(new TitleProvider { TitleId = recommended, Country = "US", ServiceId = serviceId, FirstSeen = new DateOnly(2024, 1, 1) });
            await ctx.SaveChangesAsync();
        }

        var result = await GetFeaturedAsync();

        Assert.Empty(result.Single(p => p.PairingId == id).Recommended.ServiceSlugs);
        Assert.DoesNotContain(goneTitlePair, result.Select(p => p.PairingId));
    }

    [Theory]
    [InlineData("us", true)]
    [InlineData("US", true)]
    [InlineData("USA", false)]
    [InlineData("1", false)]
    public async Task Featured_pairs_list_the_services_in_a_named_country(string country, bool listed)
    {
        var liked = await AddTitleAsync();
        var recommended = await AddTitleAsync();
        var id = await AddPairingAsync(liked, recommended);
        var serviceId = await db.ScalarAsync<short>("SELECT service_id FROM avail.streaming_service WHERE slug = 'netflix'");
        await using (var ctx = NewContext())
        {
            ctx.TitleProviders.Add(new TitleProvider { TitleId = recommended, Country = "US", ServiceId = serviceId, FirstSeen = new DateOnly(2024, 1, 1) });
            await ctx.SaveChangesAsync();
        }

        var result = (await GetFeaturedAsync(country)).Single(p => p.PairingId == id);

        Assert.Equal(listed ? ["netflix"] : [], result.Recommended.ServiceSlugs);
    }

    [Fact]
    public async Task Featured_pairs_keep_a_pair_the_person_would_not_be_offered()
    {
        var liked = await AddTitleAsync();
        var rated = await AddTitleAsync();
        var id = await AddPairingAsync(liked, rated);
        const string sub = "test-pairing-e";
        await using (var ctx = NewContext())
        {
            var reactions = new ReactionService(ctx, Options.Create(new ReactionOptions()));
            await reactions.SaveAsync(sub, rated, new SaveReactionRequest(Rating.Liked), CancellationToken.None);
        }

        Assert.DoesNotContain(id, (await GetAsync(sub)).Select(p => p.PairingId));
        Assert.Contains(id, (await GetFeaturedAsync()).Select(p => p.PairingId));
    }
}
