namespace Bws.Core.Tools;

/// <summary>
/// Which drivers Memory integrity would block - I1 of the ideas report, the first tool that only reads
/// (docs/PROJEKT-INTEGRALNOSC-PAMIECI-20261223.md).
///
/// <b>It checks what a file can show and says so, and the last word is Windows'.</b> What a driver does while
/// it runs is not in its file, so "no problem found" is the most this ever claims.
///
/// <b>THREE SOURCES OF FILES, BECAUSE THE LIST OF ENTRIES IS NOT ALL OF THEM</b> (owner's decision of
/// 2026-12-23): the entries' own files, the driver packages Windows keeps - Microsoft's scanner reads those
/// too, so Windows names a driver of a device that was unplugged years ago - and the files Windows itself
/// wrote about. 47 of the 503 files on the owner's machine were in packages no entry names.
/// </summary>
public static class MemoryIntegrityCheck
{
    /// <param name="entries">Every entry of the machine. The ones that are not drivers are left out here.</param>
    /// <param name="facts">What to ask Windows.</param>
    /// <param name="inspector">Who signed a file, and its version.</param>
    public static MemoryIntegrityReport Run(
        IReadOnlyList<ScmEntry> entries, IMemoryIntegrityFacts facts, IBinaryInspector inspector)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(inspector);

        var state = facts.State();
        var log = facts.Log();
        var packages = facts.Packages();

        var drivers = entries.Where(entry => entry.IsDriver).ToList();
        var files = new Files();

        foreach (var entry in drivers.Where(entry => entry.BinaryFile.IsPresent))
        {
            files.At(entry.BinaryFile.Value!).Entries.Add(entry);
        }

        foreach (var packaged in packages.ValueOr(null)?.Drivers ?? [])
        {
            files.At(packaged.File).Package = packaged.Package;
        }

        foreach (var refusal in log.ValueOr(null)?.Refusals ?? [])
        {
            // The newest one stays - two spellings of one path can lead to one file.
            files.At(facts.OnThisDisk(refusal.File) ?? refusal.File).Refusal ??= refusal;
        }

        var answers = Look(files.All, facts, inspector.ForOnePass());

        return new MemoryIntegrityReport(
            state,
            log,
            Unread(packages),
            [.. answers.Concat(drivers.Where(entry => !entry.BinaryFile.IsPresent).Select(Fileless))
                .OrderBy(driver => driver.Finding)
                .ThenBy(NameOf, StringComparer.OrdinalIgnoreCase)
                .ThenBy(driver => driver.File, StringComparer.OrdinalIgnoreCase)]);
    }

    /// <summary>
    /// Each file once: its header first, and then who signed the ones that are there.
    ///
    /// <b>The headers one after another and the signatures several at a time</b>, because a header is a few reads
    /// and a signature is the whole file. Measured on 2026-12-23 over 503 files on sixteen processors: 170-375 ms
    /// for the headers out of 1.9-2.6 s for the whole check.
    /// </summary>
    private static List<CheckedDriver> Look(
        IReadOnlyList<Subject> subjects, IMemoryIntegrityFacts facts, IBinaryInspector inspector)
    {
        var looked = subjects
            .Select(subject => (Subject: subject, Header: facts.Header(subject.File)))
            .Where(one => !IsACopy(one.Subject, one.Header))
            .ToList();
        var there = looked.Where(one => !one.Header.Missing).Select(one => one.Subject.File).ToList();
        var inspected = SecondPass.Ask(there, inspector, SecondPass.DefaultDegreeOfParallelism);

        return [.. looked.Select(one => Row(one.Subject, one.Header, inspected.GetValueOrDefault(one.Subject.File, FileInspection.NotRead)))];
    }

    /// <summary>
    /// Whether a file is not this machine's business: <b>a package carries copies of its driver for several
    /// processors</b>, and the 32-bit copy of a good driver is not a driver that would be blocked. The same
    /// file named by an entry stays, because then somebody expects it to run.
    /// </summary>
    private static bool IsACopy(Subject subject, DriverHeader header) =>
        header.Unchecked == UncheckedReason.OtherProcessor && subject is { Entries.Count: 0, Refusal: null };

    private static CheckedDriver Row(Subject subject, DriverHeader header, FileInspection inspection)
    {
        // KNOWN ONLY FROM THE LOG AND NOT ON THIS DISK IS NOT "THE FILE IS GONE": the log writes a volume by
        // its number, so the file may be standing on another one. The row keeps what Windows wrote, spelled
        // the way Windows spelled it.
        var elsewhere = header.Missing && subject is { Entries.Count: 0, Package: null };

        return new CheckedDriver
        {
            File = elsewhere ? subject.Refusal!.File : subject.File,
            Entries = subject.Entries,
            Package = subject.Package,
            Header = elsewhere ? DriverHeader.NotChecked(UncheckedReason.NotLookedAt) : header,
            Inspection = inspection,
            Refusal = subject.Refusal
        };
    }

    /// <summary>
    /// An entry whose file nobody could name: its configuration was refused, or it says nothing. The refusal
    /// travels with it, number and sentence.
    /// </summary>
    private static CheckedDriver Fileless(ScmEntry entry) => new()
    {
        File = null,
        Entries = [entry],
        Package = null,
        Header = entry.BinaryFile.Outcome == ReadOutcome.Denied
            ? DriverHeader.NotChecked(UncheckedReason.CouldNotRead, entry.BinaryFile.ErrorCode, entry.BinaryFile.Reason)
            : DriverHeader.NotChecked(UncheckedReason.NoFileNamed),
        Inspection = FileInspection.NotRead
    };

    private static Reading<int> Unread(Reading<DriverPackages> packages) =>
        packages.IsPresent
            ? Reading<int>.Present(packages.Value!.Unread)
            : Reading<int>.Denied(packages.ErrorCode, packages.Reason ?? string.Empty);

    /// <summary>What a row is found by: the entry's own name, and the file's where no entry has it.</summary>
    private static string NameOf(CheckedDriver driver) =>
        driver.Entries.Count > 0 ? driver.Entries[0].ServiceName : Path.GetFileName(driver.File) ?? string.Empty;

    /// <summary>One file while its sources are being gathered.</summary>
    private sealed class Subject(string file)
    {
        internal string File { get; } = file;

        internal List<ScmEntry> Entries { get; } = [];

        internal string? Package { get; set; }

        internal RecordedRefusal? Refusal { get; set; }
    }

    /// <summary>Every file once, whichever source named it first - Windows compares paths without case.</summary>
    private sealed class Files
    {
        private readonly Dictionary<string, Subject> _byPath = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<Subject> _all = [];

        internal IReadOnlyList<Subject> All => _all;

        internal Subject At(string file)
        {
            if (!_byPath.TryGetValue(file, out var subject))
            {
                subject = new Subject(file);
                _byPath.Add(file, subject);
                _all.Add(subject);
            }

            return subject;
        }
    }
}
