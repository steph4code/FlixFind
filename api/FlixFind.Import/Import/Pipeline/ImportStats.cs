using System.Text;

namespace FlixFind.Import.Pipeline;

public sealed class ImportStats
{
    public Dictionary<string, long> StagedRows { get; } = new();
    public Dictionary<string, TimeSpan> StagedElapsed { get; } = new();
    public long CandidateTotal { get; set; }
    public Dictionary<string, long> CandidatesByType { get; } = new();
    public long Matched { get; set; }
    public long NotFound { get; set; }
    public long Errors { get; set; }
    public long Inserted { get; set; }
    public long Updated { get; set; }
    public long Deactivated { get; set; }

    public string Describe()
    {
        var sb = new StringBuilder();
        foreach (var (table, rows) in StagedRows)
        {
            var elapsed = StagedElapsed.TryGetValue(table, out var t) ? $" in {t.TotalSeconds:0.0}s" : "";
            sb.AppendLine($"  staged {table}: {rows:N0} rows{elapsed}");
        }

        if (CandidateTotal > 0 || CandidatesByType.Count > 0)
        {
            sb.AppendLine($"  candidates: {CandidateTotal:N0}");
            foreach (var (type, count) in CandidatesByType.OrderBy(p => p.Key))
                sb.AppendLine($"    {type}: {count:N0}");
        }

        if (Matched + NotFound + Errors + Inserted + Updated + Deactivated > 0)
        {
            sb.AppendLine(
                $"  matched {Matched:N0}, not found {NotFound:N0}, errors {Errors:N0}, inserted {Inserted:N0}, updated {Updated:N0}, deactivated {Deactivated:N0}");
        }

        return sb.ToString().TrimEnd();
    }
}
