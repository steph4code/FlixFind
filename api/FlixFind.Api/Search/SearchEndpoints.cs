using System.Security.Claims;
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
            .WithDescription("Reads what the person typed (\"tv shows like Gossip Girl\", \"Korean thrillers on Netflix, nothing with animal death\"), finds matching titles and returns one page of 20, best first, with what was understood so the client can show it as chips. Open to everyone, limited per IP address because each search costs a model call. A signed-in person's saved home country, rating, votes, streaming services and content warnings apply unless the text says otherwise.")
            .WithTags("Search")
            .AllowAnonymous()
            .RequireRateLimiting(SearchRateLimit.PolicyName)
            .Produces<SearchResponseDto>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status429TooManyRequests);

        return routes;
    }

    public static async Task<Results<Ok<SearchResponseDto>, ValidationProblem>> SearchTitles(
        SearchRequest request,
        ClaimsPrincipal principal,
        SearchService search,
        CancellationToken ct) =>
        (await search.SearchAsync(principal.Identity?.IsAuthenticated == true ? principal.FindFirst("sub")?.Value : null, request, ct))
            .ToHttpResult();
}
