using FlixFind.Data.Entities;
using FlixFind.Import.Classification;
using FlixFind.Import.Pipeline;

namespace FlixFind.Import.Tests;

public sealed class ImportCommandsTests
{
    /// <summary>Parses the arguments; returns the request the chosen command would run (null if parsing failed) and the parse errors.</summary>
    private static async Task<(ImportRequest? Request, IReadOnlyList<string> Errors)> Parse(params string[] args)
    {
        ImportRequest? seen = null;
        var root = ImportCommands.Build((request, _) =>
        {
            seen = request;
            return Task.FromResult(0);
        });
        var result = root.Parse(args);
        var errors = result.Errors.Select(e => e.Message).ToList();
        if (errors.Count == 0) await result.InvokeAsync();
        return (seen, errors);
    }

    [Theory]
    [InlineData("stage", new[] { ImportGroup.Stage })]
    [InlineData("collect", new[] { ImportGroup.Collect })]
    [InlineData("embed", new[] { ImportGroup.Embedding })]
    [InlineData("enrich", new[] { ImportGroup.Enrich })]
    [InlineData("pairings", new[] { ImportGroup.Pairings })]
    public async Task Each_command_runs_only_its_own_steps(string command, ImportGroup[] groups)
    {
        var (request, errors) = await Parse(command);

        Assert.Empty(errors);
        Assert.Equal(groups.ToHashSet(), request!.Groups);
        Assert.Equal(ImportGroups.All.Except(groups).ToHashSet(), request.Skip);
    }

    [Fact]
    public async Task Match_runs_only_the_match_steps_with_its_count()
    {
        var (request, errors) = await Parse("match", "--count", "100");

        Assert.Empty(errors);
        Assert.Equal([ImportGroup.Match], request!.Groups);
        Assert.Equal(100, request.MatchCount);
        Assert.False(request.Spends);
    }

    [Fact]
    public async Task Classify_collects_first_then_sends_the_count_and_spends_money()
    {
        var (request, errors) = await Parse("classify", "--count", "100", "--exclude-country", "US");

        Assert.Empty(errors);
        Assert.Equal(new HashSet<ImportGroup> { ImportGroup.Collect, ImportGroup.Classification }, request!.Groups);
        Assert.Equal(100, request.ClassifyCount);
        Assert.Equal("US", request.ExcludeCountry);
        Assert.True(request.Spends);
        Assert.False(request.Yes);
    }

    [Fact]
    public async Task Kind_narrows_match_and_classify_and_is_optional()
    {
        var (match, _) = await Parse("match", "--count", "100", "--kind", "tv");
        var (classify, _) = await Parse("classify", "--count", "100", "--kind", "movie");
        var (plain, _) = await Parse("match", "--count", "100");

        Assert.Equal(Kind.Tv, match!.Kind);
        Assert.Equal(Kind.Movie, classify!.Kind);
        Assert.Null(plain!.Kind);
    }

    [Fact]
    public async Task Collect_never_includes_the_step_that_sends_titles()
    {
        var (request, _) = await Parse("collect");

        Assert.DoesNotContain(ImportGroup.Classification, request!.Groups);
        Assert.False(request.Spends);
    }

    [Fact]
    public async Task Embed_count_is_optional_and_yes_skips_the_question()
    {
        var (plain, _) = await Parse("embed");
        var (counted, _) = await Parse("embed", "--count", "50", "--yes");

        Assert.Null(plain!.EmbedCount);
        Assert.Equal(50, counted!.EmbedCount);
        Assert.True(counted.Yes);
    }

    [Fact]
    public async Task Enrich_calls_only_tmdb_so_it_never_spends_and_takes_an_optional_count()
    {
        var (plain, _) = await Parse("enrich");
        var (counted, _) = await Parse("enrich", "--count", "50");

        Assert.False(plain!.Spends);
        Assert.Null(plain.EnrichCount);
        Assert.Equal(50, counted!.EnrichCount);
        Assert.DoesNotContain(ImportGroup.Classification, plain.Groups);
        Assert.DoesNotContain(ImportGroup.Collect, plain.Groups);
    }

    [Fact]
    public async Task Nightly_runs_everything_with_the_caps_from_settings()
    {
        var (request, errors) = await Parse("nightly");

        Assert.Empty(errors);
        Assert.Equal(ImportGroups.All, request!.Groups);
        Assert.Empty(request.Skip);
        Assert.Null(request.MatchCount);
        Assert.Null(request.ClassifyCount);
        Assert.True(request.Yes);
    }

    [Fact]
    public async Task Force_download_is_read_on_stage()
    {
        var (request, _) = await Parse("stage", "--force-download");

        Assert.True(request!.ForceDownload);
    }

    [Theory]
    [InlineData("match")]
    [InlineData("classify")]
    [InlineData("match", "--count", "0")]
    [InlineData("match", "--count", "abc")]
    [InlineData("match", "--count", "-5")]
    [InlineData("classify", "--count", "0")]
    [InlineData("embed", "--count", "0")]
    [InlineData("classify", "--count", "5", "--exclude-country", "usa")]
    [InlineData("classify", "--count", "5", "--exclude-country", "us")]
    [InlineData("match", "--count", "5", "--kind", "anime")]
    [InlineData("match", "--count", "5", "--kind", "TV")]
    [InlineData("embed", "--kind", "tv")]
    [InlineData("collect", "--count", "5")]
    [InlineData("stage", "--exclude-country", "US")]
    [InlineData("embed", "--force-download")]
    [InlineData("--limit", "5")]
    [InlineData("--skip-imdb")]
    [InlineData("no-such-command")]
    [InlineData]
    public async Task Anything_unclear_is_rejected_and_nothing_runs(params string[] args)
    {
        var (request, errors) = await Parse(args);

        Assert.NotEmpty(errors);
        Assert.Null(request);
    }

    [Fact]
    public void A_classify_count_above_the_per_run_cap_is_rejected_with_the_setting_named()
    {
        var request = new ImportRequest("classify", new HashSet<ImportGroup> { ImportGroup.Classification }, ClassifyCount: 2000);

        var problem = request.Check(new ClassificationOptions { MaxTitlesPerRun = 1000 });

        Assert.NotNull(problem);
        Assert.Contains("Classification:MaxTitlesPerRun", problem);
        Assert.Null((request with { ClassifyCount = 1000 }).Check(new ClassificationOptions { MaxTitlesPerRun = 1000 }));
        Assert.Null((request with { ClassifyCount = null }).Check(new ClassificationOptions { MaxTitlesPerRun = 1000 }));
    }
}

public sealed class ImportConfirmationTests
{
    private static (bool Go, string Prompt) Ask(string answer, bool yes = false, bool hasTerminal = true)
    {
        var output = new StringWriter();
        var go = ImportConfirmation.Confirm("Send up to 100 titles", yes, hasTerminal, new StringReader(answer + "\n"), output);
        return (go, output.ToString());
    }

    [Theory]
    [InlineData("y")]
    [InlineData("YES")]
    public void Yes_goes_ahead_and_the_question_names_what_will_happen(string answer)
    {
        var (go, prompt) = Ask(answer);

        Assert.True(go);
        Assert.Contains("Send up to 100 titles", prompt);
    }

    [Theory]
    [InlineData("n")]
    [InlineData("")]
    [InlineData("maybe")]
    public void Anything_but_yes_stops(string answer) => Assert.False(Ask(answer).Go);

    [Fact]
    public void The_yes_flag_and_a_missing_terminal_skip_the_question()
    {
        Assert.Equal((true, ""), Ask("n", yes: true));
        Assert.Equal((true, ""), Ask("n", hasTerminal: false));
    }
}
