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

        watchlist.MapGet("/titles", GetWatchlistTitles)
            .WithName("GetMyWatchlistTitles")
            .WithSummary("Get my watchlist as cards")
            .WithDescription("Returns the titles the signed-in person saved to watch later, newest first, ready to show: each with when and where it was saved, and the streaming services that carry it in their home country.")
            .Produces<WatchlistTitleDto[]>()
            .Produces(StatusCodes.Status401Unauthorized);

        watchlist.MapPut("/{titleId:long}", AddToWatchlist)
            .WithName("AddToMyWatchlist")
            .WithSummary("Add a title to my watchlist")
            .WithDescription("Saves a title to watch later. The body is optional; send a source to record where the save came from. Repeating a request changes nothing, except that saving a title the person had removed brings it back.")
            .Produces<WatchlistEntryDto>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        watchlist.MapDelete("/{titleId:long}", RemoveFromWatchlist)
            .WithName("RemoveFromMyWatchlist")
            .WithSummary("Remove a title from my watchlist")
            .WithDescription("Takes a title off the watchlist; saving it again brings it back. Succeeds even when it was not there.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized);

        return routes;
    }

    public static async Task<Ok<MyWatchlistDto>> GetWatchlist(ClaimsPrincipal principal, WatchlistService watchlist, CancellationToken ct) =>
        TypedResults.Ok(await watchlist.GetAsync(principal.GetSub(), ct));

    public static async Task<Ok<WatchlistTitleDto[]>> GetWatchlistTitles(ClaimsPrincipal principal, WatchlistService watchlist, CancellationToken ct) =>
        TypedResults.Ok(await watchlist.GetTitlesAsync(principal.GetSub(), ct));

    public static async Task<Results<Ok<WatchlistEntryDto>, ValidationProblem>> AddToWatchlist(
        long titleId, AddToWatchlistRequest? request, ClaimsPrincipal principal, WatchlistService watchlist, CancellationToken ct) =>
        (await watchlist.AddAsync(principal.GetSub(), titleId, request?.Source, ct)).ToHttpResult();

    public static async Task<NoContent> RemoveFromWatchlist(
        long titleId, ClaimsPrincipal principal, WatchlistService watchlist, CancellationToken ct)
    {
        await watchlist.RemoveAsync(principal.GetSub(), titleId, ct);
        return TypedResults.NoContent();
    }
}
