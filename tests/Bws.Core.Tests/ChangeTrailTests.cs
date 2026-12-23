using System.ComponentModel;
using Bws.Core.History;
using Bws.Core.Snapshots;

namespace Bws.Core.Tests;

/// <summary>
/// Who made a change a comparison found. <b>This names a person</b>, so most of what is here is about the
/// changes it must not take: one from before the snapshot, one from another entry, one it is only nearly
/// sure of. And about what it says when it does not know, because a change with no author reads as one
/// nobody looked up.
/// </summary>
public sealed class ChangeTrailTests
{
    private const int Before = 1_000;
    private const int Now = 9_000;

    [Fact]
    public void The_last_change_between_the_two_sides_is_the_one_named()
    {
        var trail = Trail(
            [Entry("Spooler", StartType.Manual)],
            [Entry("Spooler", StartType.Disabled)],
            Log(
                at: 0,
                Moved("Spooler", 9_500, "after"),
                Moved("spooler", 5_000, "last"),
                Moved("Spooler", 4_000, "first"),
                Moved("Spooler", 500, "earlier")));

        Assert.Equal("last", trail.StartTypeOf("Spooler")?.By?.Name);
        Assert.Equal("last", trail.Of("SPOOLER", "startType")?.By?.Name);

        // Any other field of the same entry has nobody: the log records none, and naming the one who
        // changed the start type beside a changed account would accuse somebody of it.
        Assert.Null(trail.Of("Spooler", "account"));
        Assert.Empty(trail.NotRecorded);
    }

    [Fact]
    public void A_change_from_before_the_snapshot_or_of_another_entry_names_nobody()
    {
        var trail = Trail(
            [Entry("Spooler", StartType.Manual)],
            [Entry("Spooler", StartType.Disabled)],
            Log(
                at: 0,
                Moved("BITS", 5_000, "another entry"),
                Moved(null, 5_000, "no name"),
                Moved("Spooler", null, "no time"),
                Moved("Spooler", 999, "before")));

        Assert.Null(trail.StartTypeOf("Spooler"));
        Assert.Equal(["Spooler"], trail.NotRecorded);
        Assert.Empty(trail.BeforeTheLog);
    }

    [Fact]
    public void An_installation_is_tied_only_by_its_display_name_and_its_command_together()
    {
        const string Command = @"C:\Program Files\Contoso\agent.exe";

        ScmEntry[] now = [Entry("Spooler", StartType.Manual), Installed("contoso", "Contoso Agent", Command)];

        var tied = Added(now, Put("Contoso Agent", Command.ToUpperInvariant(), "somebody"));

        Assert.Equal("somebody", tied.InstallationOf("contoso")?.By?.Name);

        // Said wherever one is shown, because the log holds no service name and the tie is made without it.
        Assert.True(tied.TiesInstallations);

        foreach (var near in new[]
                 {
                     Put("Contoso Agent", @"C:\elsewhere\agent.exe", "x"),
                     Put("Contoso Agent", null, "x"),
                     Put("contoso agent", Command, "x"),
                     Put(null, Command, "x")
                 })
        {
            var trail = Added(now, near);

            Assert.Null(trail.InstallationOf("contoso"));
            Assert.False(trail.TiesInstallations);
            Assert.Equal(["contoso"], trail.NotTied);
            Assert.Empty(trail.NotRecorded);
        }
    }

    [Fact]
    public void A_log_that_begins_after_the_snapshot_is_said_with_when_and_for_whom()
    {
        var trail = Trail(
            [Entry("Spooler", StartType.Manual), Entry("BITS", StartType.Manual)],
            [Entry("Spooler", StartType.Disabled), Entry("BITS", StartType.Disabled), Entry("New", StartType.Manual)],
            Log(
                at: 2_000,
                Moved("BITS", 5_000, "somebody")));

        Assert.Equal("somebody", trail.StartTypeOf("BITS")?.By?.Name);
        Assert.Equal(["Spooler", "New"], trail.BeforeTheLog);
        Assert.Equal(DateTimeOffset.UnixEpoch.AddSeconds(2_000), trail.LogBegins);

        // Not "the log holds no line": the line may have been in the part that is gone.
        Assert.Empty(trail.NotRecorded);
        Assert.Empty(trail.NotTied);
    }

    [Fact]
    public void An_empty_log_is_said_too()
    {
        var trail = Trail([Entry("Spooler", StartType.Manual)], [Entry("Spooler", StartType.Disabled)], Log(at: null));

        Assert.Equal(["Spooler"], trail.BeforeTheLog);
        Assert.Null(trail.LogBegins);
    }

    [Fact]
    public void A_log_that_cannot_be_read_leaves_the_comparison_and_says_why()
    {
        var trail = Trail(
            [Entry("Spooler", StartType.Manual)], [Entry("Spooler", StartType.Disabled)], new Refusing(new Win32Exception(5, "Access is denied.")));

        Assert.Equal("Access is denied.", trail.Failure);
        Assert.Null(trail.StartTypeOf("Spooler"));
    }

    [Fact]
    public void A_mistake_of_this_tool_is_not_dressed_up_as_a_log_that_refused()
    {
        Assert.Throws<InvalidOperationException>(() => Trail(
            [Entry("Spooler", StartType.Manual)], [Entry("Spooler", StartType.Disabled)], new Refusing(new InvalidOperationException())));
    }

    /// <summary>
    /// The reader throws whenever it is asked, and the test above shows it would be heard - so this passing
    /// means nobody asked.
    /// </summary>
    [Fact]
    public void The_log_is_not_opened_when_it_has_nothing_to_say()
    {
        var never = new Refusing(new InvalidOperationException());
        ScmEntry[] machine = [Entry("Spooler", StartType.Manual)];

        Assert.Same(ChangeTrail.None, Trail(machine, machine, never));

        // Changes, and none the log records: an entry that only stopped, an account, an entry that is gone.
        Assert.Same(ChangeTrail.None, Trail(
            [.. machine, Entry("Gone", StartType.Manual)],
            [machine[0] with { Status = EntryStatus.Stopped, Account = Reading<string>.Present("somebody else") }],
            never));
    }

    [Fact]
    public void Another_machine_is_never_looked_up_in_this_ones_log()
    {
        var earlier = Machines.Taken([Entry("Spooler", StartType.Manual)], at: Before);
        var there = earlier with { Metadata = earlier.Metadata with { Machine = "ELSEWHERE" } };
        var now = Machines.Taken([Entry("Spooler", StartType.Disabled)], at: Now);

        Assert.True(SnapshotDiff.TryBetween(there, now, out var diff, out var failure), failure);
        Assert.Same(ChangeTrail.None, ChangeTrail.Read(diff, there, now, new Refusing(new InvalidOperationException())));
    }

    private static ChangeTrail Added(IReadOnlyList<ScmEntry> now, ServiceChange change) =>
        Trail([now[0]], now, Log(at: 0, change));

    private static ChangeTrail Trail(IReadOnlyList<ScmEntry> before, IReadOnlyList<ScmEntry> now, ChangeHistory history) =>
        Trail(before, now, new Recorded(history));

    private static ChangeTrail Trail(IReadOnlyList<ScmEntry> before, IReadOnlyList<ScmEntry> now, IChangeHistoryReader reader)
    {
        var earlier = Machines.Taken(before, at: Before);
        var later = Machines.Taken(now, at: Now);

        Assert.True(SnapshotDiff.TryBetween(earlier, later, out var diff, out var failure), failure);

        return ChangeTrail.Read(diff, earlier, later, reader);
    }

    private static ChangeHistory Log(int? at, params ServiceChange[] changes) => new(
        new LogCoverage
        {
            Name = "System",
            ReachesBack = at is { } seconds ? DateTimeOffset.UnixEpoch.AddSeconds(seconds) : null,
            Overwritten = false,
            Full = false,
            Mode = LogMode.Circular
        },
        changes);

    private static ServiceChange Moved(string? name, int? at, string by) => new()
    {
        At = at is { } seconds ? DateTimeOffset.UnixEpoch.AddSeconds(seconds) : null,
        Kind = ChangeKind.StartTypeChanged,
        ServiceName = name,
        By = new Actor("S-1-5-21-1-2-3-1001", by),
        Words = new WindowsWords("a", "b", null, null)
    };

    private static ServiceChange Put(string? shown, string? command, string by) => new()
    {
        At = DateTimeOffset.UnixEpoch.AddSeconds(5_000),
        Kind = ChangeKind.Installed,
        DisplayName = shown,
        BinaryPath = command,
        By = new Actor("S-1-5-21-1-2-3-1001", by),
        Words = new WindowsWords(null, null, "service", "auto")
    };

    private static ScmEntry Entry(string name, StartType startType) =>
        Entries.Any with { ServiceName = name, DisplayName = $"{name} display name", StartType = Reading<StartType>.Present(startType) };

    private static ScmEntry Installed(string name, string shown, string command) =>
        Entry(name, StartType.Automatic) with { DisplayName = shown, BinaryPath = Reading<string>.Present(command) };

    private sealed class Recorded(ChangeHistory history) : IChangeHistoryReader
    {
        public ChangeHistory Read() => history;
    }

    private sealed class Refusing(Exception why) : IChangeHistoryReader
    {
        public ChangeHistory Read() => throw why;
    }
}
