using FlixFind.Import.Pipeline;

namespace FlixFind.Import;

/// <summary>Argument rules for `dotnet run -- [--limit N] [--classify-limit N] [--classify-exclude-country XX] [--force-download] [--skip-imdb] [--skip-tmdb] [--skip-classification] [--skip-embedding]`.</summary>
internal static class ImportArguments
{
    public const string Usage =
        "Usage: dotnet run -- [--limit N] [--classify-limit N] [--classify-exclude-country XX] [--force-download] [--skip-imdb] [--skip-tmdb] [--skip-classification] [--skip-embedding]  (N must be a positive whole number, XX a country code like US)";

    private sealed record Parsed(int? Limit, int? ClassifyLimit, string? ExcludeCountry, bool ForceDownload, IReadOnlySet<ImportGroup> Skip);

    // Any mix of "--limit N" and "--classify-limit N" (N a positive whole number), "--force-download" and the --skip-<group> flags, each at most once.
    public static bool IsValid(string[] args) => TryParse(args) is not null;

    public static int? ReadLimit(string[] args) => TryParse(args)?.Limit;

    public static int? ReadClassifyLimit(string[] args) => TryParse(args)?.ClassifyLimit;

    public static string? ReadClassifyExcludeCountry(string[] args) => TryParse(args)?.ExcludeCountry;

    public static bool ReadForceDownload(string[] args) => TryParse(args)?.ForceDownload ?? false;

    public static IReadOnlySet<ImportGroup> ReadSkipped(string[] args) => TryParse(args)?.Skip ?? new HashSet<ImportGroup>();

    private static Parsed? TryParse(string[] args)
    {
        int? limit = null;
        int? classifyLimit = null;
        string? excludeCountry = null;
        var forceDownload = false;
        var skip = new HashSet<ImportGroup>();

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--limit" when limit is null && TryReadCount(args, i + 1, out var n):
                    limit = n;
                    i++;
                    break;
                case "--classify-limit" when classifyLimit is null && TryReadCount(args, i + 1, out var c):
                    classifyLimit = c;
                    i++;
                    break;
                case "--classify-exclude-country" when excludeCountry is null && TryReadCountry(args, i + 1, out var country):
                    excludeCountry = country;
                    i++;
                    break;
                case "--force-download" when !forceDownload:
                    forceDownload = true;
                    break;
                case var flag when TryReadSkipFlag(flag, out var group) && skip.Add(group):
                    break;
                default:
                    return null;
            }
        }

        return new Parsed(limit, classifyLimit, excludeCountry, forceDownload, skip);
    }

    // A two-letter uppercase ISO country code, the form catalog.title.origin_countries uses.
    private static bool TryReadCountry(string[] args, int index, out string country)
    {
        country = index < args.Length ? args[index] : "";
        return country.Length == 2 && country.All(char.IsAsciiLetterUpper);
    }

    private static bool TryReadCount(string[] args, int index, out int count)
    {
        count = 0;
        return index < args.Length && int.TryParse(args[index], out count) && count > 0;
    }

    private static bool TryReadSkipFlag(string arg, out ImportGroup group)
    {
        foreach (var candidate in Enum.GetValues<ImportGroup>())
        {
            if (ImportGroups.Flag(candidate) != arg) continue;
            group = candidate;
            return true;
        }

        group = default;
        return false;
    }
}
