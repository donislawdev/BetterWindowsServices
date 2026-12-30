using Bws.Core;

namespace Bws.Gui.Tests;

/// <summary>What the details say of one service, and of several picked together.</summary>
public sealed class PaneTests
{
    private static readonly string None = Texts.Of("gui.pane.none");

    [Fact]
    public void One_service_says_its_settings_and_what_changes_each_of_them()
    {
        var (pane, _) = Shown([Rows.Entry("Spooler", "Print Spooler")], "Spooler");
        var one = pane.One;

        Assert.Equal((PaneShows.One, "Print Spooler", "Spooler"), (pane.Shows, one.Name, one.ServiceName));
        Assert.Equal("Spooler description", one.About);
        Assert.Equal(["actionStartType", "actionAccount", "actionRecovery", null, null], one.Facts.Select(fact => fact.Action?.Id));

        // Nothing is left empty beside its word, and a number to paste somewhere has a button that copies it.
        Assert.Equal(None, one.Facts[2].Value);
        Assert.Equal("1234", one.Facts[3].Copies);
        Assert.All(one.Facts, fact => Assert.NotEmpty(fact.Value));
        Assert.Equal(Texts.Of("gui.pane.change") + ": " + one.Facts[0].Label, one.Facts[0].Spoken);
        Assert.Empty(one.Facts[4].Spoken);
    }

    [Fact]
    public void A_driver_has_nothing_to_change_and_says_that_it_is_only_shown()
    {
        var driver = Rows.Driver("disk") with { Description = Reading<string>.Absent(), ProcessId = Reading<int>.Absent() };
        var one = Shown([driver], "disk").Pane.One;

        Assert.All(one.Facts, fact => Assert.Null(fact.Action));
        Assert.Equal(Texts.Of("gui.action.onlyDrivers"), one.Notice);
        Assert.Equal(Texts.Of("gui.pane.about.none"), one.About);
    }

    /// <summary>A process number and memory belong to something that runs, and no line stays behind for them when it does not.</summary>
    [Fact]
    public void A_stopped_service_has_no_line_for_a_process()
    {
        var one = Shown([Rows.Stopped("Fax")], "Fax").Pane.One;

        Assert.DoesNotContain(one.Facts, fact => fact.Label == Texts.Of("gui.pane.processId"));
        Assert.Equal(3, one.Facts.Count);
    }

    /// <summary>The rest of the values is asked for, and leaves out what the panel says above it. Empty sections stay away.</summary>
    [Fact]
    public void The_other_values_do_not_repeat_what_stands_above_them()
    {
        var one = Shown([Rows.Entry("Spooler")], "Spooler").Pane.One;
        Assert.Empty(one.Values);

        one.EveryValue = true;

        // The account is there once more, in the spelling Windows holds, which is not the one above.
        var values = one.Values.SelectMany(section => section.Lines).Select(line => (line.Label, line.Value)).ToList();
        Assert.Contains((Texts.Of("gui.column.account"), "Local System (LocalSystem)"), values);
        Assert.DoesNotContain(values, value => one.Facts.Any(fact => (fact.Label, fact.Value) == value));
        Assert.All(one.Values, section => Assert.True(section.Lines.Count > 0 || section.Note.Length > 0));

        one.EveryValue = false;
        Assert.Empty(one.Values);
    }

    /// <summary>A list that is read again says the same of a service that did not change, and then nothing in the panel is drawn anew.</summary>
    [Fact]
    public void The_same_said_again_changes_nothing()
    {
        ScmEntry[] machine = [Rows.Entry("Base"), Rows.Entry("Top") with { DependsOn = OfferedActionTests.Names("Base") }];
        var (pane, picked) = Shown(machine, "Base");
        var said = new List<string?>();
        pane.One.PropertyChanged += (_, changed) => said.Add(changed.PropertyName);
        pane.PropertyChanged += (_, changed) => said.Add(changed.PropertyName);
        pane.One.EveryValue = true;
        said.Clear();
        pane.One.Facts.CollectionChanged += (_, _) => said.Add(nameof(PaneOne.Facts));
        pane.One.Values.CollectionChanged += (_, _) => said.Add(nameof(PaneOne.Values));

        pane.Show(picked);
        pane.Show(new PickedServices(picked.Rows, new Ties(picked.Ties.NeededBy(picked.Rows[0]).Concat(picked.Rows).ToList())));

        Assert.Empty(said);
    }

    [Theory]
    [InlineData(EntryStatus.Running, StateLook.Running, "")]
    [InlineData(EntryStatus.Paused, StateLook.Quiet, "gui.pane.state.paused")]
    [InlineData(EntryStatus.StopPending, StateLook.Moving, "")]
    [InlineData(EntryStatus.Stopped, StateLook.Attention, "gui.pane.state.shouldRun")]
    public void The_state_says_what_it_means(EntryStatus status, StateLook look, string more)
    {
        var entry = Rows.Entry("A") with { Status = status };
        var state = Shown([entry], "A").Pane.One.State;

        Assert.Equal((look, more.Length == 0 ? string.Empty : Texts.Of(more)), (state.Look, state.More));
        Assert.NotEmpty(state.Word);
    }

    [Fact]
    public void A_stopped_service_says_what_would_start_it()
    {
        var stopped = Rows.Stopped("A");
        var manual = stopped with { StartType = Reading<StartType>.Present(StartType.Manual) };
        var disabled = stopped with { StartType = Reading<StartType>.Present(StartType.Disabled) };
        var held = Rows.Entry("A") with { AcceptsStop = Reading<bool>.Present(false) };
        var lives = Rows.Entry("A") with { StartType = Reading<StartType>.Present(StartType.Disabled) };

        Assert.Equal(Texts.Of("gui.pane.state.manual"), More(manual));
        Assert.Equal(Texts.Of("gui.pane.state.trigger"), More(manual with { Triggers = Trigger(TriggerAction.Start) }));

        // One that only stops it starts nothing.
        Assert.Equal(Texts.Of("gui.pane.state.manual"), More(manual with { Triggers = Trigger(TriggerAction.Stop) }));
        Assert.Equal(Texts.Of("gui.pane.state.disabled"), More(disabled));
        Assert.Equal(Texts.Of("gui.pane.state.template"), More(Rows.Template("A")));
        Assert.Equal(Texts.Of("gui.action.stop.refused.one"), More(held));
        Assert.Equal(Texts.Of("gui.pane.state.runsDisabled"), More(lives));

        static string More(ScmEntry entry) => Shown([entry], "A").Pane.One.State.More;

        static Reading<IReadOnlyList<ServiceTrigger>> Trigger(TriggerAction action) =>
            Reading<IReadOnlyList<ServiceTrigger>>.Present([new ServiceTrigger(TriggerKind.Unknown, action)]);
    }

    [Fact]
    public void Several_say_what_they_have_in_common_and_how_many_can_be_stopped()
    {
        ScmEntry[] machine =
        [
            Rows.Entry("A"),
            Rows.Entry("B") with { AcceptsStop = Reading<bool>.Present(false) },
            Rows.Stopped("C") with { StartType = Reading<StartType>.Present(StartType.Manual) },
            Rows.Entry("D") with { Status = EntryStatus.StartPending },
        ];
        var pane = Shown(machine, "A", "B", "C", "D").Pane;
        var several = pane.Several;

        Assert.Equal(PaneShows.Several, pane.Shows);
        Assert.Equal(Texts.Of("gui.pane.several.services", 4), several.Heading);
        Assert.Equal(Texts.Of("gui.pane.several.moving", 2, 1, 1), several.States);
        Assert.Equal(Texts.Of("gui.pane.mayStop.some", 1), several.Facts[0].Value);
        Assert.Contains("(3)", several.Facts[1].Value, StringComparison.Ordinal);

        // The one account they share is said once, without a count.
        Assert.DoesNotContain("(", several.Facts[2].Value, StringComparison.Ordinal);

        // Those that run come first.
        Assert.Equal(["A", "B"], several.Names.Take(2).Select(one => one.ServiceName));
        Assert.Empty(several.More);
    }

    /// <summary>The query behind "Show only these" finds exactly those, and is not offered when there are too many to write down.</summary>
    [Fact]
    public void The_query_of_several_finds_exactly_them()
    {
        var machine = Enumerable.Range(0, 150).Select(at => Rows.Entry($"svc{at}")).ToArray();
        var picked = Shown(machine, "svc1", "svc10", "svc100").Pane.Several;
        var read = Core.Querying.QueryParser.Parse(picked.Query);

        Assert.True(read.IsValid);
        Assert.Equal(["svc1", "svc10", "svc100"], read.Query!.Filter(machine).Entries.Select(entry => entry.ServiceName));

        var many = Shown(machine, [.. machine.Take(101).Select(entry => entry.ServiceName)]).Pane.Several;
        Assert.Empty(many.Query);
        Assert.Equal(16, many.Names.Count);
        Assert.Equal(Texts.Of("gui.pane.several.more", 85), many.More);
    }

    [Fact]
    public void Drivers_picked_together_are_called_drivers_and_a_mix_is_called_both()
    {
        ScmEntry[] machine = [Rows.Driver("disk"), Rows.Driver("volmgr"), Rows.Entry("A")];

        Assert.Equal(Texts.Of("gui.pane.several.drivers", 2), Shown(machine, "disk", "volmgr").Pane.Several.Heading);
        Assert.Equal(Texts.Of("gui.pane.several.both", 2), Shown(machine, "disk", "A").Pane.Several.Heading);

        // A driver runs under no account, so there is no line to say it on.
        Assert.Single(Shown(machine, "disk", "volmgr").Pane.Several.Facts);
    }

    [Fact]
    public void Nothing_picked_empties_the_panel()
    {
        var (pane, _) = Shown([Rows.Entry("A"), Rows.Entry("B")], "A", "B");

        pane.Show(PickedServices.None);
        Assert.Equal((PaneShows.Nothing, PaneSeveral.None), (pane.Shows, pane.Several));

        pane.Leave();
        Assert.Null(pane.One.Row);
    }

    private static (Pane Pane, PickedServices Picked) Shown(IReadOnlyList<ScmEntry> machine, params string[] names)
    {
        var (pane, picked) = (new Pane(new Chosen()), OfferedActionTests.Picked(machine, names));
        pane.Show(picked);

        return (pane, picked);
    }
}
