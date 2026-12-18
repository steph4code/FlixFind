using System.Globalization;
using System.Text;
using FlixFind.Data.Entities;

namespace FlixFind.Import.Pairings;

/// <summary>The few catalog columns the matching rules need.</summary>
public sealed record TitleRow(
    long TitleId,
    Kind Kind,
    string DisplayTitle,
    string OriginalTitle,
    int? Year,
    string[] OriginCountries,
    bool IsActive = true)
{
    public override string ToString() => $"#{TitleId} {DisplayTitle} ({Year?.ToString() ?? "no year"}, {string.Join('/', OriginCountries)})";
}

public enum TitleMatchOutcome
{
    Matched,
    NotFound,
    Ambiguous,
}

/// <summary>The result of looking one title up. <see cref="Title"/> is set only when matched; <see cref="Candidates"/> lists the tied titles when ambiguous.</summary>
public sealed record TitleMatch(TitleMatchOutcome Outcome, TitleRow? Title, IReadOnlyList<TitleRow> Candidates)
{
    public static TitleMatch NotFound { get; } = new(TitleMatchOutcome.NotFound, null, []);
}

/// <summary>
/// Finds a catalog title from the name, year and kind written in the pairings file. Pure: it works on rows already
/// loaded, so the rules can be tested without a database.
/// <list type="number">
/// <item>Only active titles of the same kind count.</item>
/// <item>The name must equal the display or original title, ignoring case and accents (nothing else is folded).</item>
/// <item>The release year must be within one year of the given year.</item>
/// <item>If some candidates have exactly the given year, only those count. Then one is a match, none is not found, and more than one is ambiguous.</item>
/// </list>
/// </summary>
public sealed class PairingTitleResolver
{
    private const int YearTolerance = 1;

    private readonly Dictionary<(Kind Kind, string Name), List<TitleRow>> _byName = [];

    public PairingTitleResolver(IEnumerable<TitleRow> titles)
    {
        foreach (var title in titles.Where(t => t.IsActive))
        {
            // A title whose display and original names fold the same is indexed once.
            foreach (var name in new[] { Fold(title.DisplayTitle), Fold(title.OriginalTitle) }.Distinct())
            {
                if (!_byName.TryGetValue((title.Kind, name), out var rows))
                    _byName[(title.Kind, name)] = rows = [];
                rows.Add(title);
            }
        }
    }

    public TitleMatch Resolve(string name, int year, Kind kind)
    {
        if (!_byName.TryGetValue((kind, Fold(name)), out var rows))
            return TitleMatch.NotFound;

        var near = rows.Where(t => t.Year is { } y && Math.Abs(y - year) <= YearTolerance).ToList();
        var exact = near.Where(t => t.Year == year).ToList();
        var best = exact.Count > 0 ? exact : near;

        return best.Count switch
        {
            0 => TitleMatch.NotFound,
            1 => new TitleMatch(TitleMatchOutcome.Matched, best[0], best),
            _ => new TitleMatch(TitleMatchOutcome.Ambiguous, null, best),
        };
    }

    /// <summary>True when the country (ISO 3166-1 alpha-2, any case) is one of the title's origin countries.</summary>
    public static bool HasCountry(TitleRow title, string country) =>
        title.OriginCountries.Contains(country, StringComparer.OrdinalIgnoreCase);

    /// <summary>Lowercases and drops accents: "Amélie" and "AMELIE" fold to the same text.</summary>
    public static string Fold(string text)
    {
        var decomposed = text.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
