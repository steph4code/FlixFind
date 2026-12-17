using System.Text.RegularExpressions;

namespace FlixFind.Import.Tmdb;

/// <summary>One rating one country publishes for a title, exactly as TMDB spells it.</summary>
public sealed record AgeRatingKey(string Country, string Rating);

/// <summary>
/// Works out a minimum age for a rating the seed doesn't list. Only a plain number, or a number with a plus,
/// says an age by itself ("12", "16+"). Anything else ("TV-14", "NR") is left null for a person to decide.
/// </summary>
public static partial class AgeRatingRules
{
    private const int OldestMinAge = 21;

    [GeneratedRegex(@"^\s*(\d{1,2})\+?\s*$")]
    private static partial Regex NumberedRating();

    public static short? MinAgeFor(string rating)
    {
        var match = NumberedRating().Match(rating);
        return match.Success && int.Parse(match.Groups[1].Value) is var age and <= OldestMinAge ? (short)age : null;
    }

    /// <summary>Distinct, trimmed ratings with a two-letter country; blanks are dropped.</summary>
    public static IReadOnlyList<AgeRatingKey> Clean(IEnumerable<AgeRatingKey> ratings) =>
        ratings
            .Where(r => r.Country is { Length: 2 } && !string.IsNullOrWhiteSpace(r.Rating))
            .Select(r => new AgeRatingKey(r.Country.ToUpperInvariant(), r.Rating.Trim()))
            .Distinct()
            .ToList();
}
