using System.Text.Json;
using Bws.Core;
using Bws.Core.Snapshots;
using Bws.Core.Tools;

namespace Bws.Cli;

/// <summary>
/// The machine readable answer of <c>bws tool memory-integrity</c> - a public contract, with the names of
/// docs/03 part 4. Every file, the good ones too, because a script holding many machines wants to know what was
/// looked at and not only what was wrong.
///
/// <b>What qualifies the answer comes first</b>, as in <see cref="HistoryJson"/>: whether everything could be
/// asked, then the counts, then the files. Every field is written, null included.
/// </summary>
internal static class MemoryIntegrityJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,

        // The escaping AsciiJson argues for, so a publisher in any alphabet survives the console.
        Encoder = AsciiJson.Encoder
    };

    internal static string Render(MemoryIntegrityReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        // Spelled as the enumerations spell them, rule 5 of docs/03 - MachineDocumentValueGuards holds every
        // member of the four to that.
        var document = new ReportDocument(
            report.State.IsPresent ? report.State.Value.ToString() : null,
            Refusal(report.State),
            report.AllClear,
            report.Checked,
            report.Count(DriverFinding.WouldBeBlocked),
            report.Count(DriverFinding.RecordedByWindows),
            report.Count(DriverFinding.NotChecked),
            report.Count(DriverFinding.NoFile),
            Log(report.Log),
            new PackagesDocument(report.UnreadPackages.IsPresent ? report.UnreadPackages.Value : null, Refusal(report.UnreadPackages)),
            [.. report.Drivers.Select(Driver)]);

        return AsciiJson.Serialize(document, Options);
    }

    private static LogDocument Log(Reading<CodeIntegrityLog> log) => new(
        log.Value?.Enabled, log.Value?.ReachesBack, Refusal(log));

    private static DriverDocument Driver(CheckedDriver driver) => new(
        driver.File,
        [.. driver.Entries.Select(entry => entry.ServiceName)],
        driver.Package,
        driver.Finding.ToString(),
        [.. driver.Header.Faults.Select(fault => fault.ToString())],
        driver.Refusal is { } refusal ? new RecordedDocument(refusal.At, refusal.File) : null,
        driver.Header.Unchecked?.ToString(),
        driver.Header.Unchecked == UncheckedReason.CouldNotRead
            ? new RefusalDocument(driver.Header.ErrorCode, driver.Header.Refusal ?? string.Empty)
            : null,
        driver.Inspection.Signature.Value is { } signature
            ? new SignatureDocument(signature.Status.ToString(), signature.ResultCode, signature.Publisher)
            : null,
        Refusal(driver.Inspection.Signature),
        driver.Inspection.Version.ValueOr(null),
        Refusal(driver.Inspection.Version));

    private static RefusalDocument? Refusal<T>(Reading<T> reading) =>
        reading.Outcome == ReadOutcome.Denied ? new RefusalDocument(reading.ErrorCode, reading.Reason ?? string.Empty) : null;

    // The order of the members below IS the order of the keys in the document.
    private sealed record ReportDocument(
        string? MemoryIntegrity,
        RefusalDocument? MemoryIntegrityError,
        bool AllClear,
        int Checked,
        int WouldBeBlocked,
        int RecordedByWindows,
        int NotChecked,
        int NoFile,
        LogDocument Log,
        PackagesDocument Packages,
        IReadOnlyList<DriverDocument> Drivers);

    /// <summary>The Code Integrity log: whether Windows writes to it, and how far back it goes.</summary>
    private sealed record LogDocument(bool? Enabled, DateTimeOffset? ReachesBack, RefusalDocument? Error);

    /// <summary>The driver packages of other makers: how many could not be looked into.</summary>
    private sealed record PackagesDocument(int? Unread, RefusalDocument? Error);

    /// <param name="Signature">In the shape bws list --json writes one in.</param>
    /// <param name="FileVersion">Null for a file that names none, and for one that would not say - then the error says why.</param>
    private sealed record DriverDocument(
        string? File,
        IReadOnlyList<string> ServiceNames,
        string? Package,
        string Finding,
        IReadOnlyList<string> Faults,
        RecordedDocument? Recorded,
        string? NotCheckedReason,
        RefusalDocument? Error,
        SignatureDocument? Signature,
        RefusalDocument? SignatureError,
        string? FileVersion,
        RefusalDocument? FileVersionError);

    /// <summary>What Windows wrote down, with the path in its own spelling.</summary>
    private sealed record RecordedDocument(DateTimeOffset? At, string File);

    private sealed record RefusalDocument(int ErrorCode, string Message);
}
