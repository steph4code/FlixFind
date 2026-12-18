using System.Security.Claims;
using FlixFind.Api.Auth;
using FlixFind.Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FlixFind.Api.Search;

public static class SearchEndpoints
{
    public static IEndpointRouteBuilder MapSearchEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/search", SearchTitles)
            .WithName("SearchTitles")
            .WithSummary("Search for shows and films")
            .WithDescription("Reads what the person typed (\"tv shows like Gossip Girl\", \"Korean thrillers on Netflix, nothing with animal death\"), finds matching titles and returns one page of 20, best first, with what was understood so the client can show it as chips. Signed-in people only, and limited per person because each search costs model calls. The person's saved home country, streaming services, rating, votes, content warnings, subtitles choice and taste always apply (the text can only narrow them), and titles they rated, saw or put on their watchlist are left out unless their settings say otherwise. Kind, youngest viewer and minimum episodes are hard filters.")
            .WithTags("Search")
            .RequireAuthorization()
            .RequireRateLimiting(SearchRateLimit.PolicyName)
            .Produces<SearchResponseDto>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status429TooManyRequests);

        return routes;
    }

    public static async Task<Results<Ok<SearchResponseDto>, ValidationProblem>> SearchTitles(
        SearchRequest request,
        ClaimsPrincipal principal,
        SearchService search,
        CancellationToken ct) =>
        (await search.SearchAsync(principal.GetSub(), request, ct)).ToHttpResult();
}
