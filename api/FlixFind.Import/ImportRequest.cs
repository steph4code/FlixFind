using FlixFind.Data.Entities;
using FlixFind.Import.Classification;
using FlixFind.Import.Pipeline;

namespace FlixFind.Import;

/// <summary>What one run of the import program was asked to do: the command's steps and the numbers that go with them.</summary>
/// <param name="Command">The command's name, such as "classify".</param>
/// <param name="Groups">The groups of steps this command runs. Every other group is left out.</param>
/// <param name="MatchCount">Titles to match on TMDB. Null means no limit (only the nightly run).</param>
/// <param name="ClassifyCount">Titles to send for classification. Null means the per-run cap in settings (only the nightly run).</param>
/// <param name="EmbedCount">Titles to embed. Null means the per-run cap in settings.</param>
/// <param name="EnrichCount">Titles to refresh from TMDB. Null means the per-run cap in settings.</param>
/// <param name="ExcludeCountry">Leave titles from this country (ISO code) out of classification.</param>
/// <param name="Kind">Narrow the match and classify steps to movies or to series. Null means both.</param>
/// <param name="ForceDownload">Download the IMDb files again even if they haven't changed.</param>
/// <param name="Yes">Don't ask before a step that costs money.</param>
public sealed record ImportRequest(
    string Command,
    IReadOnlySet<ImportGroup> Groups,
    int? MatchCount = null,
    int? ClassifyCount = null,
    int? EmbedCount = null,
    int? EnrichCount = null,
    string? ExcludeCountry = null,
    Kind? Kind = null,
    bool ForceDownload = false,
    bool Yes = false)
{
    /// <summary>The groups this run leaves out: the ones its command does not run.</summary>
    public IReadOnlySet<ImportGroup> Skip => ImportGroups.All.Except(Groups).ToHashSet();

    /// <summary>True when the run sends titles to Anthropic or Voyage, which costs money.</summary>
    public bool Spends => Groups.Contains(ImportGroup.Classification) || Groups.Contains(ImportGroup.Embedding);

    /// <summary>A message when the request asks for more than the settings allow; otherwise null.</summary>
    public string? Check(ClassificationOptions classification) =>
        ClassifyCount > classification.MaxTitlesPerRun
            ? $"classify --count {ClassifyCount} is more than Classification:MaxTitlesPerRun ({classification.MaxTitlesPerRun}). Use a smaller count, or raise that setting."
            : null;
}
