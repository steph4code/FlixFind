using Microsoft.Extensions.Options;

namespace FlixFind.Api.Search;

public static class SearchServiceCollectionExtensions
{
    /// <summary>Registers the search text parser. <c>AddAnthropic</c> supplies the client; the API key never goes in a file.</summary>
    public static IServiceCollection AddSearch(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<SearchOptions>()
            .Bind(config.GetSection(SearchOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddMemoryCache();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISearchIntentClient, AnthropicSearchIntentClient>();
        services.AddSingleton<IWhyClient, AnthropicWhyClient>();
        services.AddSingleton<SearchIntentMapper>();
        services.AddScoped<ISearchVocabularyProvider, SearchVocabularyProvider>();
        services.AddScoped<SearchIntentParser>();
        services.AddScoped<WhyService>();
        services.AddScoped<SearchRunRecorder>();
        services.AddScoped<SearchRequestValidator>();
        services.AddScoped<ViewerProfileLoader>();
        services.AddScoped<ReferenceTitleResolver>();
        services.AddScoped<SearchFilter>();
        services.AddScoped<TasteReranker>();
        services.AddScoped<SearchRanker>();
        services.AddScoped<SearchService>();
        services.AddSearchRateLimiter();
        return services;
    }
}
