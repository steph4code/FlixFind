namespace FlixFind.Import.Pipeline;

/// <summary>
/// The rule that lets countries take turns. A run that only has room for some titles should not fill up with the country
/// that has the most votes (the US). Each country with enough titles is a group, every smaller one shares one "other"
/// group, and the groups then take turns: each one's most-voted title first, then each one's second, and so on.
/// The turn number is a title's position inside its group.
/// </summary>
public static class RegionTurns
{
    /// <summary>
    /// SQL for the group of a row: its country when that country has at least <paramref name="minParameter"/> rows in the
    /// query, otherwise the empty string. Use inside a SELECT that sees all the rows (it counts with a window function).
    /// </summary>
    public static string GroupSql(string countryColumn, string minParameter) =>
        $"CASE WHEN {countryColumn} IS NOT NULL AND count(*) OVER (PARTITION BY {countryColumn}) >= {minParameter} THEN {countryColumn} ELSE '' END";
}
