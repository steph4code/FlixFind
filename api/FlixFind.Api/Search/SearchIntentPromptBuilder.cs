using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using FlixFind.Ai;

namespace FlixFind.Api.Search;

/// <summary>Everything that stays the same for every search until the vocabulary changes.</summary>
/// <param name="SystemPrompt">Instructions plus the rendered vocabulary.</param>
/// <param name="SchemaJson">The JSON schema for <c>output_config.format</c>.</param>
/// <param name="Vocabulary">The snapshot both texts were built from; pass it to the mapper.</param>
/// <param name="Version">Short hash of the prompt and schema. Part of every cache key.</param>
public sealed record SearchIntentPrompt(string SystemPrompt, string SchemaJson, SearchVocabulary Vocabulary, string Version);

/// <summary>
/// Builds the system prompt and JSON schema from the search vocabulary. Output is deterministic: fixed ordering,
/// invariant formatting and no per-request values, so the prompt cache and the grammar cache keep hitting.
/// </summary>
public static class SearchIntentPromptBuilder
{
    private const string GenreDef = "genre";
    private const string TagDef = "tag";

    public static SearchIntentPrompt Build(SearchVocabulary vocabulary)
    {
        var prompt = SearchIntentPromptText.Render(vocabulary);
        var schema = BuildSchema(vocabulary);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(prompt + "\n" + schema));
        return new SearchIntentPrompt(prompt, schema, vocabulary, Convert.ToHexString(hash)[..12].ToLowerInvariant());
    }

    private static string BuildSchema(SearchVocabulary v)
    {
        var classification = v.Classification;
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteString("type", "object");

            // Genres and tags are listed twice (include and exclude); define each list once.
            w.WriteStartObject("$defs");
            WriteDef(w, GenreDef, classification.Genres.Select(g => g.Slug));
            WriteDef(w, TagDef, classification.Tags.Select(t => t.Slug));
            w.WriteEndObject();

            w.WriteStartObject("properties");

            WriteNullableEnum(w, SearchIntentFields.Kind, SearchIntentFields.KindValues);
            WriteCodeArray(w, SearchIntentFields.OriginCountries, v.Countries.Select(c => c.Code));
            WriteCodeArray(w, SearchIntentFields.ExcludeOriginCountries, v.Countries.Select(c => c.Code));
            WriteCodeArray(w, SearchIntentFields.OriginRegions, v.Regions);
            WriteCodeArray(w, SearchIntentFields.OriginalLanguages, v.Languages.Select(l => l.Code));

            WriteNullable(w, SearchIntentFields.YearMin, "integer");
            WriteNullable(w, SearchIntentFields.YearMax, "integer");
            WriteNullable(w, SearchIntentFields.MaxRuntimeMinutes, "integer");
            WriteNullable(w, SearchIntentFields.MaxSeasons, "integer");
            WriteNullable(w, SearchIntentFields.SeriesFinished, "boolean");

            foreach (var (field, intent) in SearchIntentFields.SingleChoice)
                WriteCodeArray(w, intent, classification.SingleChoice[field].Select(e => e.Slug));

            WriteDefArray(w, SearchIntentFields.IncludeGenres, GenreDef);
            WriteDefArray(w, SearchIntentFields.ExcludeGenres, GenreDef);
            WriteDefArray(w, SearchIntentFields.IncludeTags, TagDef);
            WriteDefArray(w, SearchIntentFields.ExcludeTags, TagDef);
            WriteCodeArray(w, SearchIntentFields.ExcludeContentWarnings, classification.Warnings.Select(x => x.Slug));

            foreach (var field in new[]
                     {
                         SearchIntentFields.People, SearchIntentFields.Events, SearchIntentFields.Places,
                         SearchIntentFields.Subjects, SearchIntentFields.Credits,
                     })
                JsonSchemaWriter.WriteStringArray(w, field);

            WriteCodeArray(w, SearchIntentFields.StreamingServices, v.Services.Select(s => s.Slug));
            WriteNullable(w, SearchIntentFields.MinImdbRating, "number");
            WriteNullableEnum(w, SearchIntentFields.Sort, SearchIntentFields.SortValues);
            WriteReferenceTitles(w);
            WriteNullable(w, SearchIntentFields.SearchText, "string");

            w.WriteEndObject(); // properties
            JsonSchemaWriter.WriteRequired(w, SearchIntentFields.All);
            w.WriteBoolean("additionalProperties", false);
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteDef(Utf8JsonWriter w, string name, IEnumerable<string> values)
    {
        w.WriteStartObject(name);
        w.WriteString("type", "string");
        var list = values.ToList();
        if (list.Count > 0) WriteEnumValues(w, list);
        w.WriteEndObject();
    }

    private static void WriteEnumValues(Utf8JsonWriter w, IEnumerable<string> values)
    {
        w.WriteStartArray("enum");
        foreach (var v in values) w.WriteStringValue(v);
        w.WriteEndArray();
    }

    private static void WriteDefArray(Utf8JsonWriter w, string name, string def)
    {
        w.WriteStartObject(name);
        w.WriteString("type", "array");
        w.WriteStartObject("items");
        w.WriteString("$ref", "#/$defs/" + def);
        w.WriteEndObject();
        w.WriteEndObject();
    }

    /// <summary>A list restricted to the given values. An empty enum is not a valid schema, so an empty lookup becomes a plain string list; the mapper drops unknown values anyway.</summary>
    private static void WriteCodeArray(Utf8JsonWriter w, string name, IEnumerable<string> values)
    {
        var list = values.ToList();
        if (list.Count == 0) JsonSchemaWriter.WriteStringArray(w, name);
        else JsonSchemaWriter.WriteEnumArray(w, name, list);
    }

    /// <summary>"Not mentioned" is null: <c>anyOf [{type}, {type: null}]</c>, the nullable form structured outputs document.</summary>
    private static void WriteNullable(Utf8JsonWriter w, string name, string type)
    {
        w.WriteStartObject(name);
        w.WriteStartArray("anyOf");
        w.WriteStartObject();
        w.WriteString("type", type);
        w.WriteEndObject();
        WriteNullType(w);
        w.WriteEndArray();
        w.WriteEndObject();
    }

    private static void WriteNullableEnum(Utf8JsonWriter w, string name, IEnumerable<string> values)
    {
        w.WriteStartObject(name);
        w.WriteStartArray("anyOf");
        w.WriteStartObject();
        w.WriteString("type", "string");
        WriteEnumValues(w, values);
        w.WriteEndObject();
        WriteNullType(w);
        w.WriteEndArray();
        w.WriteEndObject();
    }

    private static void WriteNullType(Utf8JsonWriter w)
    {
        w.WriteStartObject();
        w.WriteString("type", "null");
        w.WriteEndObject();
    }

    private static void WriteReferenceTitles(Utf8JsonWriter w)
    {
        w.WriteStartObject(SearchIntentFields.ReferenceTitles);
        w.WriteString("type", "array");
        w.WriteStartObject("items");
        w.WriteString("type", "object");
        w.WriteStartObject("properties");
        w.WriteStartObject(SearchIntentFields.Title);
        w.WriteString("type", "string");
        w.WriteEndObject();
        WriteNullable(w, SearchIntentFields.Year, "integer");
        w.WriteEndObject();
        JsonSchemaWriter.WriteRequired(w, [SearchIntentFields.Title, SearchIntentFields.Year]);
        w.WriteBoolean("additionalProperties", false);
        w.WriteEndObject();
        w.WriteEndObject();
    }
}
