using FlixFind.Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FlixFind.Api.Tags;

public static class TagEndpoints
{
    public static IEndpointRouteBuilder MapTagEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/tags", GetTags)
            .WithName("GetTags")
            .WithSummary("List active tags")
            .WithDescription("Returns active tags in display order, optionally limited to one category by slug (for example emotional_register, settings or themes).")
            .WithTags("Tags")
            .Produces<TagDto[]>()
            .ProducesValidationProblem();

        return routes;
    }

    public static async Task<Results<Ok<TagDto[]>, ValidationProblem>> GetTags(
        TagService tags,
        [FromQuery] string? category,
        CancellationToken ct) =>
        (await tags.GetTagsAsync(category, ct)).ToHttpResult();
}
