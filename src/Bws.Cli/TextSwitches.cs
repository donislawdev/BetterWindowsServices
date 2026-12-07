namespace Bws.Cli;

/// <summary>
/// The switches that carry free text, read as they go past - <c>--note</c> on snapshot create, <c>--expect</c>
/// on check and <c>--saved</c> on list and check, each with its value after it or after an <c>=</c>. Since
/// 2026-12-01, and <c>--saved</c> since 2026-12-07.
///
/// <b>A small collector of its own rather than more branches in <c>CommandLine.Read</c></b>, the pattern
/// <see cref="RecoverySwitches"/> set: that method is the longest in the product and an exemption backlog 24
/// has been asking to split, and the file holding it stood on the size ceiling of the longest shipped file
/// on the day check arrived. <c>--note</c> moved here from there without a change in what it does, so the
/// file came down rather than up.
/// </summary>
internal sealed class TextSwitches
{
    /// <summary>What the person wants their future self to know about a snapshot.</summary>
    internal const string Note = "--note";

    /// <summary>What every entry a check is about should be like, as a query.</summary>
    internal const string Expect = "--expect";

    /// <summary>A search saved in the window, asked for by the name it was saved under - in place of --query.</summary>
    internal const string Saved = "--saved";

    /// <summary>The three, as typed - and the ones <see cref="CommandLine"/> counts as carrying a value.</summary>
    internal static readonly string[] Names = [Note, Expect, Saved];

    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    /// <summary>What was given, as typed. Null where a switch was not given or had no value.</summary>
    internal TextValues Values =>
        new(_values.GetValueOrDefault(Note), _values.GetValueOrDefault(Expect), _values.GetValueOrDefault(Saved));

    /// <summary>
    /// Takes one of the three with its value, noting it as given - or as incomplete when the value is missing.
    /// False for any other argument, which the reader then reads itself.
    ///
    /// <b>An empty note is a note, and an empty expectation or saved name is a value missing.</b>
    /// <c>--note=</c> has always written a snapshot whose note is empty, which is not the same as one with
    /// none. An empty <c>--expect</c> would expect nothing and so pass everything - the green light on a typo
    /// that the refusal of an empty <c>--query</c> exists to prevent, so it is refused the same way. No search
    /// can be saved under an empty name, so an empty <c>--saved</c> is the same mistake as an empty query.
    /// </summary>
    internal bool Take(string[] arguments, ref int index, List<string> given, List<string> incomplete)
    {
        var argument = arguments[index];

        foreach (var name in Names)
        {
            string? value;

            if (argument.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))
            {
                value = argument[(name.Length + 1)..];
            }
            else if (Arguments.Matches(argument, name))
            {
                // A switch asked for and not given its value is a mistake, not an empty value. Writing the
                // snapshot anyway would lose the one thing the person was in the middle of saying about it.
                value = Arguments.NeedsValue(arguments, index) ? null : arguments[++index];
            }
            else
            {
                continue;
            }

            given.Add(name);

            if (value is null || (name != Note && string.IsNullOrWhiteSpace(value)))
            {
                incomplete.Add(name);
            }
            else
            {
                _values[name] = value;
            }

            return true;
        }

        return false;
    }
}

/// <summary>The free text a command line carried - see <see cref="TextSwitches"/>.</summary>
/// <param name="Note">The snapshot's note. Null when none was given, which is not the same as an empty one.</param>
/// <param name="Expect">What a check expects, as typed. Null when none was given.</param>
/// <param name="Saved">The name of a saved search, as typed. Null when none was given.</param>
internal sealed record TextValues(string? Note, string? Expect, string? Saved)
{
    /// <summary>Nothing given.</summary>
    internal static TextValues None { get; } = new(Note: null, Expect: null, Saved: null);
}
