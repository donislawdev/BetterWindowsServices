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
    public static string Check(string query, string expected)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(expected);

        return string.Join(' ', Tool, "check", "--query", Typed(QueryInAShell.Of(query)), "--expect", Typed(QueryInAShell.Of(expected)));
    }
}
