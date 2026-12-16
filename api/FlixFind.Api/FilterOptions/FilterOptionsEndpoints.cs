using Microsoft.AspNetCore.Http.HttpResults;

namespace FlixFind.Api.FilterOptions;

public static class FilterOptionsEndpoints
{
    public static IEndpointRouteBuilder MapFilterOptionsEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/filter-options", GetFilterOptions)
            .WithName("GetFilterOptions")
            .WithSummary("List the choices for the filters form")
            .WithDescription("Returns the age bands, rating, vote and episode thresholds, and content warnings the filters form offers, so one request fills the whole form.")
            .WithTags("Filter options")
            .Produces<FilterOptionsDto>();

        return routes;
    }

    public static async Task<Ok<FilterOptionsDto>> GetFilterOptions(FilterOptionsService options, CancellationToken ct) =>
        TypedResults.Ok(await options.GetAsync(ct));
}
