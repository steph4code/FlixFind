using FlixFind.Api.Pairings;
using FlixFind.Api.Account;
using FlixFind.Api.Catalog;
using FlixFind.Api.FilterOptions;
using FlixFind.Api.Reactions;
using FlixFind.Api.Tags;
using FlixFind.Api.Titles;
using FlixFind.Api.Watchlist;

namespace FlixFind.Api.Common;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the API's business services. Add each new service here.</summary>
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddScoped<AccountService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<FilterOptionsService>();
        services.AddScoped<ReactionService>();
        services.AddScoped<TagService>();
        services.AddScoped<WatchlistService>();
        services.AddScoped<PairingService>();

        services.AddMemoryCache();
        services.AddOptions<TitleOptions>()
            .BindConfiguration(TitleOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<ReactionOptions>()
            .BindConfiguration(ReactionOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<TitleService>();
        return services;
    }
}
