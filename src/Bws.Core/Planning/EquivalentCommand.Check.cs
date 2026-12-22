using Bws.Core.Querying;

namespace Bws.Core.Planning;

/// <summary>
/// The line of a check - <c>bws check --query "..." --expect "..."</c> - which the window offers under the answer it
/// gave. Not a plan's line, because a check changes nothing, and beside the others because what a shell does to a
/// word is one subject (<see cref="Typed"/>).
/// </summary>
public static partial class EquivalentCommand
{
    /// <summary>
    /// The line that asks what the window asked. Both texts have to read as queries - the caller has already checked
    /// with them.
    /// </summary>
    public static CheckLine Check(string query, string expected)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(expected);

        var (asked, wanted) = (QueryInAShell.Of(query), QueryInAShell.Of(expected));

        return new CheckLine(
            string.Join(' ', Tool, "check", "--query", Typed(asked), "--expect", Typed(wanted)),
            asked.Contains('"', StringComparison.Ordinal) || wanted.Contains('"', StringComparison.Ordinal));
    }
}

/// <summary>A check to run from a script, and where it can be run.</summary>
/// <param name="Text">The line.</param>
/// <param name="PowerShell7Only">
/// Whether a query in it still has quote marks. Windows PowerShell 5.1 takes them away before the program sees them,
/// so <c>name:"any"</c>, a service called any, arrives as <c>name:any</c>, every entry there is - and the answer to
/// that looks like an answer to this. Measured on 5.1 and 7.7, 2026-12-22.
/// </param>
public readonly record struct CheckLine(string Text, bool PowerShell7Only);
