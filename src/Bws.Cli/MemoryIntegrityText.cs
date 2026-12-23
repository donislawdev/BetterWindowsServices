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

        var lines = new List<string>
        {
            Said(MemoryIntegritySentences.State(report.State)),
            Said(MemoryIntegritySentences.Verdict(report))
        };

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
        : Printable.Of(Path.GetFileName(driver.File) ?? string.Empty);

    private static string Entry(ScmEntry entry)
    {
        var shown = ServiceDisplayName.Of(entry.DisplayName, entry.ServiceName);

        return string.Equals(entry.ServiceName, shown, StringComparison.OrdinalIgnoreCase)
            ? Printable.Of(entry.ServiceName)
            : Texts.Of("cli.memoryIntegrity.named", entry.ServiceName, shown);
    }

    private static IEnumerable<string> Details(CheckedDriver driver)
    {
        if (driver.File is { } file)
        {
            yield return Printable.Of(file);
        }

        foreach (var line in Signed(driver))
        {
            yield return line;
        }

        foreach (var fault in driver.Header.Faults)
        {
            yield return Said(MemoryIntegritySentences.Of(fault));
        }

        if (driver.Refusal is { } refusal)
        {
            yield return refusal.At is { } at
                ? Texts.Of("cli.memoryIntegrity.recordedAt", at.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
                : Texts.Of("cli.memoryIntegrity.recorded");
        }

        // Asked of the header and not of the finding: a file Windows recorded can be one nobody could open now.
        if (driver.Header.Unchecked is not null)
        {
            yield return Said(MemoryIntegritySentences.Unchecked(driver.Header));
        }
    }

    /// <summary>
    /// Who signed the file and which version it is, on one line when both are known. What could not be read is said
    /// - unless the whole file could not be, which has a sentence of its own.
    /// </summary>
    private static IEnumerable<string> Signed(CheckedDriver driver)
    {
        var (signature, version) = (driver.Inspection.Signature, driver.Inspection.Version);

        if (signature.IsPresent)
        {
            var line = SignatureWords.Line(signature.Value!);

            yield return version.IsPresent ? Texts.Of("cli.memoryIntegrity.signedVersion", line, version.Value!) : line;
        }
        else if (version.IsPresent)
        {
            yield return Texts.Of("cli.memoryIntegrity.version", version.Value!);
        }

        if (driver.Header.Unchecked == UncheckedReason.CouldNotRead)
        {
            yield break;
        }

        if (signature.Outcome == ReadOutcome.Denied)
        {
            yield return Texts.Of("cli.memoryIntegrity.signatureUnread", signature.Reason ?? string.Empty, signature.ErrorCode);
        }

        if (version.Outcome == ReadOutcome.Denied)
        {
            yield return Texts.Of("cli.memoryIntegrity.versionUnread", version.Reason ?? string.Empty, version.ErrorCode);
        }
    }

    /// <summary>A sentence the core chose, in this program's own words.</summary>
    private static string Said(Sentence sentence) => Texts.Of("cli.memoryIntegrity." + sentence.Name, sentence.Facts);

    private static string Counted(string key, int count) => Texts.Of(key + (count == 1 ? ".one" : ".many"), count);
}
