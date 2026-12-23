using Bws.Core;
using Bws.Core.Snapshots;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The window's comparison over a snapshot file with one odd value in it - the command line has the same search,
/// because each interface words a difference itself and either can trip where the other does not.
/// </summary>
public sealed class DamagedComparisonPropertyTests
{
    [Fact]
    [Trait("search", "weekly")]
    public void A_snapshot_with_one_odd_value_is_refused_in_words_or_shown_whole()
    {
        Damaged.Swapped(SnapshotJson.Render(Kept)).Searched(Holds, new(2_000) { Print = text => text });
    }

    /// <summary>
    /// The two it found on 2026-12-23, each of which ended the comparison with an exception: an entry with no
    /// display name and a file that does not name its machine. Neither was ever written by this product.
    /// </summary>
    [Theory]
    [InlineData("\"displayName\":\"BITS display name\"", "\"displayName\":null", "displayName")]
    [InlineData("\"machine\":", "\"machine\":null,\"was\":", "machine")]
    public void A_snapshot_missing_what_every_one_says_is_refused_with_what_is_missing(string whole, string damaged, string named)
    {
        var written = System.Text.Json.Nodes.JsonNode.Parse(SnapshotJson.Render(Kept))!.ToJsonString();

        Assert.True(SnapshotJson.TryRead(written, out _, out _));
        Assert.False(SnapshotJson.TryRead(written.Replace(whole, damaged, StringComparison.Ordinal), out _, out var refused));
        Assert.Contains(named, refused, StringComparison.Ordinal);
    }

    private static bool Holds(string text)
    {
        if (!SnapshotJson.TryRead(text, out var odd, out var refused))
        {
            return Damaged.IsASentence(refused);
        }

        return Shown(Kept, odd!) && Shown(odd!, Kept);
    }

    private static bool Shown(Snapshot before, Snapshot after)
    {
        if (!SnapshotDiff.TryBetween(before, after, out var diff, out var failure))
        {
            return Damaged.IsASentence(failure);
        }

        var sheet = DiffSheet.Of(new DiffSheet.Opened("a.json", before.Metadata), new DiffSheet.Opened("b.json", after.Metadata), diff);
        var each = DiffLines.Of(diff, DiffSides.TwoSnapshots, detail: DiffDetail.EveryField);
        var same = sheet.Lines.Concat(each).FirstOrDefault(line => line.Field is not null && line.Kind != DiffLineKind.NotCompared && line.Before == line.After);

        sheet.Filter.SearchText = "spool";
        _ = DiffExporting.AsCsv(sheet, sheet.Filter.Rows, ";");

        return same is null ? true : throw new InvalidOperationException($"A change shown as none: {same.Field}, {same.Before}.");
    }

    /// <summary>One entry holding every kind of value a snapshot can hold as an object, and one holding few.</summary>
    private static readonly Snapshot Kept = Snapshot.Of(
        [
            Rows.Entry("Spooler") with
            {
                RequiredBy = Reading<IReadOnlyList<string>>.Present(["Fax", "PrintNotify"]),
                Signature = Reading<BinarySignature>.Present(new BinarySignature(SignatureStatus.Trusted, 0, "Microsoft Windows")),
                FileVersion = Reading<string>.Present("10.0.26100.1"),
                BinaryHash = Reading<string>.Present("abc123"),
                Triggers = Reading<IReadOnlyList<ServiceTrigger>>.Present(
                [
                    new ServiceTrigger(TriggerKind.FirewallPort, TriggerAction.Start, Guid.Empty,
                        [new TriggerData(TriggerDataType.String, ["445", "TCP"])])
                ]),
                Recovery = Reading<RecoverySettings>.Present(new RecoverySettings(
                    new RecoveryList(
                        [new RecoveryItem(RecoveryAction.RestartService, TimeSpan.FromMinutes(1)), new RecoveryItem(RecoveryAction.Nothing, TimeSpan.Zero)],
                        TimeSpan.FromDays(1)) { Command = "report.exe" },
                    OnNonCrashFailures: true))
            },
            Rows.Entry("BITS") with { Account = Reading<string>.Denied(5, "Access is denied.") }
        ],
        note: "before the update",
        new SteppedClock());
}
