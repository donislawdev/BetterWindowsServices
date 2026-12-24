using System.ComponentModel;
using System.Reflection;
using System.Windows;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;
using static Bws.Gui.Tests.PlanFixture;

namespace Bws.Gui.Tests;

/// <summary>
/// The plan sheet tells the screen every answer that moved, and none that did not.
///
/// <b>A binding asks once and then only when it is told to.</b> So an answer that changes in silence is right in the
/// model, right in every test that reads the model, and wrong on the screen - which happened on this sheet three
/// times over while the names to announce were lists written by hand. <see cref="Screen"/> behaves as a binding does:
/// it holds what it read, and reads again only what it hears about.
/// </summary>
public sealed class SheetAnnouncementTests
{
    /// <summary>
    /// Everything that can move the sheet, one after another, and after each of them the screen holds what the sheet
    /// says: a plan, both boxes, a run with its two ways of stopping, a report, a form, and the sheet put away.
    /// </summary>
    [Fact]
    public void After_everything_that_can_move_the_sheet_the_screen_holds_what_it_says()
    {
        var clock = new SteppedClock();
        var panel = new Planned { Elevated = true, Clock = clock };
        var form = new Form();
        var sheet = new Screen(panel);
        var run = new Screen(panel.Underway);

        (string What, Action Step)[] steps =
        [
            ("an ordinary plan", () => panel.Show(Stopping("Spooler"), "Print Spooler")),
            ("seconds that do not read", () => panel.WaitingText = "abc"),
            ("seconds that read", () => panel.WaitingText = "30"),
            ("a plan that asks for a name", () => panel.Show(Stopping("RpcSs", critical: true), because: new SheetReason("It stopped answering."))),
            ("the wrong name", () => panel.Typed = "Rpc"),
            ("the right name", () => panel.Typed = "RpcSs"),
            ("a run begins", panel.Starting),
            ("a step is announced", () => panel.Underway.Announce(panel.Plan!.Steps.First(), 1)),
            ("the run is asked to stop", () => panel.Underway.Interrupt(closing: false)),
            ("the second way of stopping is offered", () => { clock.Advance(TimeSpan.FromSeconds(5)); panel.Underway.Tick(); }),
            ("the run is abandoned", () => panel.Underway.Abandon()),
            ("the run ends with a refusal", () => panel.Finished(Ran(panel, refusing: "RpcSs"))),
            ("the sheet is put away", () => panel.Hide()),
            ("a form is opened", () => panel.Ask(form, new BulkAction(ActionKind.SetRecovery, ["Spooler"]), "Print Spooler")),
            ("something in the form does not read", () => form.Broken = true),
            ("the form asks for a plan", () => { form.Broken = false; panel.Show(Stopping("Spooler", kind: ActionKind.SetRecovery), "Print Spooler", form: form); }),
            ("the form moves on", () => panel.Question!.Outdated = true),
            ("the plan catches up", () => panel.Show(Stopping("Spooler", kind: ActionKind.SetRecovery), "Print Spooler", form: form)),
            ("the form holds the plan back", () => form.Missing = "Type the password first."),
            ("the form lets it go", () => form.Missing = null),
            ("a run begins under the form", panel.Starting),
            ("it stops with nobody knowing how", panel.NoLongerRunning)
        ];

        foreach (var (what, step) in steps)
        {
            step();

            Assert.True(sheet.Stale().Count == 0, $"after \"{what}\" the screen still shows the old {string.Join(", ", sheet.Stale())}");
            Assert.True(run.Stale().Count == 0, $"after \"{what}\" the screen still shows the old {string.Join(", ", run.Stale())} of the run");
        }
    }

    /// <summary>
    /// <b>Only what moved.</b> Hearing about a list makes the screen build its lines again, which over a large plan
    /// is what a person waits for - so a key in a box and the start of a run leave the steps and the commands alone.
    /// </summary>
    [Fact]
    public void Nothing_is_announced_that_did_not_move()
    {
        var panel = new Planned { Elevated = true };

        panel.Show(Stopping("RpcSs", critical: true));

        var sheet = new Screen(panel);

        panel.Typed = "R";
        Assert.Equal([nameof(Planned.Typed)], sheet.Heard);

        sheet.Heard.Clear();
        panel.Typed = "RpcSs";
        Assert.Equal(
            [nameof(Planned.CanCarryOut), nameof(Planned.CarryOutTip), nameof(Planned.Confirmed), nameof(Planned.Typed)],
            sheet.Heard.Order(StringComparer.Ordinal));

        sheet.Heard.Clear();
        panel.Starting();
        Assert.Contains(nameof(Planned.Busy), sheet.Heard);
        Assert.DoesNotContain(nameof(Planned.Steps), sheet.Heard);
        Assert.DoesNotContain(nameof(Planned.CommandBlock), sheet.Heard);
        Assert.DoesNotContain(nameof(Planned.Heading), sheet.Heard);
    }

    /// <summary>
    /// An answer that throws reaches whoever changed the model, and takes no other answer with it. It is named every
    /// time until it can be given, so the screen is told when it can.
    /// </summary>
    [Fact]
    public void An_answer_that_throws_costs_the_screen_that_answer_and_no_other()
    {
        var model = new Refusing { Throws = true };
        var answers = new Answers(model);
        var named = new List<string>();

        Assert.Throws<InvalidOperationException>(() => answers.Tell(named.Add));
        Assert.Equal([nameof(Refusing.First), nameof(Refusing.Second)], named.Order(StringComparer.Ordinal));

        named.Clear();
        Assert.Throws<InvalidOperationException>(() => answers.Tell(named.Add));
        Assert.Equal([nameof(Refusing.Second)], named);

        named.Clear();
        model.Throws = false;
        answers.Tell(named.Add);
        Assert.Equal([nameof(Refusing.Second)], named);

        named.Clear();
        answers.Tell(named.Add);
        Assert.Empty(named);
    }

    /// <summary>
    /// A run whose report has one sentence that cannot be written still reports: the sheet is a record with a button
    /// that closes it, the failure reaches the window's own net, and nothing says that the run did nothing. The list is
    /// read again too, because the services changed whether or not it could be put into words.
    /// </summary>
    [Fact]
    public async Task A_report_with_a_sentence_that_cannot_be_written_is_still_a_report()
    {
        var panel = new Planned { Elevated = true };
        var machine = new LiveMachine(Rows.Entry("Spooler", "Print Spooler"), Rows.Entry("W32Time", "Windows Time"));

        // A run of the plan on the sheet, except that it says it set a start type and names none, which no builder
        // makes. The sentence about how it went throws the kind of exception a run refused before it began does.
        var window = await LookingAt(machine, panel, (plan, _, _, _, _) => Task.FromResult(Ran(panel) with
        {
            Plan = plan with { Action = new BulkAction(ActionKind.SetStartType, ["Spooler", "W32Time"]) }
        }));

        Assert.True(await WpfHost.On(() => window.Plans.Preview(ActionKind.Stop)));

        var before = machine.FullReads;
        await Assert.ThrowsAsync<InvalidOperationException>(() => WpfHost.On(() => window.CarryOut()));
        WpfHost.Settled();

        Assert.Equal(before + 1, machine.FullReads);

        // Read off the window: the button that asks is gone, and the one that closes a report stands in its place.
        Assert.Equal(Visibility.Visible, WpfHost.On(() => window.PlanPanel.Done.Visibility));
        Assert.NotEqual(Visibility.Visible, WpfHost.On(() => window.PlanPanel.CarryOut.Visibility));

        // And both entries that were stopped are still in it, with the way back.
        Assert.Equal(2, panel.WayBackBlock.Lines.Count);
        Assert.False(panel.Busy);

        WpfHost.On(window.Close);
    }

    /// <summary>The proof that the first test can fail: a model that keeps quiet about one of its two answers.</summary>
    [Fact]
    public void A_model_that_forgets_to_say_something_is_caught()
    {
        var model = new Forgetful();
        var screen = new Screen(model);

        model.Count = 2;

        Assert.Equal([nameof(Forgetful.Twice)], screen.Stale());
    }

    // -- fixtures --------------------------------------------------------------------------

    /// <summary>
    /// What a screen bound to a model holds: every public answer as it was when it was last read, read again only
    /// when the model says so - and what the box of seconds says is wrong with it, which has an event of its own.
    /// </summary>
    private sealed class Screen
    {
        private readonly INotifyPropertyChanged _model;
        private readonly Dictionary<string, object?> _held = [];
        private string _wrong;

        internal Screen(INotifyPropertyChanged model)
        {
            _model = model;

            foreach (var answer in Answers())
            {
                _held[answer.Name] = answer.GetValue(model);
            }

            _wrong = Wrong();

            model.PropertyChanged += (_, changed) =>
            {
                Heard.Add(changed.PropertyName!);
                _held[changed.PropertyName!] = Answers().Single(answer => answer.Name == changed.PropertyName).GetValue(_model);
            };

            if (model is INotifyDataErrorInfo checkedModel)
            {
                checkedModel.ErrorsChanged += (_, _) => _wrong = Wrong();
            }
        }

        /// <summary>Every name the model said, in the order it said them.</summary>
        internal List<string> Heard { get; } = [];

        /// <summary>The answers the screen holds that the model no longer gives.</summary>
        internal IReadOnlyList<string> Stale() =>
        [
            .. Answers().Where(answer => !Equals(answer.GetValue(_model), _held[answer.Name])).Select(answer => answer.Name),
            .. Wrong() == _wrong ? Array.Empty<string>() : ["what is wrong with the box of seconds"]
        ];

        private IEnumerable<PropertyInfo> Answers() =>
            _model.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);

        private string Wrong() => _model is INotifyDataErrorInfo info
            ? string.Join("|", info.GetErrors(nameof(Planned.WaitingText)).Cast<string>())
            : string.Empty;
    }

    private sealed class Forgetful : Observable
    {
        private int _count;

        public int Count
        {
            get => _count;
            set => Set(ref _count, value);
        }

        public int Twice => _count * 2;
    }

    private sealed class Refusing
    {
        internal bool Throws { get; set; }

        public int First => 1;

        public int Second => Throws ? throw new InvalidOperationException("asked too early") : 2;
    }

    /// <summary>A form with nothing in it but the two things the sheet asks a form about.</summary>
    private sealed class Form : SheetForm
    {
        private bool _broken;
        private string? _missing;

        internal bool Broken
        {
            get => _broken;
            set => Set(ref _broken, value);
        }

        internal string? Missing
        {
            get => _missing;
            set => Set(ref _missing, value);
        }

        public override bool HasProblem => Broken;

        internal override BulkAction? Asks(BulkAction asking) => null;

        internal override string? Withholds(BulkPlan? plan) => Missing;
    }

    private static BulkPlan Stopping(string name, bool critical = false, ActionKind kind = ActionKind.Stop) => new()
    {
        Action = new BulkAction(kind, [name]),
        Plans =
        [
            new OperationPlan
            {
                Action = new ServiceAction(kind, name),
                Steps = [new PlanStep(name, name, StepOperation.Stop, StepReason.Requested)],
                Warnings = critical ? [new PlanWarning(PlanWarningKind.CriticalService, name, [name])] : [],
                Problems = []
            }
        ],
        Problems = []
    };
}
