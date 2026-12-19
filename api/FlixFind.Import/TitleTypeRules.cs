using FlixFind.Data.Entities;

namespace FlixFind.Import;

public sealed record TitleTypeRule(Kind Kind, bool IsLimited);

/// <summary>The single place that decides which IMDb title types we import and how they map.</summary>
public static class TitleTypeRules
{
    public static readonly IReadOnlyDictionary<string, TitleTypeRule> All = new Dictionary<string, TitleTypeRule>
    {
        ["movie"] = new(Kind.Movie, false),
        ["tvMovie"] = new(Kind.Movie, false),
        ["tvSeries"] = new(Kind.Tv, false),
        ["tvMiniSeries"] = new(Kind.Tv, true),
    };

    public static string[] TypeNames => [.. All.Keys];

    /// <summary>The IMDb title types that map to <paramref name="kind"/>.</summary>
    public static string[] TypeNamesOf(Kind kind) => [.. All.Where(p => p.Value.Kind == kind).Select(p => p.Key)];

    public static string[] TvTypeNames => TypeNamesOf(Kind.Tv);

    /// <summary>The value the kind column holds (see <c>TitleConfiguration</c>).</summary>
    public static string ColumnValue(Kind kind) => kind == Kind.Movie ? "movie" : "tv";
}
