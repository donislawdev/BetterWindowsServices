using System.Globalization;
using Bws.Core;
using Bws.Core.Tools;

namespace Bws.Cli;

/// <summary>
/// The answer of <c>bws tool memory-integrity</c> for a person: whether it is on, the verdict, and then only the
/// files somebody has something to do about. <b>The good ones are a number</b> - five hundred lines of "no
/// problem" would bury the one that matters, and --json has them all.
/// </summary>
internal static class MemoryIntegrityText
{
    /// <summary>
    /// What the answer cannot speak for, on the error channel, where a pipe does not take it for data. <b>The
    /// first sentence is said every time</b>: a clean answer read as a promise is the one way this could hurt.
    /// </summary>
    internal static IReadOnlyList<string> Admissions(MemoryIntegrityReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var lines = new List<string> { Texts.Of("cli.memoryIntegrity.limits") };

        if (!report.Log.IsPresent)
        {
            lines.Add(Texts.Of("cli.memoryIntegrity.logUnread", report.Log.Reason ?? string.Empty, report.Log.ErrorCode));
        }
        else if (!report.Log.Value!.Enabled)
        {
            lines.Add(Texts.Of("cli.memoryIntegrity.logOff"));
        }

        if (!report.UnreadPackages.IsPresent)
        {
            lines.Add(Texts.Of(
                "cli.memoryIntegrity.packagesUnread", report.UnreadPackages.Reason ?? string.Empty, report.UnreadPackages.ErrorCode));
        }
        else if (report.UnreadPackages.Value > 0)
        {
            lines.Add(Counted("cli.memoryIntegrity.somePackagesUnread", report.UnreadPackages.Value));
        }

        return lines;
    }

    internal static string Render(MemoryIntegrityReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var lines = new List<string> { State(report.State), Verdict(report) };

        AddSection(lines, report, DriverFinding.WouldBeBlocked, "cli.memoryIntegrity.heading.blocked");
        AddSection(lines, report, DriverFinding.RecordedByWindows, "cli.memoryIntegrity.heading.recorded");

        if (report.Count(DriverFinding.WouldBeBlocked) + report.Count(DriverFinding.RecordedByWindows) > 0)
        {
            lines.AddRange([string.Empty, Texts.Of("cli.memoryIntegrity.advice")]);
        }

        AddSection(lines, report, DriverFinding.NotChecked, "cli.memoryIntegrity.heading.notChecked");
        AddSection(lines, report, DriverFinding.NoFile, "cli.memoryIntegrity.heading.noFile");

        return string.Join(Environment.NewLine, lines);
    }

    private static string State(Reading<MemoryIntegrityState> state) => state.Outcome != ReadOutcome.Present
        ? Texts.Of("cli.memoryIntegrity.state.unknown", state.Reason ?? string.Empty, state.ErrorCode)
        : state.Value switch
        {
            MemoryIntegrityState.On => Texts.Of("cli.memoryIntegrity.state.on"),
            MemoryIntegrityState.AuditOnly => Texts.Of("cli.memoryIntegrity.state.auditOnly"),
            _ => Texts.Of("cli.memoryIntegrity.state.off")
        };

    private static string Verdict(MemoryIntegrityReport report)
    {
        var (blocked, recorded) = (report.Count(DriverFinding.WouldBeBlocked), report.Count(DriverFinding.RecordedByWindows));

        return (report.Checked, blocked, recorded) switch
        {
            (0, _, _) => Texts.Of("cli.memoryIntegrity.verdict.nothing"),
            (_, 0, 0) => Texts.Of("cli.memoryIntegrity.verdict.none", report.Checked),
            (_, _, 0) => Texts.Of("cli.memoryIntegrity.verdict.blocked", report.Checked, blocked),
            (_, 0, _) => Texts.Of("cli.memoryIntegrity.verdict.recorded", report.Checked, recorded),
            _ => Texts.Of("cli.memoryIntegrity.verdict.both", report.Checked, blocked, recorded)
        };
    }

    private static void AddSection(List<string> lines, MemoryIntegrityReport report, DriverFinding finding, string heading)
    {
        var drivers = report.Drivers.Where(driver => driver.Finding == finding).ToList();

        if (drivers.Count == 0)
        {
            return;
        }

        lines.AddRange([string.Empty, Texts.Of(heading)]);

        foreach (var driver in drivers)
        {
            lines.Add("  " + NameOf(driver));
            lines.AddRange(Details(driver).Select(detail => "    " + detail));
        }
    }

    /// <summary>The entries that run it, or the package it stands in, or the file's own name.</summary>
    private static string NameOf(CheckedDriver driver) =>
        driver.Entries.Count > 0 ? string.Join(", ", driver.Entries.Select(Entry))
        : driver.Package is { } package
            ? Texts.Of("cli.memoryIntegrity.inPackage", Path.GetFileName(driver.File) ?? string.Empty, package)
        : Path.GetFileName(driver.File) ?? string.Empty;

    private static string Entry(ScmEntry entry)
    {
        var shown = ServiceDisplayName.Of(entry.DisplayName, entry.ServiceName);

        return string.Equals(entry.ServiceName, shown, StringComparison.OrdinalIgnoreCase)
            ? entry.ServiceName
            : Texts.Of("cli.memoryIntegrity.named", entry.ServiceName, shown);
    }

    private static IEnumerable<string> Details(CheckedDriver driver)
    {
        if (driver.File is { } file)
        {
            yield return file;
        }

        if (driver.Finding != DriverFinding.NoFile && driver.Inspection.Signature.IsPresent)
        {
            yield return driver.Inspection.Version.IsPresent
                ? Texts.Of("cli.memoryIntegrity.signedVersion", SignatureWords.Line(driver.Inspection.Signature.Value!), driver.Inspection.Version.Value!)
                : SignatureWords.Line(driver.Inspection.Signature.Value!);
        }

        foreach (var fault in driver.Header.Faults)
        {
            yield return Texts.Of(FaultKey(fault));
        }

        if (driver.Refusal is { } refusal)
        {
            yield return refusal.At is { } at
                ? Texts.Of("cli.memoryIntegrity.recordedAt", at.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
                : Texts.Of("cli.memoryIntegrity.recorded");
        }

        if (driver.Finding == DriverFinding.NotChecked)
        {
            yield return Why(driver.Header);
        }
    }

    /// <summary>The sentence for one fault, written out per member so a missing key fails loudly.</summary>
    private static string FaultKey(DriverFault fault) => fault switch
    {
        DriverFault.SectionsNotAligned => "cli.memoryIntegrity.fault.sectionsNotAligned",
        DriverFault.WritableCode => "cli.memoryIntegrity.fault.writableCode",
        DriverFault.ImportsInCode => "cli.memoryIntegrity.fault.importsInCode",
        _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "No sentence is written for this fault.")
    };

    private static string Why(DriverHeader header) => header.Unchecked switch
    {
        UncheckedReason.CouldNotRead => Texts.Of("cli.memoryIntegrity.why.couldNotRead", header.Refusal ?? string.Empty, header.ErrorCode),
        UncheckedReason.NotAProgram => Texts.Of("cli.memoryIntegrity.why.notAProgram"),
        UncheckedReason.OtherProcessor => Texts.Of("cli.memoryIntegrity.why.otherProcessor"),
        UncheckedReason.NotLookedAt => Texts.Of("cli.memoryIntegrity.why.notLookedAt"),
        UncheckedReason.NoFileNamed => Texts.Of("cli.memoryIntegrity.why.noFileNamed"),
        _ => throw new ArgumentOutOfRangeException(nameof(header), header.Unchecked, "No sentence is written for this reason.")
    };

    private static string Counted(string key, int count) => Texts.Of(key + (count == 1 ? ".one" : ".many"), count);
}
