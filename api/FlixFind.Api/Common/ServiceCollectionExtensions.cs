using FlixFind.Api.Account;
using FlixFind.Api.Catalog;
using FlixFind.Api.Tags;

namespace FlixFind.Api.Common;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the API's business services. Add each new service here.</summary>
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddScoped<AccountService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<TagService>();
        return services;
    }
}
