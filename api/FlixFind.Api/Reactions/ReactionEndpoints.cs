using System.Security.Claims;
using FlixFind.Api.Auth;
using FlixFind.Api.Common;
using FlixFind.Api.Titles;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FlixFind.Api.Reactions;

public static class ReactionEndpoints
{
    public static IEndpointRouteBuilder MapReactionEndpoints(this IEndpointRouteBuilder routes)
    {
        var reactions = routes.MapGroup("/account/reactions")
            .RequireAuthorization()
            .WithTags("Reactions");

        reactions.MapGet("/", GetReactions)
            .WithName("GetMyReactions")
            .WithSummary("Get my reactions")
            .WithDescription("Returns what the signed-in person thinks of each title they have reacted to, newest first: a rating (liked, okay or disliked), whether they did not finish it, and whether it is a favorite.")
            .Produces<MyReactionsDto>()
            .Produces(StatusCodes.Status401Unauthorized);

        reactions.MapPut("/{titleId:long}", SaveReaction)
            .WithName("SaveMyReaction")
            .WithSummary("Save my reaction to a title")
            .WithDescription("Sets what the person thinks of a title, replacing any reaction they had to it, so repeating a request changes nothing. Send a rating, did-not-finish, or both; a favorite must be liked, and only a few titles can be favorites. Searches leave out rated titles, and steer toward what they liked, loved most of all.")
            .Produces<ReactionDto>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        routes.MapGet("/account/favorites", GetFavorites)
            .RequireAuthorization()
            .WithTags("Reactions")
            .WithName("GetMyFavorites")
            .WithSummary("Get my favorites")
            .WithDescription("Returns the titles the signed-in person marked as favorites, newest first, ready to show.")
            .Produces<TitleSummaryDto[]>()
            .Produces(StatusCodes.Status401Unauthorized);

        reactions.MapDelete("/{titleId:long}", ClearReaction)
            .WithName("ClearMyReaction")
            .WithSummary("Clear my reaction to a title")
            .WithDescription("Removes the person's reaction to a title. Succeeds even when they had none.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized);

        return routes;
    }

    public static async Task<Ok<MyReactionsDto>> GetReactions(ClaimsPrincipal principal, ReactionService reactions, CancellationToken ct) =>
        TypedResults.Ok(await reactions.GetAsync(principal.GetSub(), ct));

    public static async Task<Ok<TitleSummaryDto[]>> GetFavorites(ClaimsPrincipal principal, ReactionService reactions, CancellationToken ct) =>
        TypedResults.Ok(await reactions.GetFavoritesAsync(principal.GetSub(), ct));

    public static async Task<Results<Ok<ReactionDto>, ValidationProblem>> SaveReaction(
        long titleId,
        SaveReactionRequest request,
        ClaimsPrincipal principal,
        ReactionService reactions,
        CancellationToken ct) =>
        (await reactions.SaveAsync(principal.GetSub(), titleId, request, ct)).ToHttpResult();

    public static async Task<NoContent> ClearReaction(
        long titleId,
        ClaimsPrincipal principal,
        ReactionService reactions,
        CancellationToken ct)
    {
        await reactions.ClearAsync(principal.GetSub(), titleId, ct);
        return TypedResults.NoContent();
    }
}
