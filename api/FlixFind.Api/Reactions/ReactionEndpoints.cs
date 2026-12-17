using System.Security.Claims;
using FlixFind.Api.Auth;
using FlixFind.Api.Common;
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
            .WithDescription("Returns what the signed-in person thinks of each title they have reacted to, newest first: liked, okay, disliked, didNotFinish or didNotWatch.")
            .Produces<MyReactionsDto>()
            .Produces(StatusCodes.Status401Unauthorized);

        reactions.MapPut("/{titleId:long}", SaveReaction)
            .WithName("SaveMyReaction")
            .WithSummary("Save my reaction to a title")
            .WithDescription("Sets what the person thinks of a title, replacing any reaction they had to it, so repeating a request changes nothing. Searches leave out titles they liked, found okay, disliked or did not want to watch, and steer toward what they liked.")
            .Produces<ReactionDto>()
            .ProducesValidationProblem()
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
