using Bws.Core;
using Bws.Core.Planning;
using CsCheck;

namespace Bws.Gui.Tests;

/// <summary>
/// What can be done with the rows somebody picked, and the reason beside everything that cannot. A button that is grey without
/// a reason leaves a person guessing, so every refusal has to say one.
/// </summary>
public sealed class OfferedActionTests
{
    private static readonly ScmEntry Held = Rows.Entry("KeyIso") with { AcceptsStop = Reading<bool>.Present(false) };

    private static readonly ScmEntry Paused = Rows.Entry("Paused") with { Status = EntryStatus.Paused };

    private static IEnumerable<OfferedAction> Every => OfferedActions.Main.Concat(OfferedActions.More.SelectMany(group => group));

    [Fact]
    public void A_running_service_is_offered_everything_but_a_start_a_pause_and_a_resume()
    {
        var picked = Picked([Rows.Entry("Spooler")], "Spooler");

        Assert.Equal(["actionStart", "actionPause", "actionResume"], Refused(picked));
        Assert.Equal(Texts.Of("gui.action.start.running.one"), WhyNot.Of(OfferedActions.Start, picked));
        Assert.Equal(Texts.Of("gui.action.pause.notAccepted.one"), WhyNot.Of(OfferedActions.Pause, picked));
        Assert.Equal(Texts.Of("gui.action.resume.notPaused"), WhyNot.Of(OfferedActions.Resume, picked));
    }

    [Fact]
    public void A_stopped_service_is_offered_a_start_and_no_restart()
    {
        var picked = Picked([Rows.Stopped("Fax")], "Fax");

        Assert.Equal((true, OfferedActions.Start.Hint), OfferedActions.Offer(OfferedActions.Start, picked, rights: true));
        Assert.Equal((false, Texts.Of("gui.action.stop.stopped.one")), OfferedActions.Offer(OfferedActions.Stop, picked, rights: true));
        Assert.Equal((false, Texts.Of("gui.action.restart.stopped.one")), OfferedActions.Offer(OfferedActions.Restart, picked, rights: true));
    }

    /// <summary>A start does not wake a paused service, and the sentence says where the way out is.</summary>
    [Fact]
    public void A_paused_service_is_sent_to_resume()
    {
        var picked = Picked([Paused], "Paused");

        Assert.Equal(Texts.Of("gui.action.start.paused"), WhyNot.Of(OfferedActions.Start, picked));
        Assert.Empty(WhyNot.Of(OfferedActions.Resume, picked));
    }

    [Fact]
    public void A_service_windows_does_not_let_stop_says_whose_fault_it_is()
    {
        ScmEntry[] machine = [Held, Rows.Entry("Spooler"), Rows.Entry("Base"), Rows.Entry("Top") with { AcceptsStop = Reading<bool>.Present(false), DependsOn = Names("Base") }];

        var own = Picked(machine, "KeyIso");
        Assert.Equal(Texts.Of("gui.action.stop.refused.one"), WhyNot.Of(OfferedActions.Stop, own));
        Assert.Equal(Texts.Of("gui.action.stop.refused.one"), WhyNot.Of(OfferedActions.Restart, own));

        var through = Picked(machine, "Base");
        Assert.Equal(Texts.Of("gui.action.stop.refused.through", "Top display name"), WhyNot.Of(OfferedActions.Stop, through));

        // Of several, those that can be stopped are, and the hint counts the others.
        var some = Picked(machine, "KeyIso", "Spooler");
        var (may, tip) = OfferedActions.Offer(OfferedActions.Stop, some, rights: true);
        Assert.True(may);
        Assert.Contains(Texts.Of("gui.action.stop.some", 1, 2), tip, StringComparison.Ordinal);

        Assert.Equal(Texts.Of("gui.action.stop.refused.many"), WhyNot.Of(OfferedActions.Stop, Picked(machine, "KeyIso", "Base")));
    }

    [Fact]
    public void Without_rights_the_plan_is_offered_and_the_hint_says_what_is_missing()
    {
        var picked = Picked([Rows.Entry("Spooler")], "Spooler");
        var needs = Texts.Of("gui.action.needsRights");

        Assert.EndsWith(needs, OfferedActions.Offer(OfferedActions.Stop, picked, rights: false).Tip, StringComparison.Ordinal);
        Assert.DoesNotContain(needs, OfferedActions.Offer(OfferedActions.Stop, picked, rights: true).Tip, StringComparison.Ordinal);

        // Tags and a note are files of this program and are said in their own form.
        Assert.DoesNotContain(needs, OfferedActions.Offer(OfferedActions.Notes, picked, rights: false).Tip, StringComparison.Ordinal);
    }

    [Fact]
    public void Drivers_are_only_shown_and_one_of_them_can_still_carry_a_note()
    {
        var one = Picked([Rows.Driver("disk")], "disk");

        Assert.All(Every.Where(action => action != OfferedActions.Notes), action => Assert.Equal(Texts.Of("gui.action.onlyDrivers"), WhyNot.Of(action, one)));
        Assert.Empty(WhyNot.Of(OfferedActions.Notes, one));
        Assert.True(OfferedActions.OfferMore(one).May);

        var two = Picked([Rows.Driver("disk"), Rows.Driver("volmgr")], "disk", "volmgr");
        Assert.Equal((false, Texts.Of("gui.action.onlyDrivers")), OfferedActions.OfferMore(two));
    }

    [Fact]
    public void What_takes_one_service_at_a_time_says_so()
    {
        var two = Picked([Rows.Entry("A"), Rows.Entry("B")], "A", "B");

        Assert.Equal(Texts.Of("gui.action.force.onlyOne"), WhyNot.Of(OfferedActions.ForceStop, two));
        Assert.Equal(Texts.Of("gui.action.account.onlyOne"), WhyNot.Of(OfferedActions.Account, two));
        Assert.Equal(Texts.Of("gui.notes.onlyOne"), WhyNot.Of(OfferedActions.Notes, two));
    }

    [Theory]
    [InlineData(StartType.Automatic, false, StartSetting.Automatic)]
    [InlineData(StartType.Automatic, true, StartSetting.AutomaticDelayed)]
    [InlineData(StartType.Manual, false, StartSetting.Manual)]
    [InlineData(StartType.Disabled, false, StartSetting.Disabled)]
    [InlineData(StartType.Boot, false, null)]
    public void The_menu_marks_the_startup_type_that_is_set(StartType type, bool delayed, StartSetting? setting)
    {
        var entry = Rows.Entry("A") with { StartType = Reading<StartType>.Present(type), DelayedAuto = Reading<bool>.Present(delayed) };

        Assert.Equal(setting, Picked([entry], "A").Setting);
    }

    [Fact]
    public void Services_that_are_set_differently_have_no_mark_and_a_driver_among_them_does_not_count()
    {
        var manual = Rows.Entry("B") with { StartType = Reading<StartType>.Present(StartType.Manual) };

        Assert.Null(Picked([Rows.Entry("A"), manual], "A", "B").Setting);
        Assert.Equal(StartSetting.Manual, Picked([manual, Rows.Driver("disk")], "B", "disk").Setting);
        Assert.Null(Picked([Rows.Entry("A") with { StartType = Reading<StartType>.Denied(5, "access is denied") }], "A").Setting);
        Assert.Null(PickedServices.None.Setting);
    }

    /// <summary>Whatever is picked, everything that is not offered says why, and everything that is says what it does.</summary>
    [Fact]
    [Trait("search", "weekly")]
    public void Nothing_is_ever_grey_without_a_reason() =>
        Machines.Searched(
            machine =>
            {
                var picked = Picked(machine, [.. machine.Where((_, at) => at % 2 == 0).Select(entry => entry.ServiceName)]);

                return Every.All(action =>
                    {
                        var (may, tip) = OfferedActions.Offer(action, picked, rights: false);

                        return tip.Length > 0 && !tip.Contains("gui.", StringComparison.Ordinal) && may == (WhyNot.Of(action, picked).Length == 0);
                    })
                    && picked.MayStop <= picked.Running
                    && OfferedActions.OfferMore(picked).Tip.Length > 0;
            },
            new(2_000));

    /// <summary>Services that need each other in every way, circles included, some of them drivers, some refusing a stop.</summary>
    internal static Gen<ScmEntry[]> Machines { get; } =
        Gen.Select(Gen.Enum<EntryStatus>(), Gen.Bool, Gen.Int[0, 4], Gen.Int[0, 7].Array[0, 3]).Array[0, 8].Select(all =>
            all.Select((one, at) => Rows.Entry($"s{at}") with
            {
                Status = one.Item1,
                AcceptsStop = Reading<bool>.Present(one.Item2),
                EntryType = one.Item3 == 0 ? EntryType.KernelDriver : EntryType.OwnProcess,
                DependsOn = Names([.. one.Item4.Select(needed => $"s{needed}")])
            }).ToArray());

    internal static Reading<IReadOnlyList<string>> Names(params string[] names) => Reading<IReadOnlyList<string>>.Present(names);

    internal static PickedServices Picked(IReadOnlyList<ScmEntry> machine, params string[] names)
    {
        var rows = machine.Select(EntryRow.Of).ToList();

        return new([.. rows.Where(row => names.Contains(row.ServiceName, StringComparer.Ordinal))], new Ties(rows));
    }

    private static IEnumerable<string> Refused(PickedServices picked) =>
        Every.Where(action => !OfferedActions.Offer(action, picked, rights: true).May).Select(action => action.Id);
}
