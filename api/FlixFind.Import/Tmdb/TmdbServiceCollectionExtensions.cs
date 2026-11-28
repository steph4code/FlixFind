using FlixFind.Import.Matching;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;

namespace FlixFind.Import.Tmdb;

public static class TmdbServiceCollectionExtensions
{
    /// <summary>Needs CatalogImportOptions to be registered as well.</summary>
    public static IServiceCollection AddTmdb(this IServiceCollection services, IConfiguration config)
    {
        // TMDB data is for non-commercial use; the credit text lives in the site footer.
        services.AddOptions<TmdbOptions>()
            .Bind(config.GetSection(TmdbOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(sp =>
            new TmdbRateLimiter(sp.GetRequiredService<IOptions<CatalogImportOptions>>().Value.RequestsPerSecond));
        services.AddTransient<RateLimitingHandler>();
        services.AddTransient<TmdbAuthHandler>();

        // Handlers run in the order added: retries wrap the limiter, so every retry waits for a token too.
        var client = services.AddHttpClient<TmdbClient>(http =>
        {
            http.BaseAddress = new Uri("https://api.themoviedb.org/3/");
            http.DefaultRequestHeaders.UserAgent.ParseAdd("FlixFind-catalog-import");
        });
        client.AddResilienceHandler("tmdb", (builder, context) =>
            {
                var import = context.ServiceProvider.GetRequiredService<IOptions<CatalogImportOptions>>().Value;
                if (import.MaxRetries == 0) return;
                builder.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = import.MaxRetries,
                    Delay = TimeSpan.FromSeconds(import.RetrySeconds),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    ShouldRetryAfterHeader = true,
                });
            });
        client.AddHttpMessageHandler<RateLimitingHandler>();
        client.AddHttpMessageHandler<TmdbAuthHandler>();

        // Transient: the typed client must not outlive its pooled handler.
        services.AddTransient<ITitleMatcher, TmdbFindMatcher>();
        return services;
    }
}
