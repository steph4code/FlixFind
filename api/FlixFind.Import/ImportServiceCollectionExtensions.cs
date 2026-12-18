using FlixFind.Ai;
using FlixFind.Ai.Embedding;
using FlixFind.Data;
using FlixFind.Import.Classification;
using FlixFind.Import.Embedding;
using FlixFind.Import.Imdb;
using FlixFind.Import.Matching;
using FlixFind.Import.Pairings;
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

        services.AddAnthropic(config);
        services.AddOptions<ClassificationOptions>()
            .Bind(config.GetSection(ClassificationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IClassificationClient, AnthropicClassificationClient>();
        services.AddSingleton<ClassificationAudit>();
        services.AddScoped<ClassificationPromptBuilder>();
        services.AddSingleton<ClassificationResultMapper>();

        services.AddVoyage(config);

        // Steps run in registration order, each wrapped by the timing decorator and, outside it, the skip decorator.
        services.AddStep<DownloadAndStageStep>(ImportGroup.Imdb);
        services.AddStep<ValidateStagingStep>(ImportGroup.Imdb);
        services.AddStep<BuildCandidatesStep>(ImportGroup.Imdb);
        services.AddStep<SeedReferenceDataStep>(ImportGroup.Tmdb);
        services.AddStep<SeedAgeRatingsStep>(ImportGroup.Tmdb);
        services.AddStep<RefreshStreamingAvailabilityStep>(ImportGroup.Tmdb);
        services.AddStep<RefreshImdbDataStep>(ImportGroup.Imdb);
        services.AddStep<MatchNewTitlesStep>(ImportGroup.Tmdb);
        // Collect before submit: each night picks up finished batches, then sends the next ones.
        services.AddStep<CollectClassificationStep>(ImportGroup.Classification);
        services.AddStep<SubmitClassificationStep>(ImportGroup.Classification);
        // Last, so it sees the titles this run just collected.
        services.AddStep<SubmitWarningCheckStep>(ImportGroup.Classification);
        // After classification, so titles classified this run are embedded the same night.
        services.AddStep<EmbedTitlesStep>(ImportGroup.Embedding);
        // Last, so every title the file names has been imported by now.
        services.AddSingleton(CuratedPairingsFile.Default);
        services.AddStep<ImportCuratedPairingsStep>(ImportGroup.Pairings);

        services.AddSingleton<ImportOrchestrator>();
        services.AddSingleton<ICatalogImportJob, CatalogImportJob>();
        return services;
    }

    private static void AddStep<TStep>(this IServiceCollection services, ImportGroup group) where TStep : class, IImportStep
    {
        services.AddSingleton<TStep>();
        services.AddSingleton<IImportStep>(sp => new SkippableImportStep(
            new TimedImportStep(
                sp.GetRequiredService<TStep>(),
                sp.GetRequiredService<ILogger<TimedImportStep>>(),
                sp.GetRequiredService<TimeProvider>()),
            group,
            sp.GetRequiredService<ILogger<SkippableImportStep>>()));
    }

    private static string GetConnectionString(IConfiguration config) =>
        config.GetConnectionString("FlixFind")
        ?? throw new InvalidOperationException("Connection string 'FlixFind' is not set.");
}
