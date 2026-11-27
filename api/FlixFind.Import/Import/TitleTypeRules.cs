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

    public static string[] TvTypeNames => [.. All.Where(p => p.Value.Kind == Kind.Tv).Select(p => p.Key)];
}
