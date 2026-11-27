namespace FlixFind.Import;

/// <summary>Argument rules for `dotnet run -- [--limit N]`.</summary>
internal static class ImportArguments
{
    public const string Usage = "Usage: dotnet run -- [--limit N]  (N must be a positive whole number)";

    // Either no arguments, or exactly "--limit N" with N a positive whole number.
    public static bool IsValid(string[] args) =>
        args.Length == 0
        || (args is ["--limit", var value] && int.TryParse(value, out var n) && n > 0);

    public static int? ReadLimit(string[] args) => args.Length == 2 ? int.Parse(args[1]) : null;
}
