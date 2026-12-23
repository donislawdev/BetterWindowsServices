using Bws.Core;
using Bws.Core.History;
using Bws.Core.Snapshots;

namespace Bws.Gui.ViewModels;

/// <summary>
/// Everything that makes a comparison less than exact, one sentence each - shown ABOVE the table.
///
/// <b>First, not last, for the command line's reason:</b> somebody who reads the differences before
/// learning that one side was read without administrator rights has already believed something.
/// The same facts the command line says, in the window's own words and its own language file.
///
/// <b>Eight of them name the sides, and those come in two wordings since W2</b> - "the snapshot and
/// this window" against a machine read now, "the two snapshots" against a second file, which is the
/// wording the command line has always used for two files. The other four speak of "either side" and
/// are true of both.
/// </summary>
internal static class DiffCaveats
{
    internal static IReadOnlyList<string> Of(SnapshotDiff diff, DiffSides sides)
    {
        var caveats = diff.Caveats;
        var files = sides == DiffSides.TwoSnapshots;

        (bool Says, Func<string> Line)[] lines =
        [
            (caveats.ElevationDiffers, () => files ? Texts.Of("gui.diff.files.caveat.elevation") : Texts.Of("gui.diff.caveat.elevation")),
            (caveats.MachineDiffers, () => files ? Texts.Of("gui.diff.files.caveat.machine") : Texts.Of("gui.diff.caveat.machine")),
            (caveats.OperatingSystemDiffers, () => files ? Texts.Of("gui.diff.files.caveat.operatingSystem") : Texts.Of("gui.diff.caveat.operatingSystem")),
            (caveats.ToolVersionDiffers, () => files ? Texts.Of("gui.diff.files.caveat.tool") : Texts.Of("gui.diff.caveat.tool")),
            (caveats.LanguageDiffers, () => Texts.Of("gui.diff.caveat.language")),
            (caveats.AccountDiffers, () => files ? Texts.Of("gui.diff.files.caveat.account") : Texts.Of("gui.diff.caveat.account")),
            (caveats.FileVersionSourceDiffers, () => files ? Texts.Of("gui.diff.files.caveat.fileVersion") : Texts.Of("gui.diff.caveat.fileVersion")),
            (caveats.TriggerDetailDiffers, () => files ? Texts.Of("gui.diff.files.caveat.triggers") : Texts.Of("gui.diff.caveat.triggers")),
            (caveats.RecoveryNotRecorded, () => files ? Texts.Of("gui.diff.files.caveat.recovery") : Texts.Of("gui.diff.caveat.recovery")),
            (caveats.NotKnown.Count > 0, () => Texts.Of("gui.diff.caveat.notKnown", string.Join(", ", caveats.NotKnown))),
            (diff.NeitherRead.Count > 0, () => Texts.Of("gui.diff.caveat.neitherRead", string.Join(", ", diff.NeitherRead.Select(DiffLines.Label)))),
            (diff.LeftOut.Any, () => LeftOut(diff.LeftOut, files)),
            (diff.NotFullyCompared.Count > 0, () => NotCompared(diff.NotFullyCompared.Count))
        ];

        return [.. lines.Where(line => line.Says).Select(line => line.Line()), .. diff.RefusedInAll.Select(Refused)];
    }

    /// <summary>
    /// What the System log could not say about who made these changes, last because it takes nothing away
    /// from the comparison itself. Nothing at all when the log was never asked, or answered every question.
    ///
    /// <b>The entries are named</b>, because "not recorded" is worth looking into: a start type set in the
    /// registry rather than through the service manager leaves no line in the log.
    /// </summary>
    internal static IReadOnlyList<string> Of(ChangeTrail trail)
    {
        (bool Says, Func<string> Line)[] lines =
        [
            (trail.TiesInstallations, () => Texts.Of("gui.diff.trail.tied")),
            (trail.Failure is not null, () => Texts.Of("gui.diff.trail.failed", trail.Failure ?? string.Empty)),
            (trail.BeforeTheLog.Count > 0, () => trail.LogBegins is { } begins
                ? Texts.Of("gui.diff.trail.short", HistoryWords.When(begins), Named(trail.BeforeTheLog))
                : Texts.Of("gui.diff.trail.empty", Named(trail.BeforeTheLog))),
            (trail.NotRecorded.Count > 0, () => Texts.Of("gui.diff.trail.notRecorded", Named(trail.NotRecorded))),
            (trail.NotTied.Count > 0, () => Texts.Of("gui.diff.trail.notTied", Named(trail.NotTied)))
        ];

        return [.. lines.Where(line => line.Says).Select(line => line.Line())];
    }

    private static string Named(IReadOnlyList<string> entries) => string.Join(", ", entries.Select(Printable.Of));

    /// <summary>Per-user copies left out, counted on each side by the name the side goes by.</summary>
    private static string LeftOut(InstancesLeftOut leftOut, bool files) =>
        files
            ? Texts.Of("gui.diff.files.caveat.instancesLeftOut", leftOut.Earlier, leftOut.Later)
            : Texts.Of("gui.diff.caveat.instancesLeftOut", leftOut.Earlier, leftOut.Later);

    /// <summary>
    /// How many entries carry a row saying "not compared" - said above the table as well as in it, so
    /// somebody who reads only the top does not come away with "nothing changed".
    /// </summary>
    private static string NotCompared(int entries) =>
        entries == 1
            ? Texts.Of("gui.diff.caveat.notCompared.one", entries)
            : Texts.Of("gui.diff.caveat.notCompared.many", entries);

    /// <summary>
    /// What Windows refused to both sides, once, with the entries it refused it on - backlog 559, the same
    /// line the command line prints since 2026-10-14. Fields refused on the same entries share the sentence,
    /// or one entry nobody may read takes the table off the screen - <see cref="RefusedTogether"/>.
    /// </summary>
    private static string Refused(RefusedTogether refused)
    {
        var fields = string.Join(", ", refused.Fields.Select(DiffLines.Label));
        var entries = Named(refused.Entries);

        return (refused.Fields.Count, refused.Entries.Count) switch
        {
            (1, 1) => Texts.Of("gui.diff.caveat.refusedByBoth.one", fields, 1, entries),
            (1, _) => Texts.Of("gui.diff.caveat.refusedByBoth.many", fields, refused.Entries.Count, entries),
            (_, 1) => Texts.Of("gui.diff.caveat.refusedFields.one", refused.Fields.Count, entries, fields),
            _ => Texts.Of("gui.diff.caveat.refusedFields.many", refused.Fields.Count, refused.Entries.Count, fields, entries)
        };
    }
}
