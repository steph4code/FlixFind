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

        routes.MapGet("/pairings/featured", GetFeaturedPairings)
            .AllowAnonymous()
            .WithTags("Pairings")
            .WithName("GetFeaturedPairings")
            .WithSummary("Get curated pairings for visitors")
            .WithDescription("Returns the same hand-picked \"if you like this, try that\" pairs for someone who is not signed in. Nothing is left out for the person. Streaming services are listed only when a two-letter country code is given, because a visitor has no saved home country to look them up in.")
            .Produces<PairingDto[]>();

        return routes;
    }

    public static async Task<Ok<PairingDto[]>> GetPairings(ClaimsPrincipal principal, PairingService pairings, CancellationToken ct) =>
        TypedResults.Ok(await pairings.GetAsync(principal.GetSub(), ct));

    public static async Task<Ok<PairingDto[]>> GetFeaturedPairings(PairingService pairings, string? country, CancellationToken ct) =>
        TypedResults.Ok(await pairings.GetFeaturedAsync(country, ct));
}
