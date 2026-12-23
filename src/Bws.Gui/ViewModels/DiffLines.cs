using Bws.Core;
using Bws.Core.History;
using Bws.Core.Snapshots;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The table under a comparison: one row per field that differs, one per entry that came, went or
/// one side could not see, and one per field that could not be compared on an entry.
///
/// <b>A row per FIELD rather than per entry, owner's decision of 2026-10-14 (W-b).</b> An entry with
/// three changed fields is three rows, each sortable and readable on its own - the shape a table
/// is good at - rather than one row holding a paragraph. The command line's report groups the same
/// facts under the entry, and both come from the same <see cref="SnapshotDiff"/> in the same order.
///
/// <b>The field is named by the list's own heading where the list has a column for it.</b> The
/// window's column ids ARE the snapshot's field names - <c>startType</c> is both - so "Startup type"
/// here is the word somebody reads above the list. A field with no column (a privilege list, the
/// security descriptor) keeps the name the file gives it.
/// </summary>
internal static class DiffLines
{
    /// <param name="detail">Whether a row another one already says is left out - <see cref="DiffDetail"/>.</param>
    internal static IReadOnlyList<DiffLine> Of(SnapshotDiff diff, DiffSides sides, ChangeTrail? trail = null, DiffDetail detail = DiffDetail.Brief)
    {
        var made = new Making(trail ?? ChangeTrail.None, detail);

        return
        [
            .. diff.Added.Select(entry => Presence(
                entry, DiffLineKind.Added, Added(sides), Texts.Of("gui.diff.row.notThere"), Texts.Of("gui.diff.row.there"))
                with { By = By(made.Trail.InstallationOf(entry.ServiceName)) }),
            .. diff.Removed.Select(entry => Presence(
                entry, DiffLineKind.Removed, Removed(sides), Texts.Of("gui.diff.row.there"), Texts.Of("gui.diff.row.notThere"))),
            .. diff.Changed.Concat(diff.NotFullyCompared).SelectMany(entry => Fields(entry, made)),

            // Its own rows rather than among the removals or the additions, for the reason the command
            // line gives its own heading: "these are gone" and "one side could not see them" are
            // different sentences, and only one of them is a fact.
            .. diff.Uncertain.Select(entry => Presence(
                entry, DiffLineKind.Uncertain, Texts.Of("gui.diff.row.uncertain"), Texts.Of("gui.diff.row.cannotTell"), Texts.Of("gui.diff.row.cannotTell"))),

            // Seen on one side only too, and filtered with those - but the manager says it still holds these,
            // so the row says so rather than "cannot tell" (logic report S03, 2026-10-27).
            .. diff.Unlisted.Select(entry => Presence(
                entry, DiffLineKind.Uncertain, Texts.Of("gui.diff.row.unlisted"), Texts.Of("gui.diff.row.there"), Texts.Of("gui.diff.row.notListed")))
        ];
    }

    /// <summary>
    /// The heading the list puts over this field, or the field's own name when the list has no column
    /// for it.
    ///
    /// <b>The own name escaped like any value from a file.</b> Most names here are this build's own -
    /// the comparison walks its own fields - but a field NEITHER side read is a name both files wrote,
    /// and once both sides are files (the command line's two-file comparison, and the window's since
    /// W2) a pair of files decides it. The command line escapes every value it formats, and the
    /// window's texts do not, so the window escapes it here.
    /// </summary>
    internal static string Label(string field) =>
        Columns.Of(field) is { } column ? Texts.Of(column.LabelKey) : Printable.Of(field);

    /// <summary>
    /// What an entry that came is called, by what it came against - "since the snapshot" is true of a
    /// machine read now and false of a second file, which may be another machine altogether.
    /// </summary>
    private static string Added(DiffSides sides) =>
        sides == DiffSides.TwoSnapshots ? Texts.Of("gui.diff.files.row.added") : Texts.Of("gui.diff.row.added");

    /// <summary>The same for an entry that went.</summary>
    private static string Removed(DiffSides sides) =>
        sides == DiffSides.TwoSnapshots ? Texts.Of("gui.diff.files.row.removed") : Texts.Of("gui.diff.row.removed");

    private static DiffLine Presence(EntryPresence entry, DiffLineKind kind, string what, string before, string after) =>
        new(Printable.Of(entry.ServiceName), Printable.Of(entry.DisplayName), what, before, after) { Kind = kind };

    private static IEnumerable<DiffLine> Fields(ChangedEntry entry, Making made)
    {
        var name = Printable.Of(entry.ServiceName);
        var shown = Printable.Of(entry.DisplayName);
        var brief = entry.InBrief;

        foreach (var difference in made.Detail == DiffDetail.EveryField ? entry.Differences : brief)
        {
            foreach (var row in made.Detail == DiffDetail.Brief && InShort(entry, difference) is { } one ? [one] : Rows(difference))
            {
                yield return new DiffLine(name, shown, row.What, row.Before, row.After)
                {
                    Kind = KindOf(difference),
                    Field = difference.Field,
                    Unexplained = difference.Kind == DifferenceKind.ProgramFile && difference.Field != Version && brief.Contains(difference),
                    By = By(made.Trail.Of(entry.ServiceName, difference.Field))
                };
            }
        }

        // Named, never counted as a change - the rule 8 argument the command line makes at the same
        // place. A field one side holds no value for says nothing about whether it moved.
        foreach (var field in entry.Incomparable)
        {
            yield return new DiffLine(
                name, shown, Label(field), Texts.Of("gui.diff.row.notCompared"), Texts.Of("gui.diff.row.notCompared"))
            {
                Kind = DiffLineKind.NotCompared,
                Field = field
            };
        }
    }

    /// <summary>What every row of one table is made with: who changed what, and how much of an entry to show.</summary>
    private readonly record struct Making(ChangeTrail Trail, DiffDetail Detail);

    private const string Version = "fileVersion";

    private static DiffLineKind KindOf(FieldDifference difference) => difference.Kind switch
    {
        DifferenceKind.Setting => DiffLineKind.Setting,
        DifferenceKind.ProgramFile => DiffLineKind.ProgramFile,
        _ => DiffLineKind.RunningState
    };

    /// <summary>
    /// The row a program file gets while every field is not asked for, or null for a difference that reads
    /// the same either way.
    ///
    /// <b>A version is its number</b>, without the name of the Windows build some makers write after it. <b>A hash
    /// nothing else explains is a sentence</b>, because two times sixty four characters say only that they
    /// differ - and whether the two files call themselves the same version is the thing to know about them.
    /// The hashes themselves are one tick away, under "Show".
    /// </summary>
    private static ChangedRow? InShort(ChangedEntry entry, FieldDifference difference) => difference.Field switch
    {
        Version when entry.OnlyVersion is { } step => new ChangedRow(Label(Version), Value(step.Before), Value(step.After)),
        "binaryHash" when entry.VersionOnBothSides is { } version => new ChangedRow(
            Texts.Of("gui.diff.row.contents"), Printable.Of(version), Texts.Of("gui.diff.row.sameVersion")),
        "binaryHash" => new ChangedRow(
            Texts.Of("gui.diff.row.contents"), Texts.Of("gui.diff.row.versionNotKnown"), Texts.Of("gui.diff.row.differentFile")),
        _ => null
    };

    /// <summary>
    /// Who, when and what the log recorded, in one cell of its own, or empty when it holds nothing. The recorded
    /// change as well, because it may be an older one than the row shows - <see cref="ChangeTrail"/> says how.
    /// </summary>
    private static string By(ServiceChange? change) => change switch
    {
        null => string.Empty,
        { Kind: ChangeKind.Installed } => Texts.Of("gui.diff.by.installed", HistoryWords.Who(change.By), HistoryWords.When(change.At)),
        _ => Texts.Of("gui.diff.by.changed", HistoryWords.Who(change.By), HistoryWords.When(change.At), HistoryWords.What(change))
    };

    /// <summary>
    /// The before and the after of each row one difference makes: one row, or for the triggers a row per
    /// trigger only one side holds, the other side the word for nothing (backlog 625, owner's decision "a
    /// line per trigger", 2026-10-27) - the command line's lines as rows, so the filter, the sort and the
    /// export take them without a mechanism of their own. Until then a trigger row held the two whole lists
    /// as JSON, about three thousand characters for an entry losing one of thirteen.
    ///
    /// <b>The two whole lists are still the row when there is no trigger to name</b> - nothing against an
    /// empty list, which a file can hold. A difference with no row under it would be silence. And when a
    /// side holds a trigger that is not one to say, which the core answers with no rows at all (since the
    /// review of PR #98).
    /// </summary>
    private static IEnumerable<ChangedRow> Rows(FieldDifference difference)
    {
        var what = Label(difference.Field);

        if (difference.Triggers is { } change && change.Removed.Count + change.Added.Count > 0)
        {
            return change.Removed.Select(trigger => new ChangedRow(what, Phrases.Trigger.Line(trigger), Value(null)))
                .Concat(change.Added.Select(trigger => new ChangedRow(what, Value(null), Phrases.Trigger.Line(trigger))));
        }

        // The recovery in words, one row, since 2026-11-23 (backlog 555), and the signature since 2026-12-22 -
        // as JSON each is braces. A side that is not one is shown as it is, and so are both when the words
        // would read the same.
        var (before, after) = difference.Field switch
        {
            "recovery" => Phrases.Recovery.Sides(difference.Before, difference.After, ", "),
            "signature" => Phrases.Signature.Sides(difference.Before, difference.After),
            _ => (null, null)
        };

        return [new ChangedRow(what, Value(before ?? difference.Before), Value(after ?? difference.After))];
    }

    /// <summary>One row a difference makes, before it is a <see cref="DiffLine"/>.</summary>
    private readonly record struct ChangedRow(string What, string Before, string After);

    /// <summary>A missing value in a word rather than a blank cell, which reads as the window running out of room.</summary>
    private static string Value(string? value) =>
        value is null ? Texts.Of("gui.diff.row.nothing") : Printable.Of(value);
}
