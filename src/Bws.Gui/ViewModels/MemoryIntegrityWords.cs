using System.Globalization;
using System.IO;
using Bws.Core;
using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// What the driver check says in the window - the sentences over the table and the cells in it. Which sentence an
/// answer calls for is the core's (<see cref="MemoryIntegritySentences"/>), the words are the window's own.
/// </summary>
internal static class MemoryIntegrityWords
{
    /// <summary>Whether Memory integrity is on now, or that Windows did not say.</summary>
    internal static string State(Reading<MemoryIntegrityState> state) => Said(MemoryIntegritySentences.State(state));

    /// <summary>The answer in one sentence, with how many files it is about.</summary>
    internal static string Verdict(MemoryIntegrityReport report) => Said(MemoryIntegritySentences.Verdict(report));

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
        var reasons = driver.Header.Faults.Select(fault => Said(MemoryIntegritySentences.Of(fault))).ToList();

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

        // Asked of the header and not of the finding: a file Windows recorded can be one nobody could open now.
        if (driver.Header.Unchecked is not null)
        {
            reasons.Add(Said(MemoryIntegritySentences.Unchecked(driver.Header)));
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

    /// <summary>A sentence the core chose, in the window's own words.</summary>
    private static string Said(Sentence sentence) => Texts.Of("gui.memoryIntegrity." + sentence.Name, sentence.Facts);
}
