using System.Text;
using Bws.Core.Snapshots;

namespace Bws.Cli;

/// <summary>
/// What makes a printed comparison less than exact, said before anything it found. The window's side of the
/// same sentences is its own <c>DiffCaveats</c>.
/// </summary>
internal static class DiffCaveatText
{
    /// <summary>
    /// Every line that makes the comparison less than exact, and a blank line after them when there
    /// were any.
    ///
    /// <b>Collected and then written, since 2026-09-30</b>, when three caveats and the count of
    /// per-user copies joined the four there were. One condition per line of a table rather than a
    /// flag set in eight branches - the shape a method pays for once it is long enough to be counted.
    /// </summary>
    internal static void Write(StringBuilder text, SnapshotDiff diff)
    {
        var said = Lines(diff);

        foreach (var line in said)
        {
            text.AppendLine(line);
        }

        if (said.Count > 0)
        {
            text.AppendLine();
        }
    }

    /// <summary>The same lines on their own.</summary>
    internal static IReadOnlyList<string> Lines(SnapshotDiff diff)
    {
        var caveats = diff.Caveats;

        (bool Says, Func<string> Line)[] lines =
        [
            (caveats.ElevationDiffers, () => Texts.Of("cli.diff.caveat.elevation")),
            (caveats.MachineDiffers, () => Texts.Of("cli.diff.caveat.machine")),
            (caveats.OperatingSystemDiffers, () => Texts.Of("cli.diff.caveat.operatingSystem")),
            (caveats.ToolVersionDiffers, () => Texts.Of("cli.diff.caveat.tool")),
            (caveats.LanguageDiffers, () => Texts.Of("cli.diff.caveat.language")),
            (caveats.AccountDiffers, () => Texts.Of("cli.diff.caveat.account")),
            (caveats.FileVersionSourceDiffers, () => Texts.Of("cli.diff.caveat.fileVersion")),
            (caveats.TriggerDetailDiffers, () => Texts.Of("cli.diff.caveat.triggers")),
            (caveats.RecoveryNotRecorded, () => Texts.Of("cli.diff.caveat.recovery")),
            (caveats.NotKnown.Count > 0, () => Texts.Of("cli.diff.caveat.notKnown", string.Join(", ", caveats.NotKnown))),
            (diff.NeitherRead.Count > 0, () => Texts.Of("cli.diff.caveat.neitherRead", string.Join(", ", diff.NeitherRead))),
            (diff.LeftOut.Any, () => Texts.Of("cli.diff.caveat.instancesLeftOut", diff.LeftOut.Earlier, diff.LeftOut.Later))
        ];

        return
        [
            .. lines.Where(line => line.Says).Select(line => line.Line()),
            .. diff.RefusedInAll.Select(Refused)
        ];
    }

    /// <summary>
    /// What Windows refused to both snapshots, said once with the entries it was refused on - backlog 559,
    /// owner's decision of 2026-10-14. Until then each of those entries stood under "not fully compared", so
    /// this machine compared with itself a minute later printed ten of them every time. Fields refused on the
    /// same entries share the sentence - <see cref="RefusedTogether"/>.
    /// </summary>
    private static string Refused(RefusedTogether refused)
    {
        var fields = string.Join(", ", refused.Fields);
        var entries = string.Join(", ", refused.Entries);

        return (refused.Fields.Count, refused.Entries.Count) switch
        {
            (1, 1) => Texts.Of("cli.diff.caveat.refusedByBoth.one", fields, 1, entries),
            (1, _) => Texts.Of("cli.diff.caveat.refusedByBoth.many", fields, refused.Entries.Count, entries),
            (_, 1) => Texts.Of("cli.diff.caveat.refusedFields.one", refused.Fields.Count, entries, fields),
            _ => Texts.Of("cli.diff.caveat.refusedFields.many", refused.Fields.Count, refused.Entries.Count, fields, entries)
        };
    }
}
