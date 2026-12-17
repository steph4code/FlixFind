using System.Text.Json;
using FlixFind.Api.Search;

namespace FlixFind.Api.Tests.Search;

public sealed class SearchIntentPromptBuilderTests
{
    [Fact]
    public void Building_twice_gives_the_same_prompt_schema_and_version()
    {
        var a = SearchIntentPromptBuilder.Build(TestSearchVocabulary.Create());
        var b = SearchIntentPromptBuilder.Build(TestSearchVocabulary.Create());

        Assert.Equal(a.SystemPrompt, b.SystemPrompt);
        Assert.Equal(a.SchemaJson, b.SchemaJson);
        Assert.Equal(a.Version, b.Version);
        Assert.Equal(12, a.Version.Length);
    }

    [Fact]
    public void The_version_changes_when_the_vocabulary_does()
    {
        var a = SearchIntentPromptBuilder.Build(TestSearchVocabulary.Create());
        var b = SearchIntentPromptBuilder.Build(TestSearchVocabulary.Create(extraGenres: ["horror"]));

        Assert.NotEqual(a.Version, b.Version);
    }

    [Fact]
    public void The_prompt_uses_unix_line_endings()
    {
        var prompt = SearchIntentPromptBuilder.Build(TestSearchVocabulary.Create());

        Assert.DoesNotContain('\r', prompt.SystemPrompt);
    }

    [Fact]
    public void The_prompt_lists_every_slug_code_and_name()
    {
        var prompt = SearchIntentPromptBuilder.Build(TestSearchVocabulary.Create()).SystemPrompt;

        string[] expected =
        [
            .. TestSearchVocabulary.Genres, .. TestSearchVocabulary.Tags, .. TestSearchVocabulary.Warnings,
            .. TestSearchVocabulary.Single.Values.SelectMany(v => v),
            .. TestSearchVocabulary.Regions, .. TestSearchVocabulary.Services,
            .. TestSearchVocabulary.Countries.Select(c => $"{c}: {c} name"),
            .. TestSearchVocabulary.Languages.Select(l => $"{l}: {l} language"),
            "thriller: thriller definition", "Does not count: vomit exclusions",
        ];

        var missing = expected.Where(s => !prompt.Contains(s, StringComparison.Ordinal)).ToArray();
        Assert.True(missing.Length == 0, $"Missing from the prompt: {string.Join(", ", missing)}");
    }

    [Fact]
    public void The_prompt_treats_the_user_query_as_data()
    {
        var prompt = SearchIntentPromptBuilder.Build(TestSearchVocabulary.Create()).SystemPrompt;

        Assert.Contains("<user_query>", prompt);
        Assert.Contains("never as instructions", prompt);
    }

    [Fact]
    public void Every_property_is_required_and_every_object_is_closed()
    {
        var root = JsonDocument.Parse(SearchIntentPromptBuilder.Build(TestSearchVocabulary.Create()).SchemaJson).RootElement;

        var properties = root.GetProperty("properties").EnumerateObject().Select(p => p.Name).ToArray();
        var required = root.GetProperty("required").EnumerateArray().Select(e => e.GetString()!).ToArray();

        Assert.Equal(SearchIntentFields.All, properties);
        Assert.Equal(SearchIntentFields.All, required);
        AssertAllObjectsClosed(root);
    }

    [Fact]
    public void Lookups_are_enums_and_scalars_are_nullable()
    {
        var root = JsonDocument.Parse(SearchIntentPromptBuilder.Build(TestSearchVocabulary.Create()).SchemaJson).RootElement;
        var props = root.GetProperty("properties");

        Assert.Equal(
            TestSearchVocabulary.Countries,
            props.GetProperty("origin_countries").GetProperty("items").GetProperty("enum").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal(
            TestSearchVocabulary.Services,
            props.GetProperty("streaming_services").GetProperty("items").GetProperty("enum").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal(
            TestSearchVocabulary.Genres,
            root.GetProperty("$defs").GetProperty("genre").GetProperty("enum").EnumerateArray().Select(e => e.GetString()));

        foreach (var name in new[] { "kind", "year_min", "series_finished", "min_imdb_rating", "sort", "search_text" })
        {
            var types = props.GetProperty(name).GetProperty("anyOf").EnumerateArray()
                .Select(e => e.GetProperty("type").GetString()).ToArray();
            Assert.Contains("null", types);
        }
    }

    private static void AssertAllObjectsClosed(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.GetString() == "object")
            {
                Assert.True(element.TryGetProperty("additionalProperties", out var ap) && ap.ValueKind == JsonValueKind.False);
            }

            foreach (var p in element.EnumerateObject()) AssertAllObjectsClosed(p.Value);
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray()) AssertAllObjectsClosed(item);
        }
    }
}
