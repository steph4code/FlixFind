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
            .WithDescription("Returns active tags in display order, optionally limited to one type (mood, theme, setting, era, pace, contentWarning, format or reception).")
            .WithTags("Tags")
            .Produces<TagDto[]>()
            .ProducesValidationProblem();

        return routes;
    }

    public static async Task<Results<Ok<TagDto[]>, ValidationProblem>> GetTags(
        TagService tags,
        [FromQuery] string? type,
        CancellationToken ct) =>
        (await tags.GetTagsAsync(type, ct)).ToHttpResult();
}
