using System.Security.Claims;
using FlixFind.Api.Auth;
using FlixFind.Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FlixFind.Api.Watchlist;

public static class WatchlistEndpoints
{
    public static IEndpointRouteBuilder MapWatchlistEndpoints(this IEndpointRouteBuilder routes)
    {
        var watchlist = routes.MapGroup("/account/watchlist")
            .RequireAuthorization()
            .WithTags("Watchlist");

        watchlist.MapGet("/", GetWatchlist)
            .WithName("GetMyWatchlist")
            .WithSummary("Get my watchlist")
            .WithDescription("Returns the ids of the titles the signed-in person saved to watch later, newest first.")
            .Produces<MyWatchlistDto>()
            .Produces(StatusCodes.Status401Unauthorized);

        watchlist.MapPut("/{titleId:long}", AddToWatchlist)
            .WithName("AddToMyWatchlist")
            .WithSummary("Add a title to my watchlist")
            .WithDescription("Saves a title to watch later. Repeating a request changes nothing.")
            .Produces<WatchlistEntryDto>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        watchlist.MapDelete("/{titleId:long}", RemoveFromWatchlist)
            .WithName("RemoveFromMyWatchlist")
            .WithSummary("Remove a title from my watchlist")
            .WithDescription("Takes a title off the watchlist. Succeeds even when it was not there.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized);

        return routes;
    }

    public static async Task<Ok<MyWatchlistDto>> GetWatchlist(ClaimsPrincipal principal, WatchlistService watchlist, CancellationToken ct) =>
        TypedResults.Ok(await watchlist.GetAsync(principal.GetSub(), ct));

    public static async Task<Results<Ok<WatchlistEntryDto>, ValidationProblem>> AddToWatchlist(
        long titleId, ClaimsPrincipal principal, WatchlistService watchlist, CancellationToken ct) =>
        (await watchlist.AddAsync(principal.GetSub(), titleId, ct)).ToHttpResult();

    public static async Task<NoContent> RemoveFromWatchlist(
        long titleId, ClaimsPrincipal principal, WatchlistService watchlist, CancellationToken ct)
    {
        await watchlist.RemoveAsync(principal.GetSub(), titleId, ct);
        return TypedResults.NoContent();
    }
}
