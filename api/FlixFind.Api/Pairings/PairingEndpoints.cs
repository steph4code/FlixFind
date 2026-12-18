using System.Security.Claims;
using FlixFind.Api.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FlixFind.Api.Pairings;

public static class PairingEndpoints
{
    public static IEndpointRouteBuilder MapPairingEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/pairings", GetPairings)
            .RequireAuthorization()
            .WithTags("Pairings")
            .WithName("GetPairings")
            .WithSummary("Get curated pairings")
            .WithDescription("Returns hand-picked \"if you like this, try that\" pairs: a well-known title and a title from another country that gives the same feeling, with one sentence on why. Pairs whose suggested title the person has already reacted to or saved are left out. Each suggested title lists the streaming services that carry it in the person's home country.")
            .Produces<PairingDto[]>()
            .Produces(StatusCodes.Status401Unauthorized);

        return routes;
    }

    public static async Task<Ok<PairingDto[]>> GetPairings(ClaimsPrincipal principal, PairingService pairings, CancellationToken ct) =>
        TypedResults.Ok(await pairings.GetAsync(principal.GetSub(), ct));
}
