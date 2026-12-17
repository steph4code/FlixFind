using Anthropic;
using FlixFind.Data;
using FlixFind.Import.Classification;
using FlixFind.Import.Imdb;
using FlixFind.Import.Matching;
using FlixFind.Import.Pipeline;
using FlixFind.Import.Tmdb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace FlixFind.Import;

public static class ImportServiceCollectionExtensions
{
    public static IServiceCollection AddCatalogImport(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<CatalogImportOptions>()
            .Bind(config.GetSection(CatalogImportOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);

        services.AddSingleton(_ => FlixFindDbOptions.CreateDataSource(GetConnectionString(config)));
        services.AddDbContext<FlixFindDbContext>(o => o.UseFlixFindNpgsql(GetConnectionString(config)));

        // IMDb datasets are for personal, non-commercial use.
        services.AddHttpClient<IDatasetDownloader, ImdbDatasetDownloader>(c =>
        {
            c.BaseAddress = new Uri("https://datasets.imdbws.com/");
            c.DefaultRequestHeaders.UserAgent.ParseAdd("FlixFind-catalog-import");
        });

        services.AddTmdb(config);

        services.AddSingleton<ImdbDatasets>();
        services.AddSingleton<IStagingLoader, NpgsqlStagingLoader>();
        services.AddSingleton<CandidateQueue>();
        services.AddSingleton<TitlePageWriter>();

        services.AddOptions<AnthropicOptions>()
            .Bind(config.GetSection(AnthropicOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<ClassificationOptions>()
            .Bind(config.GetSection(ClassificationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IAnthropicClient>(sp =>
            new AnthropicClient { ApiKey = sp.GetRequiredService<IOptions<AnthropicOptions>>().Value.ApiKey });
        services.AddSingleton<IClassificationClient, AnthropicClassificationClient>();
        services.AddSingleton<ClassificationAudit>();
        services.AddScoped<ClassificationPromptBuilder>();
        services.AddSingleton<ClassificationResultMapper>();

        // Steps run in registration order, each wrapped by the timing decorator.
        services.AddStep<DownloadAndStageStep>();
        services.AddStep<ValidateStagingStep>();
        services.AddStep<BuildCandidatesStep>();
        services.AddStep<SeedReferenceDataStep>();
        services.AddStep<SeedAgeRatingsStep>();
        services.AddStep<RefreshStreamingAvailabilityStep>();
        services.AddStep<RefreshImdbDataStep>();
        services.AddStep<MatchNewTitlesStep>();
        // Collect before submit: each night picks up finished batches, then sends the next ones.
        services.AddStep<CollectClassificationStep>();
        services.AddStep<SubmitClassificationStep>();
        // Last, so it sees the titles this run just collected.
        services.AddStep<SubmitWarningCheckStep>();

        services.AddSingleton<ImportOrchestrator>();
        services.AddSingleton<ICatalogImportJob, CatalogImportJob>();
        return services;
    }

    private static void AddStep<TStep>(this IServiceCollection services) where TStep : class, IImportStep
    {
        services.AddSingleton<TStep>();
        services.AddSingleton<IImportStep>(sp => new TimedImportStep(
            sp.GetRequiredService<TStep>(),
            sp.GetRequiredService<ILogger<TimedImportStep>>(),
            sp.GetRequiredService<TimeProvider>()));
    }

    private static string GetConnectionString(IConfiguration config) =>
        config.GetConnectionString("FlixFind")
        ?? throw new InvalidOperationException("Connection string 'FlixFind' is not set.");
}
