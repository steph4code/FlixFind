using FlixFind.Import.Pipeline;

namespace FlixFind.Import;

/// <summary>Argument rules for `dotnet run -- [--limit N] [--force-download] [--skip-imdb] [--skip-tmdb] [--skip-classification] [--skip-embedding]`.</summary>
internal static class ImportArguments
{
    public const string Usage =
        "Usage: dotnet run -- [--limit N] [--force-download] [--skip-imdb] [--skip-tmdb] [--skip-classification] [--skip-embedding]  (N must be a positive whole number)";

    // Any mix of "--limit N" (N a positive whole number), "--force-download" and the --skip-<group> flags, each at most once.
    public static bool IsValid(string[] args) => TryParse(args, out _, out _, out _);

    public static int? ReadLimit(string[] args) => TryParse(args, out var limit, out _, out _) ? limit : null;

    public static bool ReadForceDownload(string[] args) => TryParse(args, out _, out var force, out _) && force;

    public static IReadOnlySet<ImportGroup> ReadSkipped(string[] args) =>
        TryParse(args, out _, out _, out var skip) ? skip : new HashSet<ImportGroup>();

    private static bool TryParse(string[] args, out int? limit, out bool forceDownload, out HashSet<ImportGroup> skip)
    {
        limit = null;
        forceDownload = false;
        skip = [];

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--limit" when limit is null && i + 1 < args.Length
                                    && int.TryParse(args[i + 1], out var n) && n > 0:
                    limit = n;
                    i++;
                    break;
                case "--force-download" when !forceDownload:
                    forceDownload = true;
                    break;
                case var flag when TryReadSkipFlag(flag, out var group) && skip.Add(group):
                    break;
                default:
                    limit = null;
                    forceDownload = false;
                    skip = [];
                    return false;
            }
        }

        return true;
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
