using FlixFind.Import.Pipeline;
using Microsoft.Extensions.Logging.Abstractions;

namespace FlixFind.Import.Tests;

public sealed class SkippableImportStepTests
{
    private sealed class CountingStep : IImportStep
    {
        public string Name => "Counting";
        public int Runs { get; private set; }

        public Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
        {
            Runs++;
            return Task.CompletedTask;
        }
    }

    private static ImportContext Run(params ImportGroup[] skip) => new() { RunId = Guid.NewGuid(), Skip = skip.ToHashSet() };

    private static SkippableImportStep Wrap(IImportStep inner, ImportGroup group) =>
        new(inner, group, NullLogger<SkippableImportStep>.Instance);

    [Fact]
    public async Task Runs_the_step_when_nothing_is_skipped()
    {
        var inner = new CountingStep();
        await Wrap(inner, ImportGroup.Match).ExecuteAsync(Run(), default);
        Assert.Equal(1, inner.Runs);
    }

    [Fact]
    public async Task Skips_the_step_when_its_group_is_skipped()
    {
        var inner = new CountingStep();
        await Wrap(inner, ImportGroup.Match).ExecuteAsync(Run(ImportGroup.Match), default);
        Assert.Equal(0, inner.Runs);
    }

    [Fact]
    public async Task Other_skipped_groups_do_not_affect_the_step()
    {
        var inner = new CountingStep();
        await Wrap(inner, ImportGroup.Embedding).ExecuteAsync(Run(ImportGroup.Stage, ImportGroup.Match, ImportGroup.Classification), default);
        Assert.Equal(1, inner.Runs);
    }

    [Fact]
    public void Keeps_the_name_of_the_step_it_wraps() =>
        Assert.Equal("Counting", Wrap(new CountingStep(), ImportGroup.Stage).Name);
}
