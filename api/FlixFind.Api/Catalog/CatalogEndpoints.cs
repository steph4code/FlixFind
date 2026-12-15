using FlixFind.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

    public static async Task<Ok<CountryDto[]>> GetCountries(FlixFindDbContext db, CancellationToken ct) =>
        TypedResults.Ok(await db.Countries.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CountryDto(c.Code, c.Name))
            .ToArrayAsync(ct));

    public static async Task<Results<Ok<StreamingServiceDto[]>, ValidationProblem>> GetStreamingServices(
        FlixFindDbContext db,
        [FromQuery] string? country,
        CancellationToken ct)
    {
        var code = country?.Trim().ToUpperInvariant();
        if (code is not { Length: 2 })
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["country"] = ["Give a two-letter country code, such as GB."],
            });
        }

        var services = await db.StreamingServices.AsNoTracking()
            .Where(s => s.CountryCodes.Contains(code))
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.ServiceId)
            .Select(s => new StreamingServiceDto(s.ServiceId, s.Slug, s.Name, s.AccessModel, s.LogoPath))
            .ToArrayAsync(ct);

        return TypedResults.Ok(services);
    }
}
