using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
        FlixFindDbContext db,
        [FromQuery] string? type,
        CancellationToken ct)
    {
        var query = db.Tags.AsNoTracking().Where(t => t.IsActive);
        if (!string.IsNullOrWhiteSpace(type))
        {
            // Parsed by hand: built-in enum binding is case-sensitive and would reject "mood".
            var wanted = Enum.GetValues<TagType>().Cast<TagType?>()
                .FirstOrDefault(t => string.Equals(t.ToString(), type, StringComparison.OrdinalIgnoreCase));
            if (wanted is null)
            {
                var valid = string.Join(", ", Enum.GetNames<TagType>().Select(n => char.ToLowerInvariant(n[0]) + n[1..]));
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["type"] = [$"Unknown tag type '{type}'. Use one of: {valid}."],
                });
            }
            query = query.Where(t => t.TagType == wanted);
        }

        var tags = await query
            .OrderBy(t => t.TagType)
            .ThenBy(t => t.SortOrder)
            .ThenBy(t => t.TagId)
            .Select(t => new TagDto(t.Slug, t.TagType, t.Label))
            .ToArrayAsync(ct);

        return TypedResults.Ok(tags);
    }
}
