using System.Text.Json;

namespace FlixFind.Api.Common;

/// <summary>
/// Reads enums from query strings the way the API writes them in JSON: camelCase names, matched without
/// regard to case. Built-in query binding is case-sensitive and would reject "mood" for <c>TagType.Mood</c>.
/// </summary>
public static class EnumQuery
{
    private static readonly JsonNamingPolicy Naming = JsonNamingPolicy.CamelCase;

    public static bool TryParse<TEnum>(string? text, out TEnum value) where TEnum : struct, Enum
    {
        foreach (var candidate in Enum.GetValues<TEnum>())
        {
            if (string.Equals(Naming.ConvertName(candidate.ToString()), text?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                value = candidate;
                return true;
            }
        }
        value = default;
        return false;
    }

    /// <summary>The names a client may send, in the same camelCase the JSON uses.</summary>
    public static string[] Names<TEnum>() where TEnum : struct, Enum =>
        Enum.GetNames<TEnum>().Select(Naming.ConvertName).ToArray();
}
