using System.Globalization;
using Bws.Core;
using Bws.Core.Planning;
using Bws.Core.Snapshots;

namespace Bws.Screens;

/// <summary>
/// The recovery cells: the five "When it fails" columns, which the details panel shows as well, and what a recovery
/// step of a plan writes. The sentences are put together in the core (<see cref="Bws.Core.Sentences.RecoveryPhrases"/>),
/// so a cell, a plan and a comparison say one recovery the same way.
/// </summary>
internal static class RecoveryWords
{
    /// <summary>What stands between two items of the list, which here is one line.</summary>
    private const string Between = ", ";

    /// <summary>The list on one line: "1: restart after 120 s, 2: restart after 300 s, 3+: no action".</summary>
    internal static string Actions(Reading<RecoverySettings> reading) =>
        CellFaces.Say(reading, settings => Phrases.Recovery.Actions(RecoveryDocument.Of(settings), Between));

    /// <summary>When the count starts from 1 again - empty for a list with no items, where it decides nothing.</summary>
    /// <summary>
    /// The same in as few words as the details have room for: "Restart after 5 s, 2 times, then no action". What happens
    /// after the last one again and again is what stands last, so nothing is lost by not numbering them.
    /// </summary>
    internal static string Short(Reading<RecoverySettings> reading) => CellFaces.Say(reading, settings =>
    {
        var recovery = RecoveryDocument.Of(settings);

        if (recovery.Actions.Count < 2)
        {
            return Phrases.Recovery.Actions(recovery, Between);
        }

        var steps = Together(recovery.Actions.Select(Phrases.Recovery.Action));
        var said = steps.Select((step, at) => step.Times > 1 && at < steps.Count - 1 ? Texts.Of("gui.pane.ifItFails.times", step.Word, step.Times) : step.Word);
        var whole = said.Aggregate((before, next) => Texts.Of("gui.pane.ifItFails.then", before, next));

        return string.Concat(whole[..1].ToUpper(CultureInfo.CurrentCulture), whole[1..]);
    });

    /// <summary>The same step several times in a row as one, with how many times.</summary>
    private static List<(string Word, int Times)> Together(IEnumerable<string> words)
    {
        var steps = new List<(string Word, int Times)>();

        foreach (var word in words)
        {
            if (steps.Count > 0 && steps[^1].Word == word)
            {
                steps[^1] = (word, steps[^1].Times + 1);
            }
            else
            {
                steps.Add((word, 1));
            }
        }

        return steps;
    }

    internal static string Reset(Reading<RecoverySettings> reading) =>
        CellFaces.Say(reading, settings => Phrases.Recovery.Reset(RecoveryDocument.Of(settings)) ?? string.Empty);

    /// <summary>Whether a stop with an error counts as a failure too - empty for a list with no items.</summary>
    internal static string OnNonCrashFailures(Reading<RecoverySettings> reading) =>
        CellFaces.Say(reading, settings => settings.List.Items.Count == 0
            ? string.Empty
            : Texts.Of(settings.OnNonCrashFailures ? "gui.cell.yes" : "gui.cell.no"));

    /// <summary>The program, and said to be unused when no item runs a program - empty when none is named.</summary>
    internal static string Command(Reading<RecoverySettings> reading) =>
        CellFaces.Say(reading, settings => Phrases.Recovery.Command(RecoveryDocument.Of(settings)) ?? string.Empty);

    /// <summary>The message before a restart of the computer, the same way as the program.</summary>
    internal static string RebootMessage(Reading<RecoverySettings> reading) =>
        CellFaces.Say(reading, settings => Phrases.Recovery.RebootMessage(RecoveryDocument.Of(settings)) ?? string.Empty);

    /// <summary>
    /// What one recovery step writes, on one line - the parts it names and nothing else, in the words a
    /// comparison uses, so the plan and the comparison after it say a change the same way. A part named to
    /// be removed says so, where the comparison would leave it out: a step that removes the program must
    /// not read as a step about nothing.
    /// </summary>
    internal static string Written(RecoveryChange change)
    {
        ArgumentNullException.ThrowIfNull(change);

        var recovery = RecoveryDocument.Of(change.To);

        string?[] parts =
        [
            change.Writes(RecoveryParts.Actions) ? Phrases.Recovery.Actions(recovery, Between) : null,
            change.Writes(RecoveryParts.ResetPeriod) ? Phrases.Recovery.Reset(recovery) : null,
            !change.Writes(RecoveryParts.Command) ? null
                : recovery.Command is { } command ? Texts.Of("gui.recovery.line.command", command)
                : Texts.Of("gui.recovery.written.noCommand"),
            !change.Writes(RecoveryParts.RebootMessage) ? null
                : recovery.RebootMessage is { } message ? Texts.Of("gui.recovery.line.message", message)
                : Texts.Of("gui.recovery.written.noMessage"),
            !change.Writes(RecoveryParts.OnNonCrashFailures) ? null
                : change.To.OnNonCrashFailures ? Texts.Of("gui.recovery.line.nonCrash")
                : Texts.Of("gui.recovery.written.crashesOnly")
        ];

        return string.Join(", ", parts.OfType<string>());
    }
}
