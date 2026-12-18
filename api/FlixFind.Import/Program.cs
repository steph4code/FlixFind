// Catalog import. Usage: `dotnet run -- [--limit N] [--classify-limit N] [--classify-exclude-country XX] [--force-download] [--skip-imdb] [--skip-tmdb] [--skip-classification] [--skip-embedding] [--skip-pairings] [--only-pairings]`
using FlixFind.Import;
using FlixFind.Import.Pipeline;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

var settings = new HostApplicationBuilderSettings
{
    EnvironmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? Environments.Production,
    ContentRootPath = AppContext.BaseDirectory,
};
var builder = Host.CreateApplicationBuilder(settings);
builder.Services.AddCatalogImport(builder.Configuration);

// A plain host: never started, so no hosted services and no web server.
using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Import");

if (!ImportArguments.IsValid(args))
{
    logger.LogError(ImportArguments.Usage);
    return 1;
}

try
{
    // The host is never started, so run the ValidateOnStart checks by hand.
    host.Services.GetRequiredService<IStartupValidator>().Validate();

    var limit = ImportArguments.ReadLimit(args);
    var classifyLimit = ImportArguments.ReadClassifyLimit(args);
    var classifyExcludeCountry = ImportArguments.ReadClassifyExcludeCountry(args);
    var forceDownload = ImportArguments.ReadForceDownload(args);
    var skip = ImportArguments.ReadSkipped(args);
    if (skip.Count > 0)
        logger.LogInformation("Skipping: {Flags}", string.Join(" ", skip.Order().Select(ImportGroups.Flag)));

    using var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
    };

    var job = host.Services.GetRequiredService<ICatalogImportJob>();
    var stats = await job.RunAsync(limit, classifyLimit, classifyExcludeCountry, forceDownload, skip, cts.Token);

    Console.WriteLine();
    Console.WriteLine("Import summary");
    Console.WriteLine(stats.Describe());
    return 0;
}
catch (OperationCanceledException)
{
    logger.LogWarning("Cancelled.");
    return 1;
}
catch (Exception ex)
{
    logger.LogError(ex, "Import failed: {Message}", ex.Message);
    return 1;
}
