using Sentry.Extensibility;

namespace FlixFind.Api.Monitoring;

public static class SentryExtensions
{
    /// <summary>
    /// Reports unhandled errors to Sentry. The DSN comes from "Sentry:Dsn" (user-secrets locally, the Sentry__Dsn
    /// environment variable in production); without one the SDK stays off. Nothing personal is sent: no default PII,
    /// no request bodies, no tracing, and only warnings and above as breadcrumbs, since logs can hold search text.
    /// </summary>
    public static WebApplicationBuilder UseFlixFindSentry(this WebApplicationBuilder builder)
    {
        builder.WebHost.UseSentry(o =>
        {
            o.Dsn = builder.Configuration["Sentry:Dsn"] ?? "";
            o.Environment = builder.Environment.EnvironmentName;
            o.SendDefaultPii = false;
            o.MaxRequestBodySize = RequestSize.None;
            o.TracesSampleRate = 0;
            o.MinimumBreadcrumbLevel = LogLevel.Warning;
        });
        return builder;
    }
}
