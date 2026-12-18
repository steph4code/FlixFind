using Pgvector;

namespace FlixFind.Api.Search;

public static class HalfVectorExtensions
{
    /// <summary>The vector's values as floats, which is what the taste and why code compares.</summary>
    public static float[] ToFloats(this HalfVector vector) => [.. vector.ToArray().Select(h => (float)h)];
}
