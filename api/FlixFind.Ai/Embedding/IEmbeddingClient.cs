namespace FlixFind.Import.Embedding;

/// <summary>Voyage tunes vectors differently for stored text and for what a person types.</summary>
public enum EmbeddingInputType
{
    Document,
    Query,
}

public interface IEmbeddingClient
{
    /// <summary>One vector per input, in input order.</summary>
    Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> inputs, EmbeddingInputType type, CancellationToken ct);
}
