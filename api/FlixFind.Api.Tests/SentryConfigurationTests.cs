using FlixFind.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sentry.AspNetCore;
using Sentry.Extensibility;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class SentryConfigurationTests(PostgresFixture db)
{
    [Fact]
    public void Without_a_dsn_sentry_stays_off_and_the_api_still_starts()
    {
        // Set empty on purpose: a developer's user-secrets may hold a real DSN.
        using var factory = new TestApiFactory(db).WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["Sentry:Dsn"] = "" })));

        var options = factory.Services.GetRequiredService<IOptions<SentryAspNetCoreOptions>>().Value;

        Assert.True(string.IsNullOrEmpty(options.Dsn));
    }

    [Fact]
    public void Sentry_is_set_up_to_send_nothing_personal()
    {
        using var factory = new TestApiFactory(db).WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Sentry:Dsn"] = "https://key@o0.ingest.sentry.io/0",
            })));

        var options = factory.Services.GetRequiredService<IOptions<SentryAspNetCoreOptions>>().Value;

        Assert.Equal("https://key@o0.ingest.sentry.io/0", options.Dsn);
        Assert.False(options.SendDefaultPii);
        Assert.Equal(RequestSize.None, options.MaxRequestBodySize);
        Assert.Equal(0, options.TracesSampleRate);
        Assert.Equal(LogLevel.Warning, options.MinimumBreadcrumbLevel);
    }
}
