using FlixFind.Import.Imdb;
using FlixFind.Import.Pipeline;

namespace FlixFind.Import.Tests;

public sealed class ValidateStagingStepTests
{
    private static (ValidateStagingStep step, ImportContext ctx) Create(long basics, long ratings, long episode)
    {
        var datasets = ImportTestSupport.CreateDatasets();
        var ctx = new ImportContext { RunId = Guid.NewGuid() };
        ctx.Stats.StagedRows[datasets.Basics.Table] = basics;
        ctx.Stats.StagedRows[datasets.Ratings.Table] = ratings;
        ctx.Stats.StagedRows[datasets.Episode.Table] = episode;
        return (new ValidateStagingStep(datasets), ctx);
    }

    [Fact]
    public async Task Passes_when_every_dataset_has_rows()
    {
        var (step, ctx) = Create(1, 1, 1);
        await step.ExecuteAsync(ctx, default);
    }

    [Theory]
    [InlineData(0, 10, 50, "title.basics.tsv.gz")]
    [InlineData(100, 0, 50, "title.ratings.tsv.gz")]
    [InlineData(100, 10, 0, "title.episode.tsv.gz")]
    public async Task Aborts_when_a_dataset_is_empty(long basics, long ratings, long episode, string file)
    {
        var (step, ctx) = Create(basics, ratings, episode);

        var ex = await Assert.ThrowsAsync<StagingValidationException>(() => step.ExecuteAsync(ctx, default));
        Assert.Contains(file, ex.Message);
    }

    [Fact]
    public async Task Aborts_when_a_dataset_was_never_staged()
    {
        var datasets = ImportTestSupport.CreateDatasets();
        var ctx = new ImportContext { RunId = Guid.NewGuid() };

        await Assert.ThrowsAsync<StagingValidationException>(() => new ValidateStagingStep(datasets).ExecuteAsync(ctx, default));
    }
}
