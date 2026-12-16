using FlixFind.Api.Common;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Catalog;

/// <summary>Reads the reference catalog (countries, streaming services). Knows nothing about HTTP.</summary>
public sealed class CatalogService(FlixFindDbContext db)
{
    /// <summary>Every country, sorted by name.</summary>
    public Task<CountryDto[]> GetCountriesAsync(CancellationToken ct) =>
        db.Countries.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CountryDto(c.Code, c.Name))
            .ToArrayAsync(ct);

    /// <summary>The services offered in a country, in display order. A missing or malformed code is a validation error.</summary>
    public async Task<ServiceResult<StreamingServiceDto[]>> GetStreamingServicesAsync(string? country, CancellationToken ct)
    {
        var code = country?.Trim().ToUpperInvariant();
        if (code is not { Length: 2 })
            return ServiceResult<StreamingServiceDto[]>.Invalid("country", "Give a two-letter country code, such as GB.");

        var services = await db.StreamingServices.AsNoTracking()
            .Where(s => s.CountryCodes.Contains(code))
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.ServiceId)
            .Select(s => new StreamingServiceDto(s.ServiceId, s.Slug, s.Name, s.AccessModel, s.LogoPath))
            .ToArrayAsync(ct);

        return ServiceResult<StreamingServiceDto[]>.Ok(services);
    }
}
