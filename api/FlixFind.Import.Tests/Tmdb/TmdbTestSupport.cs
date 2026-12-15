using System.Net;
using System.Text;
using FlixFind.Import;
using FlixFind.Import.Matching;
using FlixFind.Import.Tmdb;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FlixFind.Import.Tests.Tmdb;

/// <summary>Answers every request from a function and counts how many arrived.</summary>
internal sealed class FakeTmdbHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    private int _requests;
    public int Requests => _requests;
    public List<HttpRequestMessage> Seen { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref _requests);
        lock (Seen) Seen.Add(request);
        return Task.FromResult(respond(request));
    }

    public static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    /// <summary>Serves a JSON body per request path, for example "/3/find/tt1"; anything else is a 404.</summary>
    public static FakeTmdbHandler Routes(Dictionary<string, string> routes) =>
        new(req => routes.TryGetValue(req.RequestUri!.AbsolutePath, out var body)
            ? Json(body)
            : new HttpResponseMessage(HttpStatusCode.NotFound));
}

internal sealed class ListLoggerProvider : ILoggerProvider
{
    public List<(LogLevel Level, string Message)> Entries { get; } = [];

    public ILogger CreateLogger(string categoryName) => new ListLogger(this);
    public void Dispose() { }

    private sealed class ListLogger(ListLoggerProvider owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (owner.Entries) owner.Entries.Add((logLevel, formatter(state, exception)));
        }
    }
}

/// <summary>The real TMDB pipeline (retries, rate limiter, auth) on top of a fake network.</summary>
internal sealed class TmdbTestHost : IDisposable
{
    public const string Token = "secret-token-value";

    private readonly ServiceProvider _provider;
    public ListLoggerProvider Logs { get; } = new();
    public FakeTmdbHandler Handler { get; }

    public TmdbTestHost(FakeTmdbHandler handler, int maxRetries = 2, int requestsPerSecond = 40)
    {
        Handler = handler;
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Tmdb:ReadAccessToken"] = Token,
            ["CatalogImport:RetrySeconds"] = "0",
            ["CatalogImport:MaxRetries"] = maxRetries.ToString(),
            ["CatalogImport:RequestsPerSecond"] = requestsPerSecond.ToString(),
        }).Build();

        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Trace).AddProvider(Logs));
        services.AddOptions<CatalogImportOptions>().Bind(config.GetSection(CatalogImportOptions.SectionName));
        services.AddTmdb(config);
        services.AddHttpClient<TmdbClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
        _provider = services.BuildServiceProvider();
    }

    public ITitleMatcher Matcher => _provider.GetRequiredService<ITitleMatcher>();
    public TmdbClient Client => _provider.GetRequiredService<TmdbClient>();

    public void Dispose() => _provider.Dispose();
}

internal static class Samples
{
    public static Candidate Candidate(string imdbId = "tt0000001", string type = "tvSeries") =>
        new(imdbId, type, "Primary title", "Original title", 2016, null, 55, 8.7m, 1000, 3, 30);

    public const string StrangerThings = """
        {"id":66732,"name":"Stranger Things","original_name":"Stranger Things","original_language":"en",
         "overview":"A town, a lab and a lot of trouble.","poster_path":"/p.jpg","backdrop_path":"/b.jpg",
         "first_air_date":"2016-07-15","last_air_date":"2025-12-31","status":"Ended","origin_country":["US"],
         "number_of_seasons":5,"number_of_episodes":42}
        """;

    public const string Parasite = """
        {"id":496243,"title":"Parasite","original_title":"기생충","original_language":"ko","overview":"",
         "poster_path":"/pp.jpg","backdrop_path":null,"release_date":"2019-05-30","status":"Released","runtime":133,
         "origin_country":["KR"],"production_countries":[{"iso_3166_1":"KR","name":"South Korea"}]}
        """;

    public static string Find(int[]? movieIds = null, int[]? tvIds = null) =>
        "{\"movie_results\":[" + Items(movieIds) + "],\"tv_results\":[" + Items(tvIds) + "]}";

    private static string Items(int[]? ids) =>
        string.Join(",", (ids ?? []).Select(i => "{\"id\":" + i + "}"));
}
