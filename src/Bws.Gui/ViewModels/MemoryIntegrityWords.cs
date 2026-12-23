using System.Globalization;
using System.IO;
using Bws.Core;
using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// What the driver check says in the window - the sentences over the table and the cells in it. The command line
/// has its own copy in its own file of texts, the way every other answer the two share does.
///
/// <b>An arm per member with its key written out</b>, so a member without words refuses rather than drawing an
/// empty cell, and the guard over text keys finds every key where it is used.
/// </summary>
internal static class MemoryIntegrityWords
{
    /// <summary>Whether Memory integrity is on now, or that Windows did not say.</summary>
    internal static string State(Reading<MemoryIntegrityState> state) => state.Outcome != ReadOutcome.Present
        ? Texts.Of("gui.memoryIntegrity.state.unknown", state.Reason ?? string.Empty, state.ErrorCode)
        : state.Value switch
        {
            MemoryIntegrityState.On => Texts.Of("gui.memoryIntegrity.state.on"),
            MemoryIntegrityState.AuditOnly => Texts.Of("gui.memoryIntegrity.state.auditOnly"),
            _ => Texts.Of("gui.memoryIntegrity.state.off")
        };

    /// <summary>The answer in one sentence, with how many files it is about.</summary>
    internal static string Verdict(MemoryIntegrityReport report)
    {
        var (blocked, recorded) = (report.Count(DriverFinding.WouldBeBlocked), report.Count(DriverFinding.RecordedByWindows));

        return (report.Checked, blocked, recorded) switch
        {
            (0, _, _) => Texts.Of("gui.memoryIntegrity.verdict.nothing"),
            (_, 0, 0) => Texts.Of("gui.memoryIntegrity.verdict.none", report.Checked),
            (_, _, 0) => Texts.Of("gui.memoryIntegrity.verdict.blocked", report.Checked, blocked),
            (_, 0, _) => Texts.Of("gui.memoryIntegrity.verdict.recorded", report.Checked, recorded),
            _ => Texts.Of("gui.memoryIntegrity.verdict.both", report.Checked, blocked, recorded)
        };
    }

    /// <summary>
    /// What to do, when there is something to do, and then what the answer cannot speak for. <b>The last sentence is
    /// said every time</b>: a clean answer read as a promise is the one way this could hurt somebody.
    /// </summary>
    internal static IReadOnlyList<string> Notes(MemoryIntegrityReport report)
    {
        var notes = new List<string>();

        if (report.Count(DriverFinding.WouldBeBlocked) + report.Count(DriverFinding.RecordedByWindows) > 0)
        {
            notes.Add(Texts.Of("gui.memoryIntegrity.advice"));
        }

        if (!report.Log.IsPresent)
        {
            notes.Add(Texts.Of("gui.memoryIntegrity.logUnread", report.Log.Reason ?? string.Empty, report.Log.ErrorCode));
        }
        else if (!report.Log.Value!.Enabled)
        {
            notes.Add(Texts.Of("gui.memoryIntegrity.logOff"));
        }

        if (!report.UnreadPackages.IsPresent)
        {
            notes.Add(Texts.Of("gui.memoryIntegrity.packagesUnread", report.UnreadPackages.Reason ?? string.Empty, report.UnreadPackages.ErrorCode));
        }
        else if (report.UnreadPackages.Value is > 0 and var unread)
        {
            notes.Add(unread == 1
                ? Texts.Of("gui.memoryIntegrity.somePackagesUnread.one", unread)
                : Texts.Of("gui.memoryIntegrity.somePackagesUnread.many", unread));
        }

        notes.Add(Texts.Of("gui.memoryIntegrity.limits"));

        return notes;
    }

    /// <summary>The result, as its column and the choice under "Show" say it.</summary>
    internal static string Of(DriverFinding finding) => finding switch
    {
        DriverFinding.WouldBeBlocked => Texts.Of("gui.memoryIntegrity.finding.blocked"),
        DriverFinding.RecordedByWindows => Texts.Of("gui.memoryIntegrity.finding.recorded"),
        DriverFinding.NotChecked => Texts.Of("gui.memoryIntegrity.finding.notChecked"),
        DriverFinding.NoFile => Texts.Of("gui.memoryIntegrity.finding.noFile"),
        DriverFinding.NoProblemFound => Texts.Of("gui.memoryIntegrity.finding.none"),
        _ => throw new ArgumentOutOfRangeException(nameof(finding), finding, "No words are written for this result.")
    };

    /// <summary>
    /// Why the result is what it is, every reason one after another - nothing for a file without a problem, where
    /// there is no why.
    /// </summary>
    internal static string Why(CheckedDriver driver)
    {
        var reasons = driver.Header.Faults.Select(Of).ToList();

        if (driver.Refusal is { } refusal)
        {
            reasons.Add(refusal.At is { } at
                ? Texts.Of("gui.memoryIntegrity.recordedAt", at.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
                : Texts.Of("gui.memoryIntegrity.recorded"));
        }

        if (driver.Finding == DriverFinding.NoFile)
        {
            reasons.Add(Texts.Of("gui.memoryIntegrity.why.noFile"));
        }

        if (driver.Finding == DriverFinding.NotChecked)
        {
            reasons.Add(Unchecked(driver.Header));
        }

        return string.Join(" ", reasons);
    }

    /// <summary>What a person calls it: the display name of what runs it, or the file's own name when nothing does.</summary>
    internal static string Name(CheckedDriver driver) =>
        driver.Entries.Count > 0
            ? string.Join(Separator, driver.Entries.Select(entry => ServiceDisplayName.Of(entry.DisplayName, entry.ServiceName)).Distinct(StringComparer.Ordinal))
            : Path.GetFileName(driver.File) ?? string.Empty;

    /// <summary>The entries that run it, or which driver package it waits in when none does.</summary>
    internal static string Entry(CheckedDriver driver) =>
        driver.Entries.Count > 0 ? string.Join(Separator, driver.Entries.Select(entry => entry.ServiceName))
        : driver.Package is { } package ? Texts.Of("gui.memoryIntegrity.entry.package", package)
        : Texts.Of("gui.memoryIntegrity.entry.none");

    private static string Separator => Texts.Of("gui.cell.list.separator");

    private static string Of(DriverFault fault) => fault switch
    {
        DriverFault.SectionsNotAligned => Texts.Of("gui.memoryIntegrity.fault.sectionsNotAligned"),
        DriverFault.WritableCode => Texts.Of("gui.memoryIntegrity.fault.writableCode"),
        DriverFault.ImportsInCode => Texts.Of("gui.memoryIntegrity.fault.importsInCode"),
        _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "No sentence is written for this fault.")
    };

    private static string Unchecked(DriverHeader header) => header.Unchecked switch
    {
        UncheckedReason.CouldNotRead => Texts.Of("gui.memoryIntegrity.why.couldNotRead", header.Refusal ?? string.Empty, header.ErrorCode),
        UncheckedReason.NotAProgram => Texts.Of("gui.memoryIntegrity.why.notAProgram"),
        UncheckedReason.OtherProcessor => Texts.Of("gui.memoryIntegrity.why.otherProcessor"),
        UncheckedReason.NotLookedAt => Texts.Of("gui.memoryIntegrity.why.notLookedAt"),
        UncheckedReason.NoFileNamed => Texts.Of("gui.memoryIntegrity.why.noFileNamed"),
        _ => throw new ArgumentOutOfRangeException(nameof(header), header.Unchecked, "No sentence is written for this reason.")
    };
}
