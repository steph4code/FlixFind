using System.Security.Claims;
using FlixFind.Api.Reactions;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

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
        return (await ReactionEndpoints.GetReactions(Principal(sub), new ReactionService(ctx), CancellationToken.None)).Value!;
    }

    private async Task<Results<Ok<ReactionDto>, ValidationProblem>> SaveAsync(string sub, long titleId, Reaction reaction)
    {
        await using var ctx = NewContext();
        return await ReactionEndpoints.SaveReaction(titleId, new SaveReactionRequest(reaction), Principal(sub), new ReactionService(ctx), CancellationToken.None);
    }

    private async Task<ReactionDto> SaveOkAsync(string sub, long titleId, Reaction reaction) =>
        Assert.IsType<Ok<ReactionDto>>((await SaveAsync(sub, titleId, reaction)).Result).Value!;

    private async Task ClearAsync(string sub, long titleId)
    {
        await using var ctx = NewContext();
        Assert.IsType<NoContent>(await ReactionEndpoints.ClearReaction(titleId, Principal(sub), new ReactionService(ctx), CancellationToken.None));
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

        var saved = await SaveOkAsync("test-reaction-save", title, Reaction.Liked);

        Assert.Equal(new ReactionDto(title, Reaction.Liked), saved);
        Assert.Equal([new ReactionDto(title, Reaction.Liked)], (await GetAsync("test-reaction-save")).Reactions);
    }

    [Fact]
    public async Task Choosing_another_reaction_replaces_the_last_one()
    {
        var title = await AddTitleAsync();
        await SaveOkAsync("test-reaction-replace", title, Reaction.Liked);

        await SaveOkAsync("test-reaction-replace", title, Reaction.DidNotFinish);

        Assert.Equal([new ReactionDto(title, Reaction.DidNotFinish)], (await GetAsync("test-reaction-replace")).Reactions);
        Assert.Equal(1, await RowCount("test-reaction-replace"));
    }

    [Fact]
    public async Task Saving_the_same_reaction_twice_changes_nothing()
    {
        var title = await AddTitleAsync();

        await SaveOkAsync("test-reaction-idem", title, Reaction.Okay);
        await SaveOkAsync("test-reaction-idem", title, Reaction.Okay);

        Assert.Equal(1, await RowCount("test-reaction-idem"));
    }

    [Fact]
    public async Task The_newest_reaction_comes_first()
    {
        var first = await AddTitleAsync("First");
        var second = await AddTitleAsync("Second");
        await SaveOkAsync("test-reaction-order", first, Reaction.Liked);
        await Task.Delay(20);
        await SaveOkAsync("test-reaction-order", second, Reaction.Disliked);

        Assert.Equal([second, first], (await GetAsync("test-reaction-order")).Reactions.Select(r => r.TitleId));

        await Task.Delay(20);
        await SaveOkAsync("test-reaction-order", first, Reaction.Okay);   // changing one makes it the newest

        Assert.Equal([first, second], (await GetAsync("test-reaction-order")).Reactions.Select(r => r.TitleId));
    }

    [Fact]
    public async Task Every_reaction_can_be_saved()
    {
        foreach (var reaction in Enum.GetValues<Reaction>())
        {
            var title = await AddTitleAsync();
            Assert.Equal(reaction, (await SaveOkAsync("test-reaction-all", title, reaction)).Reaction);
        }

        Assert.Equal(Enum.GetValues<Reaction>().Length, await RowCount("test-reaction-all"));
    }

    [Fact]
    public async Task Clearing_removes_it_and_clearing_nothing_is_fine()
    {
        var title = await AddTitleAsync();
        await SaveOkAsync("test-reaction-clear", title, Reaction.Liked);

        await ClearAsync("test-reaction-clear", title);
        await ClearAsync("test-reaction-clear", title);

        Assert.Empty((await GetAsync("test-reaction-clear")).Reactions);
    }

    [Fact]
    public async Task People_do_not_see_or_clear_each_others_reactions()
    {
        var title = await AddTitleAsync();
        await SaveOkAsync("test-reaction-a", title, Reaction.Liked);
        await SaveOkAsync("test-reaction-b", title, Reaction.Disliked);

        Assert.Equal([Reaction.Liked], (await GetAsync("test-reaction-a")).Reactions.Select(r => r.Reaction));

        await ClearAsync("test-reaction-a", title);

        Assert.Equal([Reaction.Disliked], (await GetAsync("test-reaction-b")).Reactions.Select(r => r.Reaction));
    }

    [Fact]
    public async Task A_title_that_does_not_exist_or_is_inactive_is_rejected_and_nothing_is_written()
    {
        var inactive = await AddTitleAsync(active: false);

        foreach (var titleId in new[] { long.MaxValue, inactive })
        {
            var result = await SaveAsync("test-reaction-bad-title", titleId, Reaction.Liked);

            Assert.Equal(["titleId"], Assert.IsType<ValidationProblem>(result.Result).ProblemDetails.Errors.Keys);
        }

        Assert.Equal(0, await RowCount("test-reaction-bad-title"));
    }

    [Fact]
    public async Task A_reaction_that_is_not_offered_is_rejected()
    {
        var title = await AddTitleAsync();

        var result = await SaveAsync("test-reaction-bad", title, (Reaction)99);

        Assert.Equal(["reaction"], Assert.IsType<ValidationProblem>(result.Result).ProblemDetails.Errors.Keys);
        Assert.Equal(0, await RowCount("test-reaction-bad"));
    }

    [Fact]
    public async Task Concurrent_saves_for_one_title_all_succeed_and_leave_one_row()
    {
        var title = await AddTitleAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
            SaveAsync("test-reaction-race", title, i % 2 == 0 ? Reaction.Liked : Reaction.Disliked)));

        Assert.All(results, r => Assert.IsType<Ok<ReactionDto>>(r.Result));
        Assert.Equal(1, await RowCount("test-reaction-race"));
    }

    [Fact]
    public async Task Deleting_the_person_or_the_title_deletes_the_reaction()
    {
        var kept = await AddTitleAsync();
        var gone = await AddTitleAsync();
        await SaveOkAsync("test-reaction-cascade", kept, Reaction.Liked);
        await SaveOkAsync("test-reaction-cascade", gone, Reaction.Liked);

        await db.ExecAsync($"DELETE FROM catalog.title WHERE title_id = {gone}");
        Assert.Equal(1, await RowCount("test-reaction-cascade"));

        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub = 'test-reaction-cascade'""");
        Assert.Equal(0, await RowCount("test-reaction-cascade"));
    }
}
