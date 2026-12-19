using System.Text;
using FlixFind.Import.Pairings;

namespace FlixFind.Import.Pipeline;

public sealed class ImportStats
{
    public Dictionary<string, long> StagedRows { get; } = new();
    public Dictionary<string, TimeSpan> StagedElapsed { get; } = new();
    /// <summary>Staging tables whose file was unchanged, so the staged copy was reused.</summary>
    public HashSet<string> StagedSkipped { get; } = new();
    public long CandidateTotal { get; set; }
    public Dictionary<string, long> CandidatesByType { get; } = new();
    public long LanguagesSeeded { get; set; }
    public long CountriesSeeded { get; set; }
    public long ServicesRefreshed { get; set; }

    /// <summary>Age ratings TMDB listed that weren't in catalog.age_rating yet.</summary>
    public long AgeRatingsAdded { get; set; }

    /// <summary>Age ratings still waiting for someone to set a minimum age.</summary>
    public long AgeRatingsWithoutAge { get; set; }
    public long Matched { get; set; }
    public long NotFound { get; set; }
    public long Errors { get; set; }
    public long Inserted { get; set; }
    public long Updated { get; set; }
    public long Deactivated { get; set; }
    /// <summary>Classification requests sent to Anthropic in batches this run.</summary>
    public long ClassificationSubmitted { get; set; }

    /// <summary>Titles whose classification was collected and saved this run.</summary>
    public long Classified { get; set; }

    /// <summary>Titles whose collected result was a failure. Includes the refused ones.</summary>
    public long ClassificationFailed { get; set; }

    /// <summary>Failures that were refusals. Counted within <see cref="ClassificationFailed"/>.</summary>
    public long ClassificationRefused { get; set; }

    /// <summary>Titles sent to the web-search warning check this run.</summary>
    public long WarningChecksSubmitted { get; set; }

    /// <summary>Titles whose warning check was collected this run.</summary>
    public long WarningChecksCollected { get; set; }

    /// <summary>Warnings the search found and added to titles this run.</summary>
    public long WarningsFound { get; set; }
    public long Embedded { get; set; }

    /// <summary>Titles whose cast, crew and streaming availability were refreshed from TMDB this run.</summary>
    public long Enriched { get; set; }

    /// <summary>Titles the enrich step could not refresh this run (TMDB error or no longer listed).</summary>
    public long EnrichFailed { get; set; }

    public long PairingsAdded { get; set; }
    public long PairingsUpdated { get; set; }
    public long PairingsDeactivated { get; set; }

    /// <summary>Lines of the curated pairings file the importer could not use. Printed in full at the end of the run.</summary>
    public List<PairingIssue> PairingIssues { get; } = [];

    public string Describe()
    {
        var sb = new StringBuilder();
        foreach (var (table, rows) in StagedRows)
        {
            var elapsed = StagedElapsed.TryGetValue(table, out var t) ? $" in {t.TotalSeconds:0.0}s" : "";
            var note = StagedSkipped.Contains(table) ? " (unchanged, reused)" : "";
            sb.AppendLine($"  staged {table}: {rows:N0} rows{elapsed}{note}");
        }

        if (CandidateTotal > 0 || CandidatesByType.Count > 0)
        {
            sb.AppendLine($"  candidates: {CandidateTotal:N0}");
            foreach (var (type, count) in CandidatesByType.OrderBy(p => p.Key))
                sb.AppendLine($"    {type}: {count:N0}");
        }

        if (LanguagesSeeded + CountriesSeeded > 0)
            sb.AppendLine($"  reference data: {LanguagesSeeded:N0} languages, {CountriesSeeded:N0} countries");

        if (AgeRatingsAdded + AgeRatingsWithoutAge > 0)
            sb.AppendLine($"  age ratings: {AgeRatingsAdded:N0} added, {AgeRatingsWithoutAge:N0} without a minimum age");

        if (ServicesRefreshed > 0)
            sb.AppendLine($"  streaming services refreshed: {ServicesRefreshed:N0}");

        if (Matched + NotFound + Errors + Inserted + Updated + Deactivated > 0)
        {
            sb.AppendLine(
                $"  matched {Matched:N0}, not found {NotFound:N0}, errors {Errors:N0}, inserted {Inserted:N0}, updated {Updated:N0}, deactivated {Deactivated:N0}");
        }

        if (ClassificationSubmitted > 0)
            sb.AppendLine($"  classification submitted {ClassificationSubmitted:N0}");

        if (WarningChecksSubmitted + WarningChecksCollected > 0)
        {
            sb.AppendLine(
                $"  warning checks submitted {WarningChecksSubmitted:N0}, collected {WarningChecksCollected:N0}, warnings found {WarningsFound:N0}");
        }

        if (Classified + ClassificationFailed + Embedded > 0)
        {
            sb.AppendLine(
                $"  classified {Classified:N0}, classification failed {ClassificationFailed:N0} (refused {ClassificationRefused:N0}), embedded {Embedded:N0}");
        }

        if (Enriched + EnrichFailed > 0)
            sb.AppendLine($"  enriched from TMDB {Enriched:N0}, failed {EnrichFailed:N0}");

        if (PairingsAdded + PairingsUpdated + PairingsDeactivated + PairingIssues.Count > 0)
        {
            sb.AppendLine(
                $"  curated pairings: {PairingsAdded:N0} added, {PairingsUpdated:N0} updated, {PairingsDeactivated:N0} deactivated, {PairingIssues.Count:N0} lines not imported");
            foreach (var issue in PairingIssues)
                sb.AppendLine($"    {issue}");
        }

        return sb.ToString().TrimEnd();
    }
}
