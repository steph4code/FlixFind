using FlixFind.Import.Pipeline;

namespace FlixFind.Import.Imdb;

public sealed class StagingValidationException(string message) : Exception(message);

/// <summary>Aborts the run when a dataset did not stage or staged no rows.</summary>
public sealed class ValidateStagingStep(ImdbDatasets datasets) : IImportStep
{
    public string Name => "Validate staging";

    public Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        foreach (var ds in datasets.All)
        {
            if (!ctx.Stats.StagedRows.TryGetValue(ds.Table, out var rows))
                throw new StagingValidationException($"{ds.Table} was not staged, so the import can't continue.");

            if (rows == 0)
                throw new StagingValidationException($"{ds.FileName} staged no rows, so the import is stopping.");
        }

        return Task.CompletedTask;
    }
}
