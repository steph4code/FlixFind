using Anthropic;
using Microsoft.Extensions.Options;

namespace FlixFind.Ai;

public static class AnthropicServiceCollectionExtensions
{
    /// <summary>Registers <see cref="AnthropicOptions"/> (validated on start) and one shared <see cref="IAnthropicClient"/>.</summary>
    public static IServiceCollection AddAnthropic(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<AnthropicOptions>()
            .Bind(config.GetSection(AnthropicOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IAnthropicClient>(sp =>
            new AnthropicClient { ApiKey = sp.GetRequiredService<IOptions<AnthropicOptions>>().Value.ApiKey });
        return services;
    }
}
