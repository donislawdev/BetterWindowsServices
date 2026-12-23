using Bws.Core;
using Bws.Core.Planning;
using Bws.Core.Snapshots;

namespace Bws.Gui.ViewModels;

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
