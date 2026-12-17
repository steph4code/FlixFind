using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;

namespace FlixFind.Import.Embedding;

public static class VoyageServiceCollectionExtensions
{
    /// <summary>Needs CatalogImportOptions to be registered as well (its retry settings are reused).</summary>
    public static IServiceCollection AddVoyage(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<VoyageOptions>()
            .Bind(config.GetSection(VoyageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddTransient<VoyageAuthHandler>();

        // A transient typed client, so it never outlives its pooled handler. Resolve it per use, not into a singleton.
        var client = services.AddHttpClient<IEmbeddingClient, VoyageEmbeddingClient>(http =>
        {
            http.BaseAddress = new Uri("https://api.voyageai.com/v1/");
            http.DefaultRequestHeaders.UserAgent.ParseAdd("FlixFind-catalog-import");
        });
        client.AddResilienceHandler("voyage", (builder, context) =>
        {
            var import = context.ServiceProvider.GetRequiredService<IOptions<CatalogImportOptions>>().Value;
            if (import.MaxRetries == 0) return;
            // The default predicate retries 408, 429 and 5xx.
            builder.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = import.MaxRetries,
                Delay = TimeSpan.FromSeconds(import.RetrySeconds),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldRetryAfterHeader = true,
            });
        });
        client.AddHttpMessageHandler<VoyageAuthHandler>();
        return services;
    }
}
