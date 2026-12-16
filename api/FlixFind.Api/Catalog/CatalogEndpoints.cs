using FlixFind.Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FlixFind.Api.Catalog;

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/countries", GetCountries)
            .WithName("GetCountries")
            .WithSummary("List countries")
            .WithDescription("Returns every country a person can pick, sorted by name.")
            .WithTags("Catalog")
            .Produces<CountryDto[]>();

        routes.MapGet("/streaming-services", GetStreamingServices)
            .WithName("GetStreamingServices")
            .WithSummary("List streaming services in a country")
            .WithDescription("Returns the streaming services offered in the given country, in display order. Small enough to return whole, so clients filter it themselves.")
            .WithTags("Catalog")
            .Produces<StreamingServiceDto[]>()
            .ProducesValidationProblem();

        return routes;
    }

    public static async Task<Ok<CountryDto[]>> GetCountries(CatalogService catalog, CancellationToken ct) =>
        TypedResults.Ok(await catalog.GetCountriesAsync(ct));

    public static async Task<Results<Ok<StreamingServiceDto[]>, ValidationProblem>> GetStreamingServices(
        CatalogService catalog,
        [FromQuery] string? country,
        CancellationToken ct) =>
        (await catalog.GetStreamingServicesAsync(country, ct)).ToHttpResult();
}
