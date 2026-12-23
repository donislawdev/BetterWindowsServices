using Bws.Core.History;
using Bws.Core.Snapshots;
using CsCheck;

namespace Bws.Cli.Tests;

/// <summary>
/// The three parts of a comparison a person reads - settings, programs, running state - and that nothing is
/// lost on the way into them. Owner's decision of 2026-12-22, after one Windows update between two
/// snapshots made 962 lines of report with fifteen worth reading in them.
/// </summary>
public sealed class DiffBriefTests
{
    [Fact]
    public void Entries_that_took_the_same_step_share_a_line_and_the_commonest_step_is_first()
    {
        var text = DiffText.Render(Of(
            Updated("Rare", "1.0", "2.0"),
            Updated("AFD", "10.0.1 (WinBuild)", "10.0.2 (WinBuild)"),
            Updated("Spooler", "10.0.1 (WinBuild)", "10.0.2 (WinBuild)")));

        Assert.Contains(Lines(
            "Program replaced, settings the same (3):",
            "  10.0.1 -> 10.0.2 (2): AFD, Spooler",
            "  1.0 -> 2.0 (1): Rare",
            ""), text, StringComparison.Ordinal);

        // No hash on the screen, and the way to them said.
        Assert.DoesNotContain("binaryHash", text, StringComparison.Ordinal);
        Assert.Contains("--full prints every field of every entry.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Settings_come_first_with_every_line_of_their_own()
    {
        var text = DiffText.Render(Of(
            Updated("AFD", "1", "2"),
            new ChangedEntry("BITS", "Background transfer", [Moved("startType", "Manual", "Automatic"), Ran("Stopped", "Running")], [])));

        Assert.Contains(Lines(
            "Settings changed (1):",
            "  BITS  Background transfer",
            "    startType: Manual -> Automatic",
            "",
            "Program replaced, settings the same (1):",
            "  1 -> 2 (1): AFD",
            "",
            "Running or stopped (1, counting those listed above):",
            "  Stopped -> Running (1): BITS",
            "",
            "Added 0, removed 0. Entries with settings changed: 1, with only the program replaced: 1, with a different running state: 1."),
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_different_file_under_the_same_version_is_named_and_never_mixed_with_one_whose_version_nobody_knows()
    {
        var kept = new ChangedEntry("Kept", "Kept", [Moved("binaryHash", "a", "b")], []) { VersionOnBothSides = "9.0" };
        var unknown = kept with { ServiceName = "Unknown", VersionOnBothSides = null };
        var beside = kept with { ServiceName = "Beside", Differences = [Moved("binaryHash", "a", "b"), Moved("startType", "Manual", "Disabled")] };

        var text = DiffText.Render(Of(kept, unknown, beside));

        Assert.Contains("  same version, different file (1): Kept" + Environment.NewLine, text, StringComparison.Ordinal);
        Assert.Contains("  different file, version not known (1): Unknown" + Environment.NewLine, text, StringComparison.Ordinal);
        Assert.Contains(Lines(
            "    binaryHash: a -> b",
            "      a different file that states the same version, 9.0",
            "    startType: Manual -> Disabled"), text, StringComparison.Ordinal);
    }

    [Fact]
    public void An_entry_with_a_changed_signature_is_listed_on_its_own_in_words()
    {
        const string Signed = """{"status":"Trusted","resultCode":0,"publisher":"Contoso"}""";
        const string Broken = """{"status":"Tampered","resultCode":-2146869232,"publisher":"Contoso"}""";

        var text = DiffText.Render(Of(new ChangedEntry(
            "Agent", "Contoso agent", [Moved("fileVersion", "1", "2"), Moved("signature", Signed, Broken)], [])));

        Assert.Contains(Lines(
            "  Agent  Contoso agent",
            "    fileVersion: 1 -> 2",
            "    signature: Trusted, Contoso -> Tampered, Contoso (not verified)"), text, StringComparison.Ordinal);

        // Two values the words cannot tell apart are shown as they are, or it would be one value twice.
        var number = Signed.Replace("0,", "5,", StringComparison.Ordinal);

        Assert.Contains(
            $"signature: {Signed} -> {number}",
            DiffText.Render(Of(new ChangedEntry("Agent", "Agent", [Moved("signature", Signed, number)], []))),
            StringComparison.Ordinal);
    }

    [Fact]
    public void What_could_not_be_compared_is_admitted_wherever_the_entry_stands()
    {
        var text = DiffText.Render(Of(
            Updated("AFD", "1", "2") with { Incomparable = ["requiredBy"] },
            new ChangedEntry("Netlogon", "Netlogon", [Ran("Running", "Stopped")], ["account"])) with
        {
            NotFullyCompared =
            [
                new ChangedEntry("LSM", "LSM", [], ["securityDescriptor"]),
                new ChangedEntry("BFE", "BFE", [], ["requiredBy"]),
                new ChangedEntry("RpcSs", "RpcSs", [], ["requiredBy"])
            ]
        });

        Assert.Contains("    requiredBy: not compared, one of the two snapshots holds no value for it", text, StringComparison.Ordinal);
        Assert.Contains(Lines(
            "Running or stopped (1):",
            "  Netlogon  Netlogon",
            "    status: Running -> Stopped  (running state, not configuration)",
            "    account: not compared, one of the two snapshots holds no value for it"), text, StringComparison.Ordinal);
        Assert.Contains(Lines("  requiredBy (2): BFE, RpcSs", "  securityDescriptor (1): LSM"), text, StringComparison.Ordinal);
    }

    [Fact]
    public void Full_lists_each_entry_with_each_field_and_gathers_nothing()
    {
        var text = DiffText.Render(Of(Updated("AFD", "1", "2"), Updated("Spooler", "1", "2")), full: true);

        Assert.Contains(Lines(
            "Changed (2):",
            "  AFD  AFD",
            "    binaryHash: a -> b",
            "    fileVersion: 1 -> 2",
            "  Spooler  Spooler",
            "    binaryHash: a -> b",
            "    fileVersion: 1 -> 2",
            "",
            "Added 0, removed 0, changed 2. Fields differing: 4 in configuration, 0 in running state."), text, StringComparison.Ordinal);
        Assert.DoesNotContain("--full", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Who_did_it_stands_under_the_change_and_what_nobody_knows_is_said_by_name(bool full)
    {
        var at = new DateTimeOffset(2026, 12, 20, 10, 20, 0, TimeSpan.Zero);
        var earlier = Snapshot([("BITS", "Manual"), ("Spooler", "Manual")], at.AddDays(-1));
        var now = Snapshot([("BITS", "Automatic"), ("Spooler", "Disabled"), ("New", "Manual")], at.AddDays(1));

        Assert.True(SnapshotDiff.TryBetween(earlier, now, out var diff, out var failure), failure);

        var trail = ChangeTrail.Read(diff, earlier, now, new Recorded(new ChangeHistory(
            new LogCoverage { Name = "System", ReachesBack = at.AddDays(-9), Overwritten = false, Full = false, Mode = LogMode.Circular },
            [
                new ServiceChange
                {
                    At = at,
                    Kind = ChangeKind.StartTypeChanged,
                    ServiceName = "BITS",
                    By = new Actor("S-1-5-18", "SYSTEM"),
                    Words = new WindowsWords("a", "b", null, null)
                }
            ])));

        var text = DiffText.Render(diff, trail, full);

        Assert.Contains(Lines("    startType: Manual -> Automatic", $"      last recorded {HistoryText.When(at)} by SYSTEM: a -> b"), text, StringComparison.Ordinal);
        Assert.Contains("holds no start type change since the snapshot for: Spooler", text, StringComparison.Ordinal);
        Assert.Contains("holds no installation since the snapshot that matches: New", text, StringComparison.Ordinal);

        // And with no trail to follow, not a word about a log nobody opened.
        Assert.DoesNotContain("System log", DiffText.Render(diff, trail: null, full), StringComparison.Ordinal);
    }

    /// <summary>
    /// Every entry that changed is named in both reports, every field of it in the full one, and no gathered
    /// line runs past its width unless one name alone is longer.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void No_entry_is_lost_on_the_way_into_the_report()
    {
        Changes.Searched(
            entries =>
            {
                var brief = DiffText.Render(Of([.. entries]));
                var full = DiffText.Render(Of([.. entries]), full: true);

                // Names are unique and none is a part of another or of any word around them.
                return entries.TrueForAll(entry => brief.Contains(entry.ServiceName, StringComparison.Ordinal)
                        && full.Contains(entry.ServiceName, StringComparison.Ordinal))
                    && entries.SelectMany(entry => entry.Differences).All(one => full.Contains($"    {one.Field}: ", StringComparison.Ordinal))
                    && brief.Split(Environment.NewLine).All(line => line.Length <= 100 || !line.Contains("#, #", StringComparison.Ordinal));
            },
            new(2_000) { Print = entries => string.Join("; ", entries.Select(one => one.ServiceName + " " + string.Join(",", one.Differences.Select(field => field.Field)))) });
    }

    private static readonly Gen<ChangedEntry> Change =
        Gen.Select(Gen.Int[1, 63], Gen.Int[0, 3], Gen.Bool, Gen.Bool).Select(dice =>
        {
            var (fields, version, admits, known) = dice;

            FieldDifference[] all =
            [
                Moved("binaryHash", "a", "b"),
                Moved("fileVersion", $"1.{version}", "2"),
                Moved("startType", "Manual", "Disabled"),
                Moved("signature", "{}", null),
                Moved("binaryPath", "one", "another"),
                Ran("Running", version > 1 ? "Stopped" : "Paused")
            ];

            return new ChangedEntry(string.Empty, "shown", [.. all.Where((_, at) => (fields & (1 << at)) != 0)], admits ? ["account"] : [])
            {
                VersionOnBothSides = known ? "3" : null
            };
        });

    private static readonly Gen<List<ChangedEntry>> Changes = Change.List[1, 40].Select(entries =>
        entries.Select((entry, at) => entry with { ServiceName = $"#{at}{new string('x', at % 30)}#" }).ToList());

    private static SnapshotDiff Of(params ChangedEntry[] changed) =>
        new(
            [], [], changed, [], [], [], [],
            new ComparisonCaveats(false, false, false, false, false, false, false, false, false, []),
            new InstancesLeftOut(0, 0),
            []);

    private static ChangedEntry Updated(string name, string before, string after) =>
        new(name, name, [Moved("binaryHash", "a", "b"), Moved("fileVersion", before, after)], []);

    private static FieldDifference Moved(string field, string? before, string? after) =>
        new(field, DifferenceGroup.Configuration, before, after);

    private static FieldDifference Ran(string before, string after) => new("status", DifferenceGroup.RunningState, before, after);

    private static string Lines(params string[] lines) => string.Join(Environment.NewLine, lines);

    private static Snapshot Snapshot((string Name, string StartType)[] entries, DateTimeOffset at)
    {
        var taken = Bws.Core.Snapshots.Snapshot.Of(
            [
                .. entries.Select(entry => Entries.Plain(entry.Name, entry.Name) with
                {
                    StartType = Bws.Core.Reading<Bws.Core.StartType>.Present(Enum.Parse<Bws.Core.StartType>(entry.StartType))
                })
            ],
            note: null,
            new Bws.Core.SystemClock());

        return taken with { Metadata = taken.Metadata with { TakenAt = at } };
    }

    private sealed class Recorded(ChangeHistory history) : IChangeHistoryReader
    {
        public ChangeHistory Read() => history;
    }
}
