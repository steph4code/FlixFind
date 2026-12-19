namespace FlixFind.Import;

/// <summary>Asks a person to confirm a step that costs money, before it runs.</summary>
internal static class ImportConfirmation
{
    /// <summary>
    /// True when the run may go ahead. A person at a terminal is shown <paramref name="what"/> and has to answer yes;
    /// <c>--yes</c> and a run with no terminal (a scheduler, a script) go ahead without asking.
    /// </summary>
    public static bool Confirm(string what, bool yes, bool hasTerminal, TextReader input, TextWriter output)
    {
        if (yes || !hasTerminal) return true;

        output.Write($"{what}. Continue? [y/N] ");
        var answer = input.ReadLine()?.Trim();
        return answer is not null && (answer.Equals("y", StringComparison.OrdinalIgnoreCase) || answer.Equals("yes", StringComparison.OrdinalIgnoreCase));
    }
}
