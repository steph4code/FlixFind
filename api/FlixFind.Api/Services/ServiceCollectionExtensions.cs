namespace FlixFind.Api.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the API's business services. Add each new service here.</summary>
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddScoped<AccountService>();
        return services;
    }
}
