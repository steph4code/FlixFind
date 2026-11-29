namespace FlixFind.Import;

/// <summary>Argument rules for `dotnet run -- [--limit N] [--force-download]`.</summary>
internal static class ImportArguments
{
    public const string Usage =
        "Usage: dotnet run -- [--limit N] [--force-download]  (N must be a positive whole number)";

    // Any mix of "--limit N" (N a positive whole number) and "--force-download", each at most once.
    public static bool IsValid(string[] args) => TryParse(args, out _, out _);

    public static int? ReadLimit(string[] args) => TryParse(args, out var limit, out _) ? limit : null;

    public static bool ReadForceDownload(string[] args) => TryParse(args, out _, out var force) && force;

    private static bool TryParse(string[] args, out int? limit, out bool forceDownload)
    {
        limit = null;
        forceDownload = false;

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
                default:
                    limit = null;
                    forceDownload = false;
                    return false;
            }
        }

        return true;
    }
}
