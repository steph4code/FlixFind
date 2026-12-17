using System.Globalization;
using System.Text;
using FlixFind.Data.Entities;

namespace FlixFind.Import.Classification;

/// <summary>One credited person, reduced to what the prompt needs.</summary>
public sealed record CreditName(string Role, string Name, short? BillingOrder);

/// <summary>The per-title request text: only facts, never instructions. Empty parts are left out.</summary>
public static class ClassificationUserMessage
{
    public const int MaxCast = 5;
    public const int MaxCrew = 5;

    /// <param name="checkOnly">For the warning check: the warning slugs to look up. Adds a "Check only" line.</param>
    public static string Build(Title title, IReadOnlyCollection<CreditName> credits, IEnumerable<string>? checkOnly = null)
    {
        var sb = new StringBuilder();
        sb.Append("<title_facts>\n");
        Line(sb, "IMDb id", title.ImdbId);
        Line(sb, "TMDB id", title.TmdbId.ToString(CultureInfo.InvariantCulture));
        Line(sb, "Kind", title.Kind == Kind.Tv ? "tv" : "movie");
        Line(sb, "Title", title.DisplayTitle);
        if (!string.Equals(title.OriginalTitle, title.DisplayTitle, StringComparison.Ordinal))
            Line(sb, "Original title", title.OriginalTitle);
        Line(sb, "Year", title.ReleaseDate?.Year.ToString(CultureInfo.InvariantCulture));
        Line(sb, "Origin countries", string.Join(", ", title.OriginCountries));
        Line(sb, "Original language", title.OriginalLanguage);
        if (title.Kind == Kind.Tv)
        {
            Line(sb, "Seasons", title.SeasonCount?.ToString(CultureInfo.InvariantCulture));
            Line(sb, "Status", title.Status);
        }

        Line(sb, "Directors", Names(credits, TitleCredit.Roles.Director, MaxCrew));
        Line(sb, "Creators", Names(credits, TitleCredit.Roles.Creator, MaxCrew));
        Line(sb, "Cast", Names(credits, TitleCredit.Roles.Cast, MaxCast));
        Line(sb, "TMDB overview", title.Overview);
        if (checkOnly is not null) Line(sb, "Check only", string.Join(", ", checkOnly));
        sb.Append("</title_facts>");
        return sb.ToString();
    }

    private static string Names(IEnumerable<CreditName> credits, string role, int max) =>
        string.Join(", ", credits
            .Where(c => c.Role == role)
            .OrderBy(c => c.BillingOrder ?? short.MaxValue)
            .ThenBy(c => c.Name, StringComparer.Ordinal)
            .Select(c => c.Name)
            .Distinct(StringComparer.Ordinal)
            .Take(max));

    private static void Line(StringBuilder sb, string label, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        // Collapse line breaks so a free-text field (the TMDB overview) cannot start a fake line of its own.
        sb.Append(label).Append(": ").Append(value.ReplaceLineEndings(" ").Trim()).Append('\n');
    }
}
