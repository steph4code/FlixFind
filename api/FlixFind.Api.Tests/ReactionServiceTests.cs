using System.Security.Claims;
using FlixFind.Api.Reactions;
using FlixFind.Api.Titles;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class ReactionServiceTests(PostgresFixture db) : IAsyncLifetime
{
    private const int FirstTmdbId = 9_200_000;
    private int _nextTmdbId = FirstTmdbId;

    public async Task InitializeAsync()
    {
        await Cleanup();
        // Other test classes reset these tables, so they are created here and left alone after.
        await db.ExecAsync("INSERT INTO catalog.country (code, name) VALUES ('US', 'United States') ON CONFLICT DO NOTHING");
        await db.ExecAsync("INSERT INTO catalog.language (code, english_name) VALUES ('en', 'English') ON CONFLICT DO NOTHING");
    }

    public Task DisposeAsync() => Cleanup();

    private async Task Cleanup()
    {
        await db.ExecAsync($"DELETE FROM catalog.title WHERE tmdb_id >= {FirstTmdbId} AND tmdb_id < {FirstTmdbId + 10_000}");
        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub LIKE 'test-reaction-%'""");
    }

    private FlixFindDbContext NewContext() =>
        new(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);

    private static ClaimsPrincipal Principal(string sub) =>
        new(new ClaimsIdentity([new Claim("sub", sub)], "test"));

    private async Task<long> AddTitleAsync(string name = "A title", bool active = true)
    {
        await using var ctx = NewContext();
        var tmdb = _nextTmdbId++;
        var title = new Title
        {
            Kind = Kind.Tv, TmdbId = tmdb, ImdbId = $"tt{tmdb}", DisplayTitle = name, OriginalTitle = name,
            OriginalLanguage = "en", OriginCountries = ["US"], Status = Title.Statuses.Ended, IsActive = active,
        };
        ctx.Titles.Add(title);
        await ctx.SaveChangesAsync();
        return title.TitleId;
    }

    private async Task<MyReactionsDto> GetAsync(string sub)
    {
        await using var ctx = NewContext();
        return (await ReactionEndpoints.GetReactions(Principal(sub), Service(ctx), CancellationToken.None)).Value!;
    }

    private static ReactionService Service(FlixFindDbContext ctx) => new(ctx, Options.Create(new ReactionOptions()));

    private async Task<Results<Ok<ReactionDto>, ValidationProblem>> SaveAsync(
        string sub, long titleId, Rating? rating, bool didNotFinish = false, bool favorite = false)
    {
        await using var ctx = NewContext();
        return await ReactionEndpoints.SaveReaction(
            titleId, new SaveReactionRequest(rating, didNotFinish, favorite), Principal(sub), Service(ctx), CancellationToken.None);
    }

    private async Task<ReactionDto> SaveOkAsync(string sub, long titleId, Rating? rating, bool didNotFinish = false, bool favorite = false) =>
        Assert.IsType<Ok<ReactionDto>>((await SaveAsync(sub, titleId, rating, didNotFinish, favorite)).Result).Value!;

    private async Task<TitleSummaryDto[]> FavoritesAsync(string sub)
    {
        await using var ctx = NewContext();
        return (await ReactionEndpoints.GetFavorites(Principal(sub), Service(ctx), CancellationToken.None)).Value!;
    }

    private async Task ClearAsync(string sub, long titleId)
    {
        await using var ctx = NewContext();
        Assert.IsType<NoContent>(await ReactionEndpoints.ClearReaction(titleId, Principal(sub), Service(ctx), CancellationToken.None));
    }

    private Task<long> RowCount(string sub) =>
        db.ScalarAsync<long>($"""
            SELECT count(*) FROM account.user_title_reaction r
            JOIN account."user" u ON u.user_id = r.user_id WHERE u.cognito_sub = '{sub}'
            """);

    [Fact]
    public async Task A_person_with_no_reactions_gets_an_empty_list_and_no_account_row()
    {
        var reactions = await GetAsync("test-reaction-none");

        Assert.Empty(reactions.Reactions);
        Assert.Equal(0, await db.ScalarAsync<long>("""SELECT count(*) FROM account."user" WHERE cognito_sub = 'test-reaction-none'"""));
    }

    [Fact]
    public async Task Save_returns_what_was_saved_and_the_list_has_it()
    {
        var title = await AddTitleAsync();

        var saved = await SaveOkAsync("test-reaction-save", title, Rating.Liked);

        Assert.Equal(new ReactionDto(title, Rating.Liked, false, false), saved);
        Assert.Equal([saved], (await GetAsync("test-reaction-save")).Reactions);
    }

    [Fact]
    public async Task A_rating_and_did_not_finish_can_go_together_and_did_not_finish_can_stand_alone()
    {
        var rated = await AddTitleAsync();
        var alone = await AddTitleAsync();

        await SaveOkAsync("test-reaction-both", rated, Rating.Okay, didNotFinish: true);
        await SaveOkAsync("test-reaction-both", alone, null, didNotFinish: true);

        var saved = (await GetAsync("test-reaction-both")).Reactions.ToDictionary(r => r.TitleId);
        Assert.Equal(new ReactionDto(rated, Rating.Okay, true, false), saved[rated]);
        Assert.Equal(new ReactionDto(alone, null, true, false), saved[alone]);
    }

    [Fact]
    public async Task Saving_again_replaces_the_whole_reaction()
    {
        var title = await AddTitleAsync();
        await SaveOkAsync("test-reaction-replace", title, Rating.Liked, didNotFinish: true);

        await SaveOkAsync("test-reaction-replace", title, Rating.Disliked);

        Assert.Equal([new ReactionDto(title, Rating.Disliked, false, false)], (await GetAsync("test-reaction-replace")).Reactions);
        Assert.Equal(1, await RowCount("test-reaction-replace"));
    }

    [Fact]
    public async Task Saving_the_same_reaction_twice_changes_nothing()
    {
        var title = await AddTitleAsync();

        await SaveOkAsync("test-reaction-idem", title, Rating.Okay);
        await SaveOkAsync("test-reaction-idem", title, Rating.Okay);

        Assert.Equal(1, await RowCount("test-reaction-idem"));
    }

    [Fact]
    public async Task The_newest_reaction_comes_first()
    {
        var first = await AddTitleAsync("First");
        var second = await AddTitleAsync("Second");
        await SaveOkAsync("test-reaction-order", first, Rating.Liked);
        await Task.Delay(20);
        await SaveOkAsync("test-reaction-order", second, Rating.Disliked);

        Assert.Equal([second, first], (await GetAsync("test-reaction-order")).Reactions.Select(r => r.TitleId));

        await Task.Delay(20);
        await SaveOkAsync("test-reaction-order", first, Rating.Okay);   // changing one makes it the newest

        Assert.Equal([first, second], (await GetAsync("test-reaction-order")).Reactions.Select(r => r.TitleId));
    }

    [Fact]
    public async Task Clearing_removes_it_and_clearing_nothing_is_fine()
    {
        var title = await AddTitleAsync();
        await SaveOkAsync("test-reaction-clear", title, Rating.Liked);

        await ClearAsync("test-reaction-clear", title);
        await ClearAsync("test-reaction-clear", title);

        Assert.Empty((await GetAsync("test-reaction-clear")).Reactions);
    }

    [Fact]
    public async Task People_do_not_see_or_clear_each_others_reactions()
    {
        var title = await AddTitleAsync();
        await SaveOkAsync("test-reaction-a", title, Rating.Liked);
        await SaveOkAsync("test-reaction-b", title, Rating.Disliked);

        Assert.Equal([Rating.Liked], (await GetAsync("test-reaction-a")).Reactions.Select(r => r.Rating));

        await ClearAsync("test-reaction-a", title);

        Assert.Equal([Rating.Disliked], (await GetAsync("test-reaction-b")).Reactions.Select(r => r.Rating));
    }

    [Fact]
    public async Task A_title_that_does_not_exist_or_is_inactive_is_rejected_and_nothing_is_written()
    {
        var inactive = await AddTitleAsync(active: false);

        foreach (var titleId in new[] { long.MaxValue, inactive })
        {
            var result = await SaveAsync("test-reaction-bad-title", titleId, Rating.Liked);

            Assert.Equal(["titleId"], Assert.IsType<ValidationProblem>(result.Result).ProblemDetails.Errors.Keys);
        }

        Assert.Equal(0, await RowCount("test-reaction-bad-title"));
    }

    [Fact]
    public async Task A_rating_that_is_not_offered_is_rejected()
    {
        var title = await AddTitleAsync();

        var result = await SaveAsync("test-reaction-bad", title, (Rating)99);

        Assert.Equal(["rating"], Assert.IsType<ValidationProblem>(result.Result).ProblemDetails.Errors.Keys);
        Assert.Equal(0, await RowCount("test-reaction-bad"));
    }

    [Fact]
    public async Task A_reaction_that_says_nothing_is_rejected()
    {
        var title = await AddTitleAsync();

        var result = await SaveAsync("test-reaction-empty", title, null);

        Assert.Equal(["rating"], Assert.IsType<ValidationProblem>(result.Result).ProblemDetails.Errors.Keys);
        Assert.Equal(0, await RowCount("test-reaction-empty"));
    }

    [Theory]
    [InlineData(Rating.Okay)]
    [InlineData(Rating.Disliked)]
    [InlineData(null)]
    public async Task Only_a_liked_title_can_be_a_favorite(Rating? rating)
    {
        var title = await AddTitleAsync();

        var result = await SaveAsync("test-reaction-fav-liked", title, rating, didNotFinish: rating is null, favorite: true);

        Assert.Equal(["isFavorite"], Assert.IsType<ValidationProblem>(result.Result).ProblemDetails.Errors.Keys);
        Assert.Equal(0, await RowCount("test-reaction-fav-liked"));
    }

    [Fact]
    public async Task Favorites_are_listed_as_titles_newest_first_and_a_fourth_is_refused()
    {
        var titles = new List<long>();
        for (var i = 0; i < 4; i++) titles.Add(await AddTitleAsync($"Favorite {i}"));
        await SaveOkAsync("test-reaction-favs", titles[0], Rating.Liked, favorite: true);
        await Task.Delay(20);
        await SaveOkAsync("test-reaction-favs", titles[1], Rating.Liked, favorite: true);
        await SaveOkAsync("test-reaction-favs", titles[2], Rating.Liked, favorite: true);

        var refused = await SaveAsync("test-reaction-favs", titles[3], Rating.Liked, favorite: true);

        Assert.Equal(["isFavorite"], Assert.IsType<ValidationProblem>(refused.Result).ProblemDetails.Errors.Keys);
        Assert.Equal(3, (await FavoritesAsync("test-reaction-favs")).Length);
        Assert.Equal(titles[0], (await FavoritesAsync("test-reaction-favs"))[^1].TitleId);
        Assert.False((await GetAsync("test-reaction-favs")).Reactions.Any(r => r.TitleId == titles[3]));
    }

    [Fact]
    public async Task A_favorite_can_be_saved_again_when_the_person_is_at_the_limit_and_can_be_given_up()
    {
        var titles = new List<long>();
        for (var i = 0; i < 4; i++) titles.Add(await AddTitleAsync());
        foreach (var t in titles.Take(3)) await SaveOkAsync("test-reaction-limit", t, Rating.Liked, favorite: true);

        await SaveOkAsync("test-reaction-limit", titles[0], Rating.Liked, didNotFinish: true, favorite: true);   // not a new favorite
        await SaveOkAsync("test-reaction-limit", titles[1], Rating.Liked);                                       // no longer a favorite
        await SaveOkAsync("test-reaction-limit", titles[3], Rating.Liked, favorite: true);                       // room again

        Assert.Equal(3, (await FavoritesAsync("test-reaction-limit")).Length);
    }

    [Fact]
    public async Task Each_person_has_their_own_favorites_allowance()
    {
        var titles = new List<long>();
        for (var i = 0; i < 4; i++) titles.Add(await AddTitleAsync());
        foreach (var t in titles.Take(3)) await SaveOkAsync("test-reaction-own-a", t, Rating.Liked, favorite: true);

        await SaveOkAsync("test-reaction-own-b", titles[3], Rating.Liked, favorite: true);

        Assert.Single(await FavoritesAsync("test-reaction-own-b"));
    }

    [Fact]
    public async Task Concurrent_saves_for_one_title_all_succeed_and_leave_one_row()
    {
        var title = await AddTitleAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
            SaveAsync("test-reaction-race", title, i % 2 == 0 ? Rating.Liked : Rating.Disliked)));

        Assert.All(results, r => Assert.IsType<Ok<ReactionDto>>(r.Result));
        Assert.Equal(1, await RowCount("test-reaction-race"));
    }

    [Fact]
    public async Task Concurrent_favorites_never_pass_the_limit()
    {
        var titles = new List<long>();
        for (var i = 0; i < 6; i++) titles.Add(await AddTitleAsync());
        await SaveOkAsync("test-reaction-race-fav", titles[0], Rating.Okay);   // makes sure the person exists

        var results = await Task.WhenAll(titles.Select(t => SaveAsync("test-reaction-race-fav", t, Rating.Liked, favorite: true)));

        Assert.Equal(3, results.Count(r => r.Result is Ok<ReactionDto>));
        Assert.Equal(3, (await FavoritesAsync("test-reaction-race-fav")).Length);
    }

    [Fact]
    public async Task Deleting_the_person_or_the_title_deletes_the_reaction()
    {
        var kept = await AddTitleAsync();
        var gone = await AddTitleAsync();
        await SaveOkAsync("test-reaction-cascade", kept, Rating.Liked);
        await SaveOkAsync("test-reaction-cascade", gone, Rating.Liked);

        await db.ExecAsync($"DELETE FROM catalog.title WHERE title_id = {gone}");
        Assert.Equal(1, await RowCount("test-reaction-cascade"));

        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub = 'test-reaction-cascade'""");
        Assert.Equal(0, await RowCount("test-reaction-cascade"));
    }
}
