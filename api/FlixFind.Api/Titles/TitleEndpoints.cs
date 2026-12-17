using FlixFind.Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FlixFind.Api.Titles;

public static class TitleEndpoints
{
    public static IEndpointRouteBuilder MapTitleEndpoints(this IEndpointRouteBuilder routes)
    {
        var titles = routes.MapGroup("/titles")
            .RequireAuthorization()
            .WithTags("Titles");

        titles.MapGet("/lookup", LookupTitles)
            .WithName("LookupTitles")
            .WithSummary("Find titles by name")
            .WithDescription("Returns up to 10 active shows and films whose name contains the text, names that start with it first, then the most voted. For a type-ahead; it does not read the text as a search request. The text needs at least 2 characters.")
            .Produces<TitleSummaryDto[]>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        titles.MapGet("/taste-suggestions", GetTasteSuggestions)
            .WithName("GetTasteSuggestions")
            .WithSummary("Get well-known titles to rate")
            .WithDescription("Returns a short, international set of well-known shows and films for a person to say what they thought of. The same set for everyone for about an hour.")
            .Produces<TitleSummaryDto[]>()
            .Produces(StatusCodes.Status401Unauthorized);

        return routes;
    }

    public static async Task<Results<Ok<TitleSummaryDto[]>, ValidationProblem>> LookupTitles(
        TitleService titles,
        [FromQuery] string? q,
        [FromQuery] int? limit,
        CancellationToken ct) =>
        (await titles.LookupAsync(q, limit, ct)).ToHttpResult();

    public static async Task<Ok<TitleSummaryDto[]>> GetTasteSuggestions(TitleService titles, CancellationToken ct) =>
        TypedResults.Ok(await titles.GetTasteSuggestionsAsync(ct));
}
