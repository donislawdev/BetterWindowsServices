using Bws.Core;
using Bws.Core.Snapshots;

namespace Bws.Cli.Tests;

/// <summary>
/// A snapshot file with one odd value in it, compared with the one it was made from. The reader either
/// refuses the file in a person's words, or takes it - and then everything a comparison prints about it has to
/// come out, because the file is somebody's audit and the machine it was taken on may be gone.
/// </summary>
public sealed class DamagedSnapshotPropertyTests
{
    [Fact]
    [Trait("search", "weekly")]
    public void A_snapshot_with_one_odd_value_is_refused_in_words_or_compared_and_printed_whole()
    {
        Damaged.Swapped(SnapshotJson.Render(Kept)).Searched(Holds, new(4_000) { Print = text => text });
    }

    private static bool Holds(string text)
    {
        if (!SnapshotJson.TryRead(text, out var odd, out var refused))
        {
            return Damaged.IsASentence(refused) ? true : throw new InvalidOperationException("The refusal is no sentence: " + refused);
        }

        return Compared(Kept, odd!) && Compared(odd!, Kept);
    }

    private static bool Compared(Snapshot before, Snapshot after)
    {
        if (!SnapshotDiff.TryBetween(before, after, out var diff, out var failure))
        {
            return Damaged.IsASentence(failure);
        }

        _ = DiffText.Render(diff);
        _ = DiffJson.Render(diff);

        var same = DiffText.Render(diff, full: true).Split(Environment.NewLine).FirstOrDefault(SaysNothing);

        return same is null ? true : throw new InvalidOperationException("A change printed as none: " + same);
    }

    /// <summary>A line of a changed field whose two sides read the same - "startType: Manual -> Manual".</summary>
    private static bool SaysNothing(string line)
    {
        const string arrow = " -> ";

        var colon = line.IndexOf(": ", StringComparison.Ordinal);

        if (colon < 0 || !line.StartsWith("    ", StringComparison.Ordinal))
        {
            return false;
        }

        var said = line[(colon + 2)..];
        var half = said[..(Math.Max(0, said.Length - arrow.Length) / 2)];

        return half.Length > 0 && half + arrow + half == said;
    }

    /// <summary>One entry holding every kind of value a snapshot can, and one holding few.</summary>
    private static readonly Snapshot Kept = Snapshot.Of(
        [
            Entries.Full with
            {
                RequiredBy = Reading<IReadOnlyList<string>>.Present(["Fax", "PrintNotify"]),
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
            Entries.Plain("BITS", "Background transfer") with { Account = Reading<string>.Denied(5, "Access is denied.") }
        ],
        note: "before the update",
        new SystemClock());
}
