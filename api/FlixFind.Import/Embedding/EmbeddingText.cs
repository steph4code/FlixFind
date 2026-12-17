using System.Text;
using FlixFind.Data.Entities;

namespace FlixFind.Import.Embedding;

/// <summary>The text that gets embedded for a title: the search overview and the facts the classifier extracted. Content warnings are left out: they are filtered with SQL, not matched by meaning.</summary>
public static class EmbeddingText
{
    /// <summary>Null when the title has nothing to embed (no search overview).</summary>
    public static string? Build(Title title)
    {
        if (string.IsNullOrWhiteSpace(title.SearchOverview)) return null;

        var sb = new StringBuilder();
        Line(sb, "Overview", title.SearchOverview);
        Line(sb, "Subjects", string.Join(", ", title.AboutSubjects));
        Line(sb, "Places", string.Join(", ", title.AboutPlaces));
        Line(sb, "People", string.Join(", ", title.AboutPeople));
        Line(sb, "Events", string.Join(", ", title.AboutEvents));
        Line(sb, "Story elements", string.Join(", ", title.StoryElements));
        return sb.ToString().TrimEnd();
    }

    private static void Line(StringBuilder sb, string label, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        sb.Append(label).Append(": ").Append(value.ReplaceLineEndings(" ").Trim()).Append('\n');
    }
}
