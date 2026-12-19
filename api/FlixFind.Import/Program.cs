// Catalog import. Run `dotnet run -- --help` for the commands: stage, match, classify, collect, embed, enrich, pairings, nightly.
using System.CommandLine;
using FlixFind.Import;
using FlixFind.Import.Classification;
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

var root = ImportCommands.Build(async (request, ct) =>
{
    try
    {
        // The host is never started, so run the ValidateOnStart checks by hand.
        host.Services.GetRequiredService<IStartupValidator>().Validate();

        var classification = host.Services.GetRequiredService<IOptions<ClassificationOptions>>().Value;
        if (request.Check(classification) is { } problem)
        {
            logger.LogError("{Problem}", problem);
            return 1;
        }

        if (request.Spends && !ImportConfirmation.Confirm(Describe(request, host.Services), request.Yes, !Console.IsInputRedirected, Console.In, Console.Out))
        {
            Console.WriteLine("Nothing was sent.");
            return 1;
        }

        var job = host.Services.GetRequiredService<ICatalogImportJob>();
        var stats = await job.RunAsync(request, ct);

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
});

return await root.Parse(args).InvokeAsync(cancellationToken: default);

// What a step that costs money is about to do, in words, for the confirmation question.
static string Describe(ImportRequest request, IServiceProvider services)
{
    var parts = new List<string>();
    if (request.Groups.Contains(ImportGroup.Classification))
    {
        var options = services.GetRequiredService<IOptions<ClassificationOptions>>().Value;
        var count = request.ClassifyCount ?? options.MaxTitlesPerRun;
        var except = request.ExcludeCountry is { } country ? $", leaving out {country}" : "";
        var only = request.Kind switch { FlixFind.Data.Entities.Kind.Tv => ", series only", FlixFind.Data.Entities.Kind.Movie => ", movies only", _ => "" };
        parts.Add($"Send up to {count:N0} titles to Anthropic to be classified on {options.Model}{except}{only}");
    }
    if (request.Groups.Contains(ImportGroup.Embedding))
    {
        var options = services.GetRequiredService<IOptions<FlixFind.Ai.Embedding.VoyageOptions>>().Value;
        parts.Add($"Embed up to {request.EmbedCount ?? options.MaxTitlesPerRun:N0} titles with Voyage {options.Model}");
    }
    return string.Join(", and ", parts);
}
