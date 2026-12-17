using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using FlixFind.Data;

namespace FlixFind.Import.Classification;

/// <param name="WebSearch">True when the request lets the model search the web. Changes only the content-warning source rules.</param>
public sealed record ClassificationPromptOptions(bool WebSearch);

/// <summary>Everything that stays the same for every title in a run.</summary>
/// <param name="SystemPrompt">Instructions plus the rendered vocabulary.</param>
/// <param name="SchemaJson">The JSON schema for <c>output_config.format</c>.</param>
/// <param name="Vocabulary">The snapshot both texts were built from; pass it to the result mapper.</param>
/// <param name="Version">Short hash of the prompt and schema, for the audit trail.</param>
/// <param name="WebSearch">True when requests built from this prompt carry the web search tool.</param>
public sealed record ClassificationPrompt(
    string SystemPrompt, string SchemaJson, ClassificationVocabulary Vocabulary, string Version, bool WebSearch = false);

/// <summary>
/// Builds the system prompt and JSON schema from the active vocabulary. Output is deterministic: fixed ordering,
/// invariant formatting and no run-specific values, so every request in a run is byte-identical and the prompt and
/// grammar caches hit.
/// </summary>
public sealed class ClassificationPromptBuilder(FlixFindDbContext db)
{
    public async Task<ClassificationPrompt> BuildAsync(ClassificationPromptOptions options, CancellationToken ct)
    {
        var vocabulary = await ClassificationVocabulary.LoadAsync(db, ct);
        return Build(vocabulary, options);
    }

    public static ClassificationPrompt Build(ClassificationVocabulary vocabulary, ClassificationPromptOptions options)
    {
        var prompt = ClassificationPromptText.Render(vocabulary, options);
        var schema = BuildSchema(vocabulary);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(prompt + "\n" + schema));
        return new ClassificationPrompt(prompt, schema, vocabulary, Convert.ToHexString(hash)[..12].ToLowerInvariant());
    }

    /// <summary>
    /// The prompt for the second pass: only the warnings, with web search on. The schema is the same for every title
    /// (the per-title user message says which warnings to check), so the grammar cache keeps hitting.
    /// </summary>
    public async Task<ClassificationPrompt> BuildWarningCheckAsync(CancellationToken ct) =>
        BuildWarningCheck(await ClassificationVocabulary.LoadAsync(db, ct));

    public static ClassificationPrompt BuildWarningCheck(ClassificationVocabulary vocabulary)
    {
        var prompt = ClassificationPromptText.RenderWarningCheck(vocabulary);
        var schema = BuildWarningSchema(vocabulary);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(prompt + "\n" + schema));
        return new ClassificationPrompt(prompt, schema, vocabulary, "warnings-" + Convert.ToHexString(hash)[..12].ToLowerInvariant(), WebSearch: true);
    }

    private static string BuildWarningSchema(ClassificationVocabulary vocab)
    {
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteString("type", "object");
            w.WriteStartObject("properties");
            WriteContentWarnings(w, vocab);
            w.WriteEndObject();
            WriteRequired(w, [ClassificationFields.ContentWarnings]);
            w.WriteBoolean("additionalProperties", false);
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static string BuildSchema(ClassificationVocabulary vocab)
    {
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            string[] required =
            [
                ClassificationFields.Knowledge,
                .. ClassificationFields.SingleChoice,
                ClassificationFields.CentralGenres, ClassificationFields.OtherGenres,
                ClassificationFields.CentralTags, ClassificationFields.OtherTags,
                ClassificationFields.StoryElements, ClassificationFields.People, ClassificationFields.Events,
                ClassificationFields.Places, ClassificationFields.Subjects, ClassificationFields.Overview,
                ClassificationFields.ContentWarnings, ClassificationFields.Uncertain, ClassificationFields.MissingVocabulary,
            ];

            w.WriteStartObject();
            w.WriteString("type", "object");
            w.WriteStartObject("properties");

            WriteEnum(w, ClassificationFields.Knowledge, ClassificationFields.KnowledgeValues.All);
            foreach (var field in ClassificationFields.SingleChoice)
                WriteEnum(w, field, vocab.SingleChoice[field].Select(e => e.Slug));

            var genres = vocab.Genres.Select(e => e.Slug).ToList();
            var tags = vocab.Tags.Select(e => e.Slug).ToList();
            WriteEnumArray(w, ClassificationFields.CentralGenres, genres);
            WriteEnumArray(w, ClassificationFields.OtherGenres, genres);
            WriteEnumArray(w, ClassificationFields.CentralTags, tags);
            WriteEnumArray(w, ClassificationFields.OtherTags, tags);

            foreach (var field in new[] { ClassificationFields.StoryElements, ClassificationFields.People, ClassificationFields.Events, ClassificationFields.Places, ClassificationFields.Subjects })
                WriteStringArray(w, field);

            w.WriteStartObject(ClassificationFields.Overview);
            w.WriteString("type", "string");
            w.WriteEndObject();

            WriteContentWarnings(w, vocab);

            WriteStringArray(w, ClassificationFields.Uncertain);
            WriteStringArray(w, ClassificationFields.MissingVocabulary);

            w.WriteEndObject(); // properties
            WriteRequired(w, required);
            w.WriteBoolean("additionalProperties", false);
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteContentWarnings(Utf8JsonWriter w, ClassificationVocabulary vocab)
    {
        w.WriteStartObject(ClassificationFields.ContentWarnings);
        w.WriteString("type", "object");
        w.WriteStartObject("properties");
        foreach (var warning in vocab.Warnings)
        {
            w.WriteStartObject(warning.Slug);
            w.WriteString("type", "object");
            w.WriteStartObject("properties");
            WriteEnum(w, ClassificationFields.Status, ClassificationFields.WarningStatuses.All);
            w.WriteStartObject(ClassificationFields.Note);
            w.WriteString("type", "string");
            w.WriteEndObject();
            w.WriteStartObject(ClassificationFields.Source);
            w.WriteString("type", "string");
            w.WriteEndObject();
            w.WriteEndObject();
            WriteRequired(w, [ClassificationFields.Status, ClassificationFields.Note, ClassificationFields.Source]);
            w.WriteBoolean("additionalProperties", false);
            w.WriteEndObject();
        }
        w.WriteEndObject();
        WriteRequired(w, vocab.Warnings.Select(x => x.Slug));
        w.WriteBoolean("additionalProperties", false);
        w.WriteEndObject();
    }

    private static void WriteEnum(Utf8JsonWriter w, string name, IEnumerable<string> values)
    {
        w.WriteStartObject(name);
        w.WriteString("type", "string");
        w.WriteStartArray("enum");
        foreach (var v in values) w.WriteStringValue(v);
        w.WriteEndArray();
        w.WriteEndObject();
    }

    private static void WriteEnumArray(Utf8JsonWriter w, string name, IEnumerable<string> values)
    {
        w.WriteStartObject(name);
        w.WriteString("type", "array");
        w.WriteStartObject("items");
        w.WriteString("type", "string");
        w.WriteStartArray("enum");
        foreach (var v in values) w.WriteStringValue(v);
        w.WriteEndArray();
        w.WriteEndObject();
        w.WriteEndObject();
    }

    private static void WriteStringArray(Utf8JsonWriter w, string name)
    {
        w.WriteStartObject(name);
        w.WriteString("type", "array");
        w.WriteStartObject("items");
        w.WriteString("type", "string");
        w.WriteEndObject();
        w.WriteEndObject();
    }

    private static void WriteRequired(Utf8JsonWriter w, IEnumerable<string> names)
    {
        w.WriteStartArray("required");
        foreach (var n in names) w.WriteStringValue(n);
        w.WriteEndArray();
    }
}
