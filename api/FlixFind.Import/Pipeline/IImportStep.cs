namespace FlixFind.Import.Pipeline;

public interface IImportStep
{
    string Name { get; }

    Task ExecuteAsync(ImportContext ctx, CancellationToken ct);
}
