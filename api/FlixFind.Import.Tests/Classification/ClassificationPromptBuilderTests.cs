using System.Text.Json;
using FlixFind.Data;
using FlixFind.Import.Classification;
using FlixFind.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FlixFind.Import.Tests.Classification;

[Collection(PostgresCollection.Name)]
public sealed class ClassificationPromptBuilderTests(PostgresFixture db)
{
    private static readonly ClassificationPromptOptions Search = new(WebSearch: true);

    private FlixFindDbContext NewContext() =>
        new(new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(db.DataSource).Options);

    private async Task<ClassificationPrompt> BuildAsync(ClassificationPromptOptions? options = null)
    {
        await using var ctx = NewContext();
        return await new ClassificationPromptBuilder(ctx).BuildAsync(options ?? Search, default);
    }

    private async Task<string[]> SlugsAsync(string sql)
    {
        await using var cmd = db.DataSource.CreateCommand(sql);
        await using var reader = await cmd.ExecuteReaderAsync();
        var slugs = new List<string>();
        while (await reader.ReadAsync()) slugs.Add(reader.GetString(0));
        return [.. slugs];
    }

    private static string[] EnumOf(JsonElement property) =>
        [.. property.GetProperty("enum").EnumerateArray().Select(e => e.GetString()!)];

    [Theory]
    [InlineData("format", "format")]
    [InlineData("audience", "audience")]
    [InlineData("based_on", "based_on")]
    [InlineData("protagonist_age", "protagonist_age")]
    [InlineData("ending", "ending")]
    [InlineData("time_period", "time_period")]
    public async Task Single_choice_enums_equal_the_active_rows(string field, string table)
    {
        var prompt = await BuildAsync();
        var props = JsonDocument.Parse(prompt.SchemaJson).RootElement.GetProperty("properties");

        var expected = await SlugsAsync($"SELECT slug FROM catalog.{table} WHERE is_active ORDER BY sort_order, {table}_id");

        Assert.Equal(expected, EnumOf(props.GetProperty(field)));
    }

    [Fact]
    public async Task Genre_tag_and_warning_slugs_equal_the_active_rows()
    {
        var prompt = await BuildAsync();
        var props = JsonDocument.Parse(prompt.SchemaJson).RootElement.GetProperty("properties");

        var genres = await SlugsAsync("SELECT slug FROM catalog.genre WHERE is_active");
        var tags = await SlugsAsync("SELECT slug FROM catalog.tag WHERE is_active");
        var warnings = await SlugsAsync("SELECT slug FROM catalog.content_warning WHERE is_active");

        foreach (var name in new[] { "central_genres", "other_genres" })
            Assert.Equal(genres.Order(), EnumOf(props.GetProperty(name).GetProperty("items")).Order());
        foreach (var name in new[] { "central_tags", "other_tags" })
            Assert.Equal(tags.Order(), EnumOf(props.GetProperty(name).GetProperty("items")).Order());

        var cw = props.GetProperty("content_warnings");
        Assert.Equal(warnings.Order(), cw.GetProperty("properties").EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(warnings.Order(), cw.GetProperty("required").EnumerateArray().Select(e => e.GetString()!).Order());
    }

    [Fact]
    public async Task Every_field_is_required_and_nothing_extra_is_allowed()
    {
        var prompt = await BuildAsync();
        var root = JsonDocument.Parse(prompt.SchemaJson).RootElement;

        var properties = root.GetProperty("properties").EnumerateObject().Select(p => p.Name).Order();
        Assert.Equal(properties, root.GetProperty("required").EnumerateArray().Select(e => e.GetString()!).Order());
        Assert.False(root.GetProperty("additionalProperties").GetBoolean());
        Assert.Contains("overview", properties);
        Assert.Contains("tagline", properties);
        Assert.DoesNotContain("premise", properties);
    }

    [Fact]
    public async Task The_schema_uses_none_of_the_keywords_the_api_rejects()
    {
        var schema = (await BuildAsync()).SchemaJson;

        foreach (var keyword in new[] { "minItems", "maxItems", "minimum", "maximum", "minLength", "maxLength", "anyOf", "oneOf", "uniqueItems", "pattern" })
            Assert.DoesNotContain($"\"{keyword}\"", schema);
    }

    [Fact]
    public async Task The_prompt_names_the_overview_knowledge_rule_and_every_does_not_count()
    {
        var prompt = await BuildAsync();

        Assert.Contains("overview_only", prompt.SystemPrompt);
        Assert.DoesNotContain("premise", prompt.SystemPrompt);

        await using var cmd = db.DataSource.CreateCommand("SELECT does_not_count FROM catalog.content_warning WHERE is_active");
        await using var reader = await cmd.ExecuteReaderAsync();
        var seen = 0;
        while (await reader.ReadAsync())
        {
            var text = reader.GetString(0);
            Assert.Contains(text, prompt.SystemPrompt);
            seen++;
        }

        Assert.Equal(8, seen);
    }

    [Fact]
    public async Task Two_builds_are_identical_to_the_byte()
    {
        var a = await BuildAsync();
        var b = await BuildAsync();

        Assert.Equal(a.SystemPrompt, b.SystemPrompt);
        Assert.Equal(a.SchemaJson, b.SchemaJson);
        Assert.Equal(a.Version, b.Version);
        Assert.DoesNotContain('\r', a.SystemPrompt);
    }

    [Fact]
    public async Task Web_search_changes_the_prompt_and_the_version()
    {
        var with = await BuildAsync(new(WebSearch: true));
        var without = await BuildAsync(new(WebSearch: false));

        Assert.Contains("web search", with.SystemPrompt);
        Assert.DoesNotContain("web search", without.SystemPrompt);
        Assert.NotEqual(with.Version, without.Version);
        Assert.Equal(with.SchemaJson, without.SchemaJson);
    }

    [Fact]
    public async Task A_retired_tag_leaves_the_schema_and_the_prompt()
    {
        var slug = (await SlugsAsync("SELECT slug FROM catalog.tag WHERE is_active ORDER BY tag_id LIMIT 1")).Single();
        await db.ExecAsync($"UPDATE catalog.tag SET is_active = false WHERE slug = '{slug}'");
        try
        {
            var prompt = await BuildAsync();

            Assert.DoesNotContain($"\"{slug}\"", prompt.SchemaJson);
            Assert.DoesNotContain($"\n- {slug}: ", prompt.SystemPrompt);
        }
        finally
        {
            await db.ExecAsync($"UPDATE catalog.tag SET is_active = true WHERE slug = '{slug}'");
        }
    }

    [Fact]
    public async Task The_warning_check_prompt_has_the_warnings_and_search_wording_but_no_other_vocabulary()
    {
        await using var ctx = NewContext();
        var prompt = await new ClassificationPromptBuilder(ctx).BuildWarningCheckAsync(default);
        var warnings = await SlugsAsync("SELECT slug FROM catalog.content_warning WHERE is_active");

        Assert.True(prompt.WebSearch);
        Assert.Contains("Use web search", prompt.SystemPrompt);
        Assert.Contains("Check only", prompt.SystemPrompt);
        foreach (var slug in warnings) Assert.Contains($"- {slug}:", prompt.SystemPrompt);
        Assert.DoesNotContain("### genres", prompt.SystemPrompt);
        Assert.DoesNotContain("### tags:", prompt.SystemPrompt);

        using var schema = JsonDocument.Parse(prompt.SchemaJson);
        var properties = schema.RootElement.GetProperty("properties");
        Assert.Equal(["content_warnings"], properties.EnumerateObject().Select(p => p.Name));
        Assert.Equal(
            warnings.Order(), properties.GetProperty("content_warnings").GetProperty("properties").EnumerateObject().Select(p => p.Name).Order());
    }

    [Fact]
    public async Task The_classification_prompt_never_carries_the_search_tool_and_the_warning_check_always_does()
    {
        var classification = await BuildAsync(new ClassificationPromptOptions(WebSearch: false));
        await using var ctx = NewContext();
        var check = await new ClassificationPromptBuilder(ctx).BuildWarningCheckAsync(default);
        var opts = new ClassificationOptions();

        Assert.Null(AnthropicClassificationClient.BuildParams(classification, "m", Schema(classification), "msg", opts).Tools);
        Assert.NotNull(AnthropicClassificationClient.BuildParams(check, "m", Schema(check), "msg", opts).Tools);
        Assert.Equal(check.SchemaJson, (await new ClassificationPromptBuilder(ctx).BuildWarningCheckAsync(default)).SchemaJson);
    }

    private static Dictionary<string, JsonElement> Schema(ClassificationPrompt p) =>
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(p.SchemaJson)!;
}
