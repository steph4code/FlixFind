using FlixFind.Ai.Classification;
using FlixFind.Import.Classification;
using Microsoft.Extensions.Logging.Abstractions;

namespace FlixFind.Import.Tests.Classification;

public sealed class ClassificationResultMapperTests
{
    private readonly ClassificationResultMapper _mapper = new(NullLogger<ClassificationResultMapper>.Instance);
    private readonly ClassificationVocabulary _vocab = TestVocabulary.Create();

    private static string Answer(
        string knowledge = "well_known",
        string format = "live_action",
        string ending = "bittersweet",
        string centralGenres = """["sci_fi","mystery"]""",
        string otherGenres = """["drama"]""",
        string centralTags = """["time_travel"]""",
        string otherTags = """["grief"]""",
        string people = "[]",
        string overview = "A short overview.",
        string tagline = "A time loop and a family secret. Twisty and tense.",
        string warnings = """
            "self_harm_or_suicide": {"status":"present","note":"A hanging.","source":"own knowledge"},
            "vomit": {"status":"absent","note":"None.","source":"own knowledge"}
            """) => $$"""
        {
          "knowledge": "{{knowledge}}", "format": "{{format}}", "audience": "adult", "based_on": "original",
          "protagonist_age": "mixed", "ending": "{{ending}}", "time_period": "2010s",
          "central_genres": {{centralGenres}}, "other_genres": {{otherGenres}},
          "central_tags": {{centralTags}}, "other_tags": {{otherTags}},
          "story_elements": ["a loop"], "people": {{people}}, "events": [], "places": ["Germany"], "subjects": [],
          "overview": "{{overview}}", "tagline": "{{tagline}}",
          "content_warnings": { {{warnings}} },
          "uncertain": ["ending: chose bittersweet over ambiguous"], "missing_vocabulary": []
        }
        """;

    private ClassifiedTitle Map(string json)
    {
        var outcome = _mapper.Map(json, _vocab, 1);
        Assert.True(outcome.Succeeded, outcome.FailureReason);
        return outcome.Title!;
    }

    [Fact]
    public void Maps_a_full_answer_to_ids()
    {
        var t = Map(Answer());

        Assert.Equal(TestVocabulary.Id("format", "live_action"), t.FormatId);
        Assert.Equal(TestVocabulary.Id("ending", "bittersweet"), t.EndingId);
        Assert.Equal(
            [(TestVocabulary.GenreId("sci_fi"), true), (TestVocabulary.GenreId("mystery"), true), (TestVocabulary.GenreId("drama"), false)],
            t.Genres.Select(g => (g.Id, g.IsCentral)));
        Assert.Equal(
            [(TestVocabulary.TagId("time_travel"), true), (TestVocabulary.TagId("grief"), false)],
            t.Tags.Select(g => (g.Id, g.IsCentral)));
        Assert.Equal([TestVocabulary.WarningId("self_harm_or_suicide")], t.PresentWarningIds);
        Assert.Equal(["Germany"], t.Places);
        Assert.Equal("A short overview.", t.Overview);
        Assert.Equal(TestVocabulary.WarningSlugs.Length, t.WarningAudit.Count);
    }

    [Fact]
    public void Matches_slugs_case_insensitively()
    {
        var t = Map(Answer(format: "Live_Action", centralTags: """["TIME_TRAVEL"]""", otherTags: "[]"));

        Assert.Equal(TestVocabulary.Id("format", "live_action"), t.FormatId);
        Assert.Equal([TestVocabulary.TagId("time_travel")], t.Tags.Select(x => x.Id));
    }

    [Fact]
    public void Drops_unknown_slugs_and_reports_them()
    {
        var t = Map(Answer(otherGenres: """["drama","made_up"]""", otherTags: """["nope"]""",
            warnings: "\"made_up_warning\": {\"status\":\"present\",\"note\":\"x\",\"source\":\"y\"}"));

        Assert.DoesNotContain(t.Genres, g => g.Id == 0);
        Assert.Equal(3, t.Genres.Count);
        Assert.Single(t.Tags);
        Assert.Empty(t.PresentWarningIds);
        Assert.Contains(t.Issues, i => i.Contains("made_up"));
        Assert.Contains(t.Issues, i => i.Contains("nope"));
    }

    [Fact]
    public void Central_wins_when_an_item_is_in_both_lists_and_repeats_are_removed()
    {
        var t = Map(Answer(centralGenres: """["sci_fi","sci_fi"]""", otherGenres: """["sci_fi","drama"]"""));

        Assert.Equal(
            [(TestVocabulary.GenreId("sci_fi"), true), (TestVocabulary.GenreId("drama"), false)],
            t.Genres.Select(g => (g.Id, g.IsCentral)));
    }

    [Fact]
    public void Missing_or_bad_warning_status_counts_as_unknown()
    {
        var t = Map(Answer(warnings: "\"vomit\": {\"status\":\"maybe\",\"note\":\"?\",\"source\":\"?\"}"));

        Assert.Empty(t.PresentWarningIds);
        Assert.All(t.WarningAudit, a => Assert.Equal("unknown", a.Status));
    }

    [Fact]
    public void Too_many_people_and_a_bad_overview_length_are_logged_not_rejected()
    {
        var t = Map(Answer(people: """["a","b","c","d","e","f"]"""));

        Assert.Equal(6, t.People.Length);
        Assert.Contains(t.Issues, i => i.StartsWith("people:"));
        Assert.Contains(t.Issues, i => i.StartsWith("overview:"));
    }

    [Fact]
    public void The_tagline_is_trimmed_and_saved()
    {
        Assert.Equal("Sharp and funny.", Map(Answer(tagline: "  Sharp and funny.  ")).Tagline);
    }

    [Fact]
    public void A_blank_tagline_becomes_null()
    {
        Assert.Null(Map(Answer(tagline: "   ")).Tagline);
    }

    [Fact]
    public void A_tagline_over_the_word_limit_is_logged_not_rejected()
    {
        var t = Map(Answer(tagline: "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen"));

        Assert.NotNull(t.Tagline);
        Assert.Contains(t.Issues, i => i.StartsWith("tagline:"));
    }

    [Fact]
    public void A_blank_overview_becomes_null()
    {
        Assert.Null(Map(Answer(overview: "   ")).Overview);
    }

    [Fact]
    public void Overview_only_drops_ending_spoiler_tags_and_warnings()
    {
        var t = Map(Answer(knowledge: "overview_only", centralTags: """["twist_ending","time_travel"]""", otherTags: """["major_character_dies","grief"]"""));

        Assert.Null(t.EndingId);
        Assert.Equal(
            [TestVocabulary.TagId("time_travel"), TestVocabulary.TagId("grief")],
            t.Tags.Select(x => x.Id));
        Assert.Empty(t.PresentWarningIds);
    }

    [Fact]
    public void An_unknown_knowledge_value_is_treated_as_overview_only()
    {
        var t = Map(Answer(knowledge: "sure"));

        Assert.Equal("overview_only", t.Knowledge);
        Assert.Null(t.EndingId);
    }

    [Theory]
    [InlineData("made_up")]
    [InlineData("")]
    public void A_missing_or_unknown_format_fails(string format)
    {
        var outcome = _mapper.Map(Answer(format: format), _vocab, 1);

        Assert.False(outcome.Succeeded);
        Assert.NotNull(outcome.FailureReason);
    }

    [Fact]
    public void A_format_property_that_is_absent_fails()
    {
        Assert.False(_mapper.Map("""{"knowledge":"well_known"}""", _vocab, 1).Succeeded);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    public void Malformed_json_fails(string json)
    {
        Assert.False(_mapper.Map(json, _vocab, 1).Succeeded);
    }

    [Fact]
    public void Warning_check_reads_only_the_requested_warnings()
    {
        const string json = """
            {"content_warnings": {
              "self_harm_or_suicide": {"status":"present","note":"A hanging.","source":"kids-in-mind.com"},
              "vomit": {"status":"present","note":"A scene.","source":"kids-in-mind.com"}}}
            """;

        var outcome = _mapper.MapWarnings(json, _vocab, ["self_harm_or_suicide"], 1);

        Assert.True(outcome.Succeeded);
        Assert.Equal(["self_harm_or_suicide"], outcome.Check!.Audit.Select(a => a.Slug));
        Assert.Equal([TestVocabulary.WarningId("self_harm_or_suicide")], outcome.Check.FoundIds);
    }

    [Theory]
    [InlineData("own knowledge", "A hanging.")]
    [InlineData("Own knowledge", "A hanging.")]
    [InlineData("", "A hanging.")]
    [InlineData("kids-in-mind.com", "")]
    public void Warning_check_treats_a_present_without_a_scene_or_a_real_source_as_unknown(string source, string note)
    {
        var json = """{"content_warnings": {"vomit": {"status":"present","note":"NOTE","source":"SOURCE"}}}"""
            .Replace("NOTE", note).Replace("SOURCE", source);

        var outcome = _mapper.MapWarnings(json, _vocab, ["vomit"], 1);

        Assert.Empty(outcome.Check!.FoundIds);
        Assert.Equal("unknown", outcome.Check.Audit.Single().Status);
        Assert.NotEmpty(outcome.Check.Issues);
    }

    [Fact]
    public void Warning_check_counts_a_missing_requested_warning_as_unknown_and_fails_without_the_object()
    {
        var missing = _mapper.MapWarnings("""{"content_warnings": {}}""", _vocab, ["vomit"], 1);
        Assert.Equal("unknown", missing.Check!.Audit.Single().Status);

        Assert.False(_mapper.MapWarnings("""{"other": 1}""", _vocab, ["vomit"], 1).Succeeded);
        Assert.False(_mapper.MapWarnings("not json", _vocab, ["vomit"], 1).Succeeded);
    }
}
