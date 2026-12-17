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

            JsonSchemaWriter.WriteEnum(w, SearchIntentFields.Kind, SearchIntentFields.KindValues);
            // Countries and languages are plain strings: about 700 enum values made the compiled grammar too large for
            // the API. The prompt lists the codes and SearchVocabulary.FindCountry/FindLanguage normalize what comes back.
            JsonSchemaWriter.WriteStringArray(w, SearchIntentFields.OriginCountries);
            JsonSchemaWriter.WriteStringArray(w, SearchIntentFields.ExcludeOriginCountries);
            WriteCodeArray(w, SearchIntentFields.OriginRegions, v.Regions);
            JsonSchemaWriter.WriteStringArray(w, SearchIntentFields.OriginalLanguages);

            WriteScalar(w, SearchIntentFields.YearMin, "integer");
            WriteScalar(w, SearchIntentFields.YearMax, "integer");
            WriteScalar(w, SearchIntentFields.MaxRuntimeMinutes, "integer");
            WriteScalar(w, SearchIntentFields.MaxSeasons, "integer");
            JsonSchemaWriter.WriteEnum(w, SearchIntentFields.SeriesFinished, SearchIntentFields.SeriesFinishedValues);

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
            WriteScalar(w, SearchIntentFields.MinImdbRating, "number");
            JsonSchemaWriter.WriteEnum(w, SearchIntentFields.Sort, SearchIntentFields.SortValues);
            WriteReferenceTitles(w);
            WriteScalar(w, SearchIntentFields.SearchText, "string");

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

    /// <summary>A plain scalar. "Not mentioned" is 0 or an empty string; the mapper reads it as null. No <c>anyOf</c> with null: that made the compiled grammar too large.</summary>
    private static void WriteScalar(Utf8JsonWriter w, string name, string type)
    {
        w.WriteStartObject(name);
        w.WriteString("type", type);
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
        WriteScalar(w, SearchIntentFields.Year, "integer");
        w.WriteEndObject();
        JsonSchemaWriter.WriteRequired(w, [SearchIntentFields.Title, SearchIntentFields.Year]);
        w.WriteBoolean("additionalProperties", false);
        w.WriteEndObject();
        w.WriteEndObject();
    }
}
