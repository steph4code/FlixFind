using System.Text.Json;

namespace FlixFind.Ai;

/// <summary>Writes the repeated pieces of a JSON schema. Output is deterministic, so prompt and grammar caches keep hitting.</summary>
public static class JsonSchemaWriter
{
    public static void WriteEnum(Utf8JsonWriter w, string name, IEnumerable<string> values)
    {
        w.WriteStartObject(name);
        w.WriteString("type", "string");
        w.WriteStartArray("enum");
        foreach (var v in values) w.WriteStringValue(v);
        w.WriteEndArray();
        w.WriteEndObject();
    }

    public static void WriteEnumArray(Utf8JsonWriter w, string name, IEnumerable<string> values)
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

    public static void WriteStringArray(Utf8JsonWriter w, string name)
    {
        w.WriteStartObject(name);
        w.WriteString("type", "array");
        w.WriteStartObject("items");
        w.WriteString("type", "string");
        w.WriteEndObject();
        w.WriteEndObject();
    }

    public static void WriteRequired(Utf8JsonWriter w, IEnumerable<string> names)
    {
        w.WriteStartArray("required");
        foreach (var n in names) w.WriteStringValue(n);
        w.WriteEndArray();
    }
}
