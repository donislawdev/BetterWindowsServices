using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// The line to type that a refusal ends on, about the entry the person named.
///
/// <b>Put together the way every other line this tool hands out is</b> (<see cref="EquivalentCommand.Line"/>), and not
/// written into the sentence around the name: a name that begins with a dash is read as a switch nobody has unless it
/// stands after <c>--</c> with every switch in front of it, so an example with the name in the middle was refused on
/// paste. Every key here is asked for by a test that types the line back into this tool.
/// </summary>
internal static class Examples
{
    private const string DryRun = "--dry-run";
    private const string ANote = "\"Restart only after 22:00\"";

    /// <summary>What follows the name, and the switches, of each example: the verb, the values, the switches.</summary>
    private static readonly Dictionary<string, (string Verb, string[] Values, string[] Switches)> Lines = new(StringComparer.Ordinal)
    {
        ["cli.missingStartType"] = ("start-type", ["manual"], [DryRun]),
        ["cli.timeoutNeedsStop"] = ("start-type", ["disabled"], ["--stop", "--timeout", "90", DryRun]),
        ["cli.missingAccount"] = ("account", ["LocalService"], [DryRun]),
        ["cli.dependentsNeedRestart"] = ("account", ["LocalService"], ["--restart", "--dependents", DryRun]),
        ["cli.recovery.nothing"] = ("recovery", ["restart:1m", "restart:5m"], ["--reset", "1d", DryRun]),
        ["cli.notes.tagsMissing"] = ("tag", ["prod"], []),
        ["cli.notes.noteMissing"] = ("note", [ANote], []),
        ["cli.notes.noteInOnePiece"] = ("note", [ANote], []),
        ["cli.notes.removeTakesNoText"] = ("note", [], ["--remove"]),
        ["cli.notes.mistake.TooManyTags"] = ("tag", ["TAG"], ["--remove"])
    };

    /// <summary>The refusals that end on a line to type.</summary>
    internal static IReadOnlyCollection<string> Keys => Lines.Keys;

    /// <summary>The line for this refusal, empty when its sentence carries none.</summary>
    internal static string For(string key, string serviceName) =>
        Lines.TryGetValue(key, out var line)
            ? EquivalentCommand.Line(line.Verb, serviceName, line.Values, line.Switches)
            : string.Empty;
}
