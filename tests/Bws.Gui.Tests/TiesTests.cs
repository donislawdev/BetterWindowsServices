using Bws.Core;
using Bws.Core.Querying;
using CsCheck;

namespace Bws.Gui.Tests;

/// <summary>
/// What needs what. The details and the actions both ask here, so a mistake would tell somebody that a stop touches fewer
/// services than it does.
/// </summary>
public sealed class TiesTests
{
    [Fact]
    public void What_a_service_needs_is_found_by_name_and_by_group()
    {
        var disk = Rows.Driver("disk") with { LoadOrderGroup = Reading<string>.Present("SCSI Class") };
        var top = Rows.Entry("Top") with { DependsOn = OfferedActionTests.Names("rpcss", "+scsi class", "Gone", "Top", "+Nobody") };
        var (ties, rows) = Of(top, Rows.Entry("RpcSs"), disk);

        // Names are the same in any case, one that is not on this computer is left out, and so is the service itself.
        Assert.Equal(["RpcSs", "disk"], Named(ties.Needs(rows["Top"])));
        Assert.Equal(["Top"], Named(ties.NeededBy(rows["RpcSs"])));
        Assert.Equal(["Top"], Named(ties.NeededBy(rows["disk"])));
        Assert.Empty(ties.NeededBy(rows["Top"]));
    }

    [Fact]
    public void Only_what_runs_would_stop_with_it_and_what_stands_behind_a_stopped_one_does_not()
    {
        var (ties, rows) = Of(
            Rows.Entry("Base"),
            Needing("Near", "Base"),
            Needing("Far", "Near"),
            Needing("Idle", "Base") with { Status = EntryStatus.Stopped },
            Needing("BehindIdle", "Idle"),
            Rows.Driver("lower") with { DependsOn = OfferedActionTests.Names("Base") });

        Assert.Equal(["Near", "Far"], Named(ties.Along([rows["Base"]])));
        Assert.Equal(["Far"], Named(ties.Along([rows["Base"], rows["Near"]])));
        Assert.Null(ties.InTheWay(rows["Base"]));
    }

    /// <summary>
    /// Whatever needs whatever, circles included, everything that runs and leads to what is stopped is named, once, and nothing
    /// else is. Counted a second time the slow and plain way.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void Nothing_that_would_stop_is_left_unsaid() =>
        OfferedActionTests.Machines.Where(machine => machine.Length > 0).Searched(
            machine =>
            {
                var (ties, rows) = Of(machine);
                var stopped = rows[machine[0].ServiceName];
                HashSet<string> named = [stopped.ServiceName];

                for (var before = 0; before != named.Count;)
                {
                    before = named.Count;
                    named.UnionWith(machine
                        .Where(entry => !entry.IsDriver && entry.Status != EntryStatus.Stopped && entry.DependsOn.Value!.Any(named.Contains))
                        .Select(entry => entry.ServiceName));
                }

                named.Remove(stopped.ServiceName);
                var said = Named(ties.Along([stopped]));

                return said.Length == named.Count && named.SetEquals(said);
            },
            new(2_000));

    [Fact]
    public void The_details_name_a_few_and_lead_to_the_rest()
    {
        var (ties, rows) = Of([Rows.Entry("Base"), .. Many(6)]);
        var tie = PaneTie.NeededBy(rows["Base"], ties);

        // The place of the last names goes to the way to all of them.
        Assert.Equal(4, tie.First.Count);
        Assert.Equal(Texts.Of("gui.pane.showAll", 6), tie.All);
        Assert.Equal(Texts.Of("gui.pane.stops.many", 6), tie.Under);
        Assert.Equal(EntryScope.Services, tie.Scope);
        Assert.Equal(6, Found(tie, rows.Values).Length);

        (ties, rows) = Of([Rows.Entry("Base"), .. Many(5)]);
        tie = PaneTie.NeededBy(rows["Base"], ties);
        Assert.Equal((5, string.Empty), (tie.First.Count, tie.All));
    }

    [Theory]
    [InlineData(1, "gui.pane.stops.one", "gui.pane.needIt.one")]
    [InlineData(2, "gui.pane.stops.many", "gui.pane.needIt.many")]
    public void What_would_stop_with_it_is_said_only_of_what_can_be_stopped(int many, string stops, string needIt)
    {
        ScmEntry[] above = [.. Many(many)];
        var held = Rows.Entry("Base") with { AcceptsStop = Reading<bool>.Present(false) };

        Assert.Equal(Texts.Of(stops, many), Under(Rows.Entry("Base"), above));
        Assert.Equal(Texts.Of(needIt, many), Under(held, above));

        // A stopped service stops nothing more.
        Assert.Empty(Under(Rows.Stopped("Base"), above));
    }

    [Fact]
    public void Those_that_need_it_through_another_one_are_counted_and_said_to_be()
    {
        Assert.Equal(Texts.Of("gui.pane.stops.through", 2), Under(Rows.Entry("Base"), Needing("Near", "Base"), Needing("Far", "Near")));

        var held = Needing("Far", "Near") with { AcceptsStop = Reading<bool>.Present(false) };
        Assert.Equal(Texts.Of("gui.pane.needIt.through", 2), Under(Rows.Entry("Base"), Needing("Near", "Base"), held));
    }

    /// <summary>One that needs it by the name of a group cannot be found by its name, so those are asked for one by one.</summary>
    [Fact]
    public void All_that_need_it_are_found_also_when_they_name_its_group()
    {
        var disk = Rows.Driver("disk") with { LoadOrderGroup = Reading<string>.Present("SCSI") };
        var (ties, rows) = Of(disk, Needing("ByName", "disk"), Needing("ByGroup", "+SCSI"), Rows.Driver("lower") with { DependsOn = OfferedActionTests.Names("disk") });
        var tie = PaneTie.NeededBy(rows["disk"], ties);

        Assert.Equal(["ByName", "ByGroup", "lower"], Found(tie, rows.Values));
        Assert.Equal(EntryScope.Everything, tie.Scope);
    }

    [Fact]
    public void The_count_says_how_many_of_them_run()
    {
        var idle = Rows.Stopped("Idle") with { DependsOn = OfferedActionTests.Names("Base") };

        Assert.Equal(Texts.Of("gui.pane.tie.none"), Count());
        Assert.Equal("1", Count(idle));
        Assert.Equal(Texts.Of("gui.pane.tie.allRun", 2), Count([.. Many(2)]));
        Assert.Equal(Texts.Of("gui.pane.tie.noneRun", 2), Count(idle, idle with { ServiceName = "Other" }));
        Assert.Equal(Texts.Of("gui.pane.tie.someRun", 3, 2), Count([idle, .. Many(2)]));

        static string Count(params ScmEntry[] above)
        {
            var (ties, rows) = Of([Rows.Entry("Base"), .. above]);

            return PaneTie.NeededBy(rows["Base"], ties).Count;
        }
    }

    private static ScmEntry Needing(string name, params string[] needed) => Rows.Entry(name) with { DependsOn = OfferedActionTests.Names(needed) };

    private static IEnumerable<ScmEntry> Many(int count) => Enumerable.Range(1, count).Select(at => Needing("Above" + at, "Base"));

    private static string Under(ScmEntry of, params ScmEntry[] above)
    {
        var (ties, rows) = Of([of, .. above]);

        return PaneTie.NeededBy(rows[of.ServiceName], ties).Under;
    }

    private static (Ties Ties, Dictionary<string, EntryRow> Rows) Of(params ScmEntry[] machine)
    {
        var rows = machine.Select(EntryRow.Of).ToList();

        return (new Ties(rows), rows.ToDictionary(row => row.ServiceName, StringComparer.Ordinal));
    }

    private static string[] Named(IEnumerable<EntryRow> rows) => [.. rows.Select(row => row.ServiceName)];

    private static string[] Found(PaneTie tie, IEnumerable<EntryRow> rows) =>
        [.. QueryParser.Parse(tie.Query).Query!.Filter([.. rows.Select(row => row.Entry)]).Entries.Select(entry => entry.ServiceName)];
}
