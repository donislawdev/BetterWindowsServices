using Bws.Core;
using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The driver check in the states the component catalogue shows it in (GUI rule 4), 2026-12-23. Every sentence is what
/// the window says about a report, and the reports are made up: the catalogue reads nothing from the machine it runs on.
/// </summary>
internal static class DriverCheckSpecimens
{
    private const string Folder = @"C:\Windows\System32\drivers\";
    private const string Store = @"C:\Windows\System32\DriverStore\FileRepository\oldcard.inf_amd64\";

    private static readonly DateTimeOffset At = new(2026, 12, 23, 13, 45, 10, TimeSpan.Zero);

    /// <summary>One line of every result, with Memory integrity off and something to do about it.</summary>
    internal static MemoryIntegritySheet Found(IReadOnlyList<ScmEntry> entries) => Answered(new MemoryIntegrityReport(
        Reading<MemoryIntegrityState>.Present(MemoryIntegrityState.Off),
        Log(),
        Reading<int>.Present(1),
        [
            Driver(Folder + "npf.sys", Named(entries, "npf"),
                DriverHeader.Judged([DriverFault.SectionsNotAligned, DriverFault.WritableCode]), "4.1.0.2980"),
            Driver(Store + "oldcard.sys", [],
                DriverHeader.Judged([DriverFault.ImportsInCode]), "2.4.0.1021") with { Package = "oem12.inf" },
            Driver(Folder + "disk.sys", Named(entries, "disk"), DriverHeader.Judged([]), "10.0.26200.7171") with
            {
                Refusal = new RecordedRefusal(At.AddDays(-3), @"\Device\HarddiskVolume3\Windows\System32\drivers\disk.sys")
            },
            Driver(null, Named(entries, "Ghost"), DriverHeader.NotChecked(UncheckedReason.NoFileNamed), version: null),
            Driver(Folder + "gone.sys", Named(entries, "Fax"), DriverHeader.Gone, version: null),
            Good(entries)
        ]));

    /// <summary>A healthy machine: nothing found and nothing left out, so the answer is the green one.</summary>
    internal static MemoryIntegritySheet Clean(IReadOnlyList<ScmEntry> entries) => Answered(new MemoryIntegrityReport(
        Reading<MemoryIntegrityState>.Present(MemoryIntegrityState.On), Log(), Reading<int>.Present(0), [Good(entries)]));

    /// <summary>The same machine being checked once more, with the answer still up.</summary>
    internal static MemoryIntegritySheet Again(IReadOnlyList<ScmEntry> entries)
    {
        var sheet = Clean(entries);

        sheet.Checking();

        return sheet;
    }

    /// <summary>A machine with no driver to look at.</summary>
    internal static MemoryIntegritySheet Nothing() => Answered(new MemoryIntegrityReport(
        Reading<MemoryIntegrityState>.Present(MemoryIntegrityState.Off), Log(), Reading<int>.Present(0), []));

    /// <summary>The manager did not answer.</summary>
    internal static MemoryIntegritySheet Failed()
    {
        var sheet = new MemoryIntegritySheet();

        sheet.Failed("Access is denied.");

        return sheet;
    }

    /// <summary>
    /// Everything the answer can admit at once, being checked again, under the longest names there are - and narrowed to
    /// what would be blocked, so the line over the table says how much is hidden.
    /// </summary>
    internal static MemoryIntegritySheet Longest(IReadOnlyList<ScmEntry> entries)
    {
        var longest = entries.MaxBy(entry => entry.ServiceName.Length)!;

        var sheet = Answered(new MemoryIntegrityReport(
            Reading<MemoryIntegrityState>.Denied(5, "Access is denied."),
            Reading<CodeIntegrityLog>.Denied(15001, "The specified query is invalid."),
            Reading<int>.Denied(5, "Access is denied."),
            [
                Driver(Folder + longest.ServiceName + ".sys", [longest],
                    DriverHeader.Judged([DriverFault.SectionsNotAligned, DriverFault.WritableCode, DriverFault.ImportsInCode]), "10.0.26200.7171"),
                Good(entries)
            ]));

        sheet.Filter.Groups[0][1].IsChosen = true;
        sheet.Checking();

        return sheet;
    }

    /// <summary>The same drivers under a search that finds none of them.</summary>
    internal static MemoryIntegrityFilter Unmatched(IReadOnlyList<ScmEntry> entries)
    {
        var filter = Found(entries).Filter;

        filter.SearchText = "nothing like this";

        return filter;
    }

    private static MemoryIntegritySheet Answered(MemoryIntegrityReport report)
    {
        var sheet = new MemoryIntegritySheet();

        sheet.Take(report, At);

        return sheet;
    }

    private static Reading<CodeIntegrityLog> Log() =>
        Reading<CodeIntegrityLog>.Present(new CodeIntegrityLog(Enabled: true, ReachesBack: At.AddDays(-90), []));

    private static ScmEntry[] Named(IReadOnlyList<ScmEntry> entries, string name) => [.. entries.Where(entry => entry.ServiceName == name)];

    private static CheckedDriver Good(IReadOnlyList<ScmEntry> entries) => Driver(
        Folder + "ntfs.sys", Named(entries, "NTFS"), DriverHeader.Judged([]), "10.0.26200.7171");

    private static CheckedDriver Driver(string? file, IReadOnlyList<ScmEntry> entries, DriverHeader header, string? version) => new()
    {
        File = file,
        Entries = entries,
        Package = null,
        Header = header,
        Inspection = version is null
            ? FileInspection.NotRead
            : new FileInspection(
                Reading<BinarySignature>.Present(new BinarySignature(SignatureStatus.Trusted, 0, "Example Hardware Ltd")),
                Reading<string>.Present(version),
                Reading<string>.NotRead())
    };
}
