using Bws.Core.Snapshots;
using Bws.Core.Tests.Fakes;

namespace Bws.Core.Tests;

/// <summary>
/// What a comparison looks at, and what makes it answer "drifted".
///
/// <b>Two decisions of the owner, 2026-09-30, stability report D-1 and D-2.</b> Per-user session
/// copies are left out of both sides and counted, because each belongs to one signed-in session and
/// comes and goes with it. And <c>--exit-code</c> answers about configuration only, because running
/// state has been reported apart from drift since 2026-08-01 and still decided the exit code.
/// </summary>
public sealed class ComparisonScopeTests
{
    [Fact]
    public void Session_copies_are_left_out_on_both_sides_and_counted()
    {
        // Two sessions signed in before, one after - a copy went away and another arrived, which
        // is somebody signing out and somebody else in, not a change to the machine.
        var diff = Between(
            [Entry("Spooler"), Copy("CDPUserSvc_1036d1"), Copy("CDPUserSvc_2e71a")],
            [Entry("Spooler"), Copy("CDPUserSvc_5c01f")]);

        Assert.Empty(diff.Added);
        Assert.Empty(diff.Removed);
        Assert.False(diff.Drifted);
        Assert.Equal(new InstancesLeftOut(2, 1), diff.LeftOut);
    }

    [Fact]
    public void A_copy_whose_settings_changed_is_not_compared_either()
    {
        // The same copy on both sides, differing - still left out, not only when it comes and goes.
        var diff = Between(
            [Copy("CDPUserSvc_1036d1")],
            [Copy("CDPUserSvc_1036d1") with { StartType = Reading<StartType>.Present(StartType.Disabled) }]);

        Assert.Empty(diff.Changed);
        Assert.Empty(diff.NotFullyCompared);
        Assert.Equal(new InstancesLeftOut(1, 1), diff.LeftOut);
    }

    /// <summary>
    /// The copies were left out as entries and still counted by name in the list of what needs a driver -
    /// owner's decision of 2026-12-22. Five entries on the owner's machine were reported as changed for
    /// nothing but somebody signing in again, and a script asking for the exit code was told of drift.
    /// </summary>
    [Fact]
    public void A_session_copy_in_the_list_of_what_needs_an_entry_is_not_a_change()
    {
        var diff = Between(
            [NeededBy("Mup", "CDPUserSvc_1036d1", "Netlogon"), Copy("CDPUserSvc_1036d1")],
            [NeededBy("Mup", "Netlogon", "CDPUserSvc_5c01f"), Copy("CDPUserSvc_5c01f")]);

        Assert.Empty(diff.Changed);
        Assert.False(diff.Drifted);
    }

    [Fact]
    public void An_entry_only_a_session_copy_needed_is_the_same_as_one_nothing_needs()
    {
        // A snapshot holds "nothing needs it" as no list rather than an empty one, so taking the copy out must
        // leave that - or the entry differs the moment somebody signs out.
        var diff = Between(
            [NeededBy("Mup", "CDPUserSvc_1036d1"), Copy("CDPUserSvc_1036d1")],
            [Entry("Mup") with { RequiredBy = Reading<IReadOnlyList<string>>.Absent() }]);

        Assert.Empty(diff.Changed);
        Assert.False(diff.Drifted);
    }

    [Fact]
    public void Everything_else_in_that_list_still_is()
    {
        // The other half, or the test above would pass with the field not compared at all. The last name has
        // the shape of a copy and nobody lists a copy called that, so it counts - by the role, never the name.
        var diff = Between(
            [NeededBy("Mup", "CDPUserSvc_1036d1", "Netlogon"), Copy("CDPUserSvc_1036d1")],
            [NeededBy("Mup", "Netlogon", "Vendor_1036d1")]);

        var difference = Assert.Single(Assert.Single(diff.Changed).Differences);

        Assert.Equal("requiredBy", difference.Field);
        Assert.DoesNotContain("CDPUserSvc", difference.Before, StringComparison.Ordinal);
        Assert.Contains("Vendor_1036d1", difference.After, StringComparison.Ordinal);
        Assert.True(diff.Drifted);
    }

    /// <summary>
    /// What needs an entry, when one side was not shown one of them. Windows leaves it out of the list and out of the
    /// answer to "what needs this one" alike, so both snapshots of an untouched machine differ there too - measured
    /// 2026-12-28 on four entries. Both ways round, and beside a name both sides know, which still counts.
    /// </summary>
    [Theory]
    [InlineData(true, "Hidden", true)]
    [InlineData(false, "Hidden", true)]
    [InlineData(true, "Netlogon", false)]
    [InlineData(false, "Netlogon", false)]
    public void An_entry_one_side_was_not_shown_is_no_change_of_what_it_needs(bool wholeFirst, string missing, bool quiet)
    {
        // Spelled the other way in the list than on the entry, because Windows does not hold the case of a name.
        ScmEntry[] all = [NeededBy("EventLog", "Netlogon", "HIDDEN"), Entry("Netlogon"), Entry("Hidden")];
        ScmEntry[] shown = [NeededBy("EventLog", missing == "Hidden" ? "Netlogon" : "Other"), Entry("Netlogon")];

        var whole = Taken(all) with { Metadata = ComparisonCaveatTests.Metadata() with { Elevated = true } };
        var limited = Taken(shown) with { Metadata = ComparisonCaveatTests.Metadata() with { Elevated = false } };

        Assert.True(SnapshotDiff.TryBetween(wholeFirst ? whole : limited, wholeFirst ? limited : whole, out var diff, out var failure), failure);

        Assert.Equal(quiet, diff.Changed.Count == 0);
        Assert.Equal(quiet, !diff.Drifted);
        Assert.Equal("Hidden", Assert.Single(diff.Uncertain).ServiceName);
    }

    /// <summary>
    /// A name can be a copy on one side and an ordinary service on the other - somebody signed out, and
    /// something was installed under the name. Each side is read by what it says itself, both ways round.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_ordinary_service_under_the_name_a_copy_has_on_the_other_side_still_counts(bool copyFirst)
    {
        ScmEntry[] copy = [NeededBy("Mup", "Vendor_1036d1", "Netlogon"), Copy("Vendor_1036d1")];
        ScmEntry[] ordinary = [NeededBy("Mup", "Vendor_1036d1", "Netlogon"), Entry("Vendor_1036d1")];

        var diff = copyFirst ? Between(copy, ordinary) : Between(ordinary, copy);
        var difference = Assert.Single(Assert.Single(diff.Changed, entry => entry.ServiceName == "Mup").Differences);

        Assert.Equal("requiredBy", difference.Field);
        Assert.DoesNotContain("Vendor_1036d1", copyFirst ? difference.Before : difference.After, StringComparison.Ordinal);
        Assert.Contains("Vendor_1036d1", copyFirst ? difference.After : difference.Before, StringComparison.Ordinal);
    }

    [Fact]
    public void The_template_the_copies_are_made_from_is_still_compared()
    {
        var template = Entry("CDPUserSvc") with { PerUserRole = PerUserRole.Template };

        var diff = Between(
            [template],
            [template with { StartType = Reading<StartType>.Present(StartType.Disabled) }]);

        Assert.Equal("startType", Assert.Single(Assert.Single(diff.Changed).Differences).Field);
        Assert.True(diff.Drifted);
        Assert.False(diff.LeftOut.Any);
    }

    [Fact]
    public void A_name_shaped_like_a_copy_is_not_a_copy()
    {
        // By the role the type bits give, never by the name - a real service whose name happens
        // to end in an underscore and hex digits is a service, and it appearing is drift.
        var diff = Between([Entry("Spooler")], [Entry("Spooler"), Entry("Vendor_1036d1")]);

        Assert.Equal("Vendor_1036d1", Assert.Single(diff.Added).ServiceName);
        Assert.False(diff.LeftOut.Any);
    }

    [Fact]
    public void An_entry_that_differs_only_in_running_state_is_reported_and_is_not_drift()
    {
        // The case --exit-code paged somebody over until 2026-09-30: nothing about how the machine
        // is set up moved, a service stopped by itself.
        var diff = Between([Entry("Spooler")], [Entry("Spooler") with { Status = EntryStatus.Stopped }]);

        Assert.Equal(DifferenceGroup.RunningState, Assert.Single(Assert.Single(diff.Changed).Differences).Group);
        Assert.False(diff.Drifted);

        // And it is still in front of a person - the report must not say "no differences" over it.
        Assert.True(diff.Reported);
    }

    [Fact]
    public void Running_state_beside_a_configuration_change_is_drift()
    {
        var diff = Between(
            [Entry("Spooler")],
            [Entry("Spooler") with
            {
                Status = EntryStatus.Stopped,
                StartType = Reading<StartType>.Present(StartType.Disabled)
            }]);

        Assert.True(diff.Drifted);
    }

    [Fact]
    public void Nothing_to_report_is_said_as_nothing()
    {
        var diff = Between([Entry("Spooler")], [Entry("Spooler")]);

        Assert.False(diff.Reported);
        Assert.False(diff.Drifted);
    }

    private static SnapshotDiff Between(IReadOnlyList<ScmEntry> before, IReadOnlyList<ScmEntry> after)
    {
        Assert.True(SnapshotDiff.TryBetween(Taken(before), Taken(after), out var diff, out var failure), failure);

        return diff;
    }

    private static Snapshot Taken(IReadOnlyList<ScmEntry> entries) =>
        Snapshot.Of(entries, note: null, new FakeClock()) with { Metadata = ComparisonCaveatTests.Metadata() };

    private static ScmEntry Entry(string name) =>
        Entries.Any with { ServiceName = name, DisplayName = $"{name} display name" };

    private static ScmEntry NeededBy(string name, params string[] needing) =>
        Entry(name) with { RequiredBy = Reading<IReadOnlyList<string>>.Present(needing) };

    private static ScmEntry Copy(string name) =>
        Entry(name) with { PerUserRole = PerUserRole.Instance };
}
