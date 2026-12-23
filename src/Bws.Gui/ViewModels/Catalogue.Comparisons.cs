using Bws.Core;
using Bws.Core.History;
using Bws.Core.Snapshots;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The comparison view's cells for the component catalogue - GUI rule 4: every view in every state it
/// has, from the real engine rather than written by hand.
/// </summary>
public static partial class Catalogue
{
    /// <summary>
    /// Three comparisons of the catalogue's own specimens, made by <see cref="SnapshotDiff"/> exactly as
    /// the window makes one.
    ///
    /// <b>Data</b> is the ordinary case, a row of every kind - one entry gone, a startup type changed by
    /// somebody the log names, a program updated and one that is other contents under the same version, a
    /// state that moved.
    /// <b>Empty</b> is a snapshot against itself, which is a sentence rather than a table.
    /// <b>Extreme</b> is everything a comparison can admit at once: another machine, a side read
    /// without administrator rights, a field refused to both sides, the longest name and the longest
    /// description the catalogue holds - and since W2 it is TWO SNAPSHOTS, with the table narrowed
    /// by "Show", because two files are where another machine comes from and the narrowed state is
    /// the one whose line says how much is hidden.
    ///
    /// <b>Snapshots built from fixed metadata rather than read from the session</b>, because the
    /// catalogue reads nothing from the machine it runs on - the README says so of `--catalogue`.
    /// </summary>
    internal static (DiffSheet Data, DiffSheet Empty, DiffSheet Extreme) Comparisons()
    {
        var specimens = Specimens();
        var earlier = Taken([.. specimens.Select(entry => WithFile(entry, "10.0.26200.6899 (WinBuild.160101.0800)", 'a'))], "CATALOGUE", elevated: true);
        var moved = specimens.Where(entry => entry.ServiceName != "Ghost").Select(Later).ToList();

        var refused = specimens
            .Select(entry => entry with
            {
                Description = entry.ServiceName == LongestSpecimen().ServiceName
                    ? Reading<string>.Present(LongDescription + " - and a sentence added since.")
                    : Reading<string>.Denied(15100, "The resource loader failed to find MUI file.")
            })
            .ToList();

        return (
            Sheet(earlier, Taken(moved, "CATALOGUE", elevated: true)),
            Sheet(earlier, earlier),
            Narrowed(Files(Taken(refused, "ANOTHER-MACHINE", elevated: false), Taken(refused.Select(Changed).ToList(), "CATALOGUE", elevated: true))));
    }

    /// <summary>What a week and a Windows update did to one specimen.</summary>
    private static ScmEntry Later(ScmEntry entry)
    {
        var unchanged = WithFile(entry, "10.0.26200.6899 (WinBuild.160101.0800)", 'a');

        return entry.ServiceName switch
        {
            "Spooler" => unchanged with { StartType = Reading<StartType>.Present(StartType.Manual), Status = EntryStatus.Stopped },
            "disk" => WithFile(entry, "10.0.26200.7171 (WinBuild.160101.0800)", 'b'),
            "NTFS" => WithFile(entry, "10.0.26200.6899 (WinBuild.160101.0800)", 'c') with
            {
                Signature = Reading<BinarySignature>.Present(new BinarySignature(SignatureStatus.Tampered, 0, "Microsoft Windows"))
            },
            _ => unchanged
        };
    }

    /// <summary>The specimen with its program file read, which the list's own specimens leave to a second pass.</summary>
    private static ScmEntry WithFile(ScmEntry entry, string version, char hash) => entry with
    {
        FileVersion = Reading<string>.Present(version),
        BinaryHash = Reading<string>.Present(new string(hash, 64)),
        Signature = Reading<BinarySignature>.Present(new BinarySignature(SignatureStatus.Trusted, 0, "Microsoft Windows"))
    };

    /// <summary>
    /// The form before a snapshot (W2-d) in the states it has: a note typed, none, the machine being
    /// read for it with the save button off, and a window without administrator rights holding the
    /// longest text the catalogue has.
    /// </summary>
    private static Built[] SnapshotFormViews() =>
    [
        View(() => new SnapshotFormView(),
            data: Typed(elevated: true, "Before the October patch"),
            empty: Typed(elevated: true, string.Empty),
            loading: WhileRead(Typed(elevated: true, "Before the October patch")),
            extreme: Typed(elevated: false, LongDescription))
    ];

    private static SnapshotForm Typed(bool elevated, string note) => new(elevated) { Note = note };

    private static SnapshotForm WhileRead(SnapshotForm form)
    {
        form.Reading(busy: true);

        return form;
    }

    /// <summary>The first narrower choice under "Show", so the cell shows a table narrowed and the line saying by how much.</summary>
    private static DiffSheet Narrowed(DiffSheet sheet)
    {
        sheet.Filter.Choices[1].IsChosen = true;

        return sheet;
    }

    /// <summary>
    /// Everything "Audit..." opens - the comparison, the form before a snapshot, the change history and the
    /// check - as one group of cells, and the driver check of the Tools page after them. One subject, an answer in
    /// place of a page, and since 2026-10-20 one call in the list of everything, which stood at the share of its
    /// ceiling the shape guard counts as near.
    /// </summary>
    private static Built[] AuditViews((DiffSheet Data, DiffSheet Empty, DiffSheet Extreme) compared) =>
        [.. DiffViews(compared), .. SnapshotFormViews(), .. HistoryViews(), .. CheckViews(), .. DriverCheckViews()];

    /// <summary>
    /// The comparison view and the table inside it, each over the three comparisons above.
    ///
    /// <b>Over a comparison rather than over a model</b> - a comparison is worked out once and never
    /// read again, so neither has a loading or a wrong state: a file that is not a snapshot never
    /// becomes one, it is a sentence at the foot of the window. Out of <see cref="Views"/> for the
    /// reason <see cref="PlanViews"/> is: that method stands near the share of its ceiling the shape
    /// guard counts.
    /// </summary>
    private static Built[] DiffViews((DiffSheet Data, DiffSheet Empty, DiffSheet Extreme) compared) =>
    [
        View(() => new DiffView(), data: compared.Data, empty: compared.Empty, extreme: compared.Extreme),

        // The empty cell is a search that finds nothing (AS-a, 2026-10-20) - over a filter of its own, so
        // the data cell keeps every row. When nothing differs there is no table to narrow and the row is
        // not there at all, which a cell could not show. Bound to the filter rather than the sheet, the
        // way DiffView hands it over - ShowRow knows choices, not comparisons.
        View(() => new ShowRow { Named = "diff" }, data: compared.Data.Filter, empty: Unmatched(compared.Data), extreme: compared.Extreme.Filter),
        View(() => new DiffTable(), data: compared.Data, empty: compared.Empty, extreme: compared.Extreme)
    ];

    /// <summary>The rows of a comparison under a search that finds none of them.</summary>
    private static DiffFilter Unmatched(DiffSheet compared) => new(compared.Lines) { SearchText = "nothing like this" };

    /// <summary>
    /// The longest specimen with its description moved, so the extreme cell has a long value in a cell - and
    /// one that stopped, so there is something for the narrowed table to hide.
    /// </summary>
    private static ScmEntry Changed(ScmEntry entry) => entry.ServiceName switch
    {
        "Spooler" => entry with { Status = EntryStatus.Stopped },
        _ when entry.ServiceName == LongestSpecimen().ServiceName => entry with { Description = Reading<string>.Present(LongDescription) },
        _ => entry
    };

    private static Snapshot Taken(IReadOnlyList<ScmEntry> entries, string machine, bool elevated) =>
        new(
            new SnapshotMetadata
            {
                SchemaVersion = Snapshot.CurrentSchemaVersion,
                Machine = machine,
                OperatingSystem = "Microsoft Windows NT 10.0.26200.0",

                // Both, as every snapshot this build writes carries them - without them the data cell
                // would show a caveat about an older file that no comparison in the window meets.
                OperatingSystemVersion = "10.0.26200.6899",
                NamesLanguage = "en-US",
                TakenAt = new DateTimeOffset(2026, 10, 14, 9, 30, 0, TimeSpan.Zero),
                TakenBy = machine + "\\administrator",
                Elevated = elevated,
                Note = elevated ? null : "Before the October patch, taken by somebody else.",
                Tool = "catalogue"
            },
            [.. entries.Select(EntryDocument.From)]);

    /// <summary>The later one read a week after the earlier, with the catalogue's own log asked who - the week the log's changes are in.</summary>
    private static DiffSheet Sheet(Snapshot earlier, Snapshot later) =>
        SnapshotDiff.TryBetween(earlier, later, out var diff, out var failure)
            ? DiffSheet.Of(earlier.Metadata, diff, ChangeTrail.Read(diff, earlier, AWeekOn(later), new Recorded(Recorded.Ordinary())))
            : throw new InvalidOperationException("The catalogue's own snapshots would not compare: " + failure);

    private static Snapshot AWeekOn(Snapshot snapshot) =>
        snapshot with { Metadata = snapshot.Metadata with { TakenAt = snapshot.Metadata.TakenAt.AddDays(7) } };

    /// <summary>Two of the catalogue's snapshots as two files, the second name long enough to wrap.</summary>
    private static DiffSheet Files(Snapshot earlier, Snapshot later) =>
        SnapshotDiff.TryBetween(earlier, later, out var diff, out var failure)
            ? DiffSheet.Of(
                new DiffSheet.Opened("another-machine.json", earlier.Metadata),
                new DiffSheet.Opened("catalogue, kept beside the audit of the October patch for as long as the audit is kept.json", later.Metadata),
                diff)
            : throw new InvalidOperationException("The catalogue's own snapshots would not compare: " + failure);
}
