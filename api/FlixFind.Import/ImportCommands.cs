using System.CommandLine;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;

namespace FlixFind.Import;

/// <summary>
/// The commands of the import program. Each one names the steps it runs; nothing else runs. Steps that cost money
/// (classify, embed) need an explicit count unless it is the nightly run.
/// </summary>
internal static class ImportCommands
{
    /// <summary>Builds the command tree. <paramref name="run"/> is called with the request of the command that was typed.</summary>
    public static RootCommand Build(Func<ImportRequest, CancellationToken, Task<int>> run)
    {
        var stage = new Command("stage", "Download the IMDb files and rebuild the list of candidate titles.");
        var forceDownload = new Option<bool>("--force-download") { Description = "Download the files again even if they haven't changed." };
        stage.Add(forceDownload);
        stage.SetAction((parse, ct) => run(new ImportRequest("stage", Groups(ImportGroup.Stage), ForceDownload: parse.GetValue(forceDownload)), ct));

        var match = new Command("match", "Match new titles from the candidate list on TMDB and add them to the catalog.");
        var matchCount = Count("How many new titles to match.");
        var matchKind = KindOption();
        match.Add(matchCount);
        match.Add(matchKind);
        match.SetAction((parse, ct) => run(new ImportRequest(
            "match", Groups(ImportGroup.Match), MatchCount: parse.GetValue(matchCount), Kind: parse.GetValue(matchKind)), ct));

        var classify = new Command("classify", "Collect finished classification batches, then send more titles to be classified (costs money).");
        var classifyCount = Count("How many more titles to send for classification.");
        var excludeCountry = new Option<string?>("--exclude-country") { Description = "Leave out titles from this country (a code such as US)." };
        excludeCountry.Validators.Add(result =>
        {
            var value = result.Tokens.FirstOrDefault()?.Value;
            if (value is not null && !(value.Length == 2 && value.All(char.IsAsciiLetterUpper)))
                result.AddError("--exclude-country must be a two-letter uppercase country code such as US.");
        });
        classify.Add(classifyCount);
        classify.Add(excludeCountry);
        var classifyKind = KindOption();
        classify.Add(classifyKind);
        var classifyYes = Yes();
        classify.Add(classifyYes);
        classify.SetAction((parse, ct) => run(new ImportRequest(
            "classify", Groups(ImportGroup.Collect, ImportGroup.Classification),
            ClassifyCount: parse.GetValue(classifyCount), ExcludeCountry: parse.GetValue(excludeCountry),
            Kind: parse.GetValue(classifyKind), Yes: parse.GetValue(classifyYes)), ct));

        var collect = new Command("collect", "Collect finished classification batches. Sends nothing.");
        collect.SetAction((_, ct) => run(new ImportRequest("collect", Groups(ImportGroup.Collect)), ct));

        var embed = new Command("embed", "Embed the titles that are classified and not embedded yet (costs money).");
        var embedCount = new Option<int?>("--count") { Description = "How many titles to embed. Default: the Voyage per-run cap." };
        embedCount.Validators.Add(RequirePositive);
        var embedYes = Yes();
        embed.Add(embedCount);
        embed.Add(embedYes);
        embed.SetAction((parse, ct) => run(new ImportRequest(
            "embed", Groups(ImportGroup.Embedding), EmbedCount: parse.GetValue(embedCount), Yes: parse.GetValue(embedYes)), ct));

        var enrich = new Command("enrich", "Refresh cast, crew and where each title streams from TMDB, for titles that are classified and embedded. Calls only TMDB.");
        var enrichCount = new Option<int?>("--count") { Description = "How many titles to refresh. Default: the per-run cap in appsettings.json." };
        enrichCount.Validators.Add(RequirePositive);
        enrich.Add(enrichCount);
        enrich.SetAction((parse, ct) => run(new ImportRequest("enrich", Groups(ImportGroup.Enrich), EnrichCount: parse.GetValue(enrichCount)), ct));

        var pairings = new Command("pairings", "Import the curated pairings.");
        pairings.SetAction((_, ct) => run(new ImportRequest("pairings", Groups(ImportGroup.Pairings)), ct));

        var nightly = new Command("nightly", "Run every step, using the caps in appsettings.json. For the scheduled run.");
        var nightlyForce = new Option<bool>("--force-download") { Description = "Download the files again even if they haven't changed." };
        nightly.Add(nightlyForce);
        nightly.SetAction((parse, ct) => run(new ImportRequest("nightly", ImportGroups.All, ForceDownload: parse.GetValue(nightlyForce), Yes: true), ct));

        return new RootCommand("FlixFind catalog import. Name the step to run; nothing else runs.")
        {
            stage, match, classify, collect, embed, enrich, pairings, nightly,
        };
    }

    /// <summary>Narrows a step to movies or to series. Without it the step takes both.</summary>
    private static Option<Kind?> KindOption()
    {
        var option = new Option<Kind?>("--kind")
        {
            Description = "Only movies (movie) or only series (tv). Default: both.",
            CustomParser = result => result.Tokens.FirstOrDefault()?.Value switch
            {
                "movie" => Kind.Movie,
                "tv" => Kind.Tv,
                null => null,
                _ => Invalid(result),
            },
        };
        return option;

        static Kind? Invalid(System.CommandLine.Parsing.ArgumentResult result)
        {
            result.AddError("--kind must be movie or tv.");
            return null;
        }
    }

    private static Option<bool> Yes() => new("--yes") { Description = "Don't ask before a step that costs money." };

    private static IReadOnlySet<ImportGroup> Groups(params ImportGroup[] groups) => groups.ToHashSet();

    private static Option<int> Count(string description)
    {
        var option = new Option<int>("--count") { Description = description, Required = true };
        option.Validators.Add(RequirePositive);
        return option;
    }

    // Reads the typed text, not the converted value: text that isn't a number already has its own parse error, and asking for its value would throw.
    private static void RequirePositive(System.CommandLine.Parsing.OptionResult result)
    {
        var text = result.Tokens.FirstOrDefault()?.Value;
        if (text is not null && int.TryParse(text, out var number) && number <= 0)
            result.AddError("--count must be a positive whole number.");
    }
}
