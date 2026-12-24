using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>One line of a plan, as the panel shows it.</summary>
/// <remarks>
/// Public because WPF cannot see an internal type from outside this assembly, which costs a blank
/// panel with nothing in the build to say so - the same reason <see cref="DetailLine"/> is public.
/// </remarks>
public sealed class PlanLine
{
    internal PlanLine(NamedSentence sentence, bool asked)
    {
        Sentence = sentence;
        Asked = asked;
    }

    /// <summary>The line cut where the entry's name stands, which is what the panel draws.</summary>
    public NamedSentence Sentence { get; }

    /// <summary>The whole line, as a test, a copy or a screen reader takes it.</summary>
    public string Text => Sentence.Text;

    /// <summary>
    /// Whether somebody asked for this entry, as opposed to it coming along.
    ///
    /// <b>A property rather than a difference in the sentence, because the panel marks it and a
    /// reader scans for it.</b> `C2` says the plan has to warn that stopping three drags in seven,
    /// and the seven have to be findable at a glance rather than by reading every line.
    /// </summary>
    public bool Asked { get; }
}

/// <summary>
/// What an operation over the selection would do, and the window's promise that it has not done it.
///
/// <b>THE WINDOW'S DRY RUN, AND SINCE 2026-08-19 THE REPORT THAT FOLLOWS IT.</b> `ADR-11` says a
/// plan can be shown, turned into a command, reversed or carried out, and those are one object seen
/// from four sides rather than four features. All four now reach a window: the steps in the order
/// they would happen, the command line that would ask for the same thing, what came of carrying it
/// out, and what it would take to put the machine back.
///
/// <b>IT STILL CARRIES NOTHING OUT ITSELF, and the sentence above changed on the day that stopped
/// being the whole story rather than before or after it.</b> The window owns the run - it holds the
/// token that stops one and it is on the short list of files allowed to build a writer at all. What
/// this class owns is the three states a person sees: nothing done, doing it, done. The menu items
/// that open it are still worded as questions, because they still only open a plan.
///
/// <b>Nothing here decides what would happen.</b> Cascade, order, warnings and refusals are all
/// worked out in the core, where they are testable without a machine to break. What this adds is
/// words, and the core deliberately carries none: a warning holds a kind and the facts, because the
/// same warning reads differently in a window and in a terminal.
///
/// <b><see cref="Checked"/> rather than <see cref="Observable"/> since 2026-09-15</b>, because the
/// box of seconds can be wrong and the binding on it listens for that in the framework's own words -
/// what it says is in Planned.Waiting.cs.
/// </summary>
public sealed partial class Planned : Checked
{
    private BulkPlan? _plan;
    private BulkRun? _run;

    /// <summary>What the screen was last told - see <see cref="Announce"/>.</summary>
    private readonly Answers _answers;

    /// <summary>
    /// What a person calls the one entry this plan is about, handed over by whoever is looking at
    /// rows. Empty whenever nobody knew one, which the title and <see cref="Subtitle"/> both read.
    /// </summary>
    private string _shownAs = string.Empty;

    public Planned() => _answers = new Answers(this);

    /// <summary>Whether the panel is on screen: while there is a plan on it, or a form that will ask for one.</summary>
    public bool Showing => _plan is not null || _question is not null;

    /// <summary>
    /// The plan on screen, for whoever carries it out.
    ///
    /// <b>Handed out rather than acted on here, and that is the seam that keeps this class
    /// testable.</b> Carrying a plan out means building something able to change a machine, so a
    /// view model that did it would be a view model no test could call. What this class owns is
    /// what the panel SAYS about a run - which is checkable at a desk, and is the half that gets
    /// a person's decision wrong when it is wrong.
    /// </summary>
    internal BulkPlan? Plan => _plan;

    /// <summary>
    /// Whether there is something to carry out and nothing in the way of carrying it.
    ///
    /// <b>A plan already carried out gives false, and that is the one clause worth arguing for.</b>
    /// The panel keeps showing the steps after a run so somebody can read what happened against what
    /// was going to - so the button has to go quiet, or a second press would ask the machine to do
    /// it all again while the screen still reads like a preview.
    ///
    /// <b>AND ELEVATION, ADDED 2026-08-19 BECAUSE IT WAS MISSING AND A SCREENSHOT SHOWED IT.</b> The
    /// owner's decision of 2026-08-18 was that the window refuses and says how to run it, with such
    /// actions marked BEFORE anybody clicks. The first look at this panel was on a session without
    /// administrator rights, and the button was live with nothing to say so - which is the decision
    /// broken in the direction that costs the most: a press, a column of refusals from the manager,
    /// and a person left working out why.
    /// </summary>
    /// <b>AND THE NAME TYPED BACK, SINCE 2026-09-07, WHICH IS THE HEAVIEST CONFIRMATION THIS
    /// PROJECT HAS.</b> `docs/11` 9.2 point 2 puts the weight of an ask on the size of what it
    /// does, and <see cref="NeedsTyping"/> is where that scale is decided. It is last in the chain
    /// on purpose: every other clause is about whether this CAN be done, and this one is about
    /// whether somebody has said they mean it.
    ///
    /// <b>AND THE BOX OF SECONDS, SINCE 2026-09-15, BEFORE THE NAME AND AFTER EVERYTHING ELSE.</b>
    /// A run is given the number in that box at the press, so a box reading "abc" and a live button
    /// would be the screen and the machine disagreeing - `docs/11` calls that the worst bug this
    /// product can have. It sits before the typed name because it is a "can this be done" clause,
    /// and after the plan because a plan with nothing to run has no box on it.
    public bool CanCarryOut =>
        Showing && Elevated && !Busy && _run is null && _plan is { IsRunnable: true, ChangesNothing: false }
        && !HasWaitingProblem && Confirmed && _because is not { JustArrived: true } && _question is not { Outdated: true } && _question?.Form.Withholds(_plan) is null;

    /// <summary>
    /// Whether this session can change anything at all.
    ///
    /// <b>Its own property rather than a reach into <see cref="Says"/>, and settable for the reason
    /// that one gives: a working session cannot produce the other answer on demand.</b> Asked
    /// through the identifier S-1-5-32-544 rather than by the name of a group, which is rule 3 of
    /// the project's untouchable rules - on a localised Windows the group is not called
    /// Administrators.
    /// </summary>
    internal bool Elevated { get; init; } = Session.IsElevated();

    /// <summary>
    /// Why this cannot be carried out here, said before anybody presses anything.
    ///
    /// Empty when there is nothing in the way, rather than a reassuring sentence - a line saying
    /// everything is fine is a line somebody has to read to learn nothing.
    ///
    /// <b>AND EMPTY WHEN THERE IS NOTHING TO CARRY OUT, since 2026-09-23 - UX-GUI-003.</b> It asked
    /// about the session alone, so a plan made only of refusals said in red that a restart as
    /// administrator would carry it out. It would have carried out nothing, and the refusals above
    /// already say why - two reasons for one grey button, the louder of them false. So this sentence
    /// is now only ever about rights standing between somebody and a plan that could run, which is
    /// what lets the way out stand beside it in the footer.
    /// </summary>
    public string Blocked => Showing && !Elevated && _plan is { IsRunnable: true, ChangesNothing: false }
        ? Texts.Of("gui.plan.blocked.notElevated")
        : string.Empty;

    /// <summary>
    /// What the button says about itself when somebody rests on it: what it would do, or the first
    /// thing standing in the way of it doing anything.
    ///
    /// <b>Four reasons rather than one, and the panel used to name only the first.</b>
    /// <see cref="CanCarryOut"/> goes false without elevation, while a run is under way, once a run
    /// has finished, and when the plan has no step that could be taken - and the line in the panel
    /// speaks about elevation alone. So three of the four ways this button greys out said nothing
    /// at all, which is a control refusing without a reason.
    ///
    /// <b>The order below is the order in <see cref="CanCarryOut"/>, on purpose.</b> More than one
    /// can be true at once, and naming a later one while an earlier one also holds would send
    /// somebody to fix the wrong thing. First in the chain, first on screen.
    ///
    /// <b>ONE EXCEPTION SINCE 2026-09-23, and it is that argument applied rather than broken:</b>
    /// nothing to run is named before the session's rights. A plan made only of refusals stays grey
    /// with any rights at all, so "restart as admin" in front of it sent somebody to fix a thing
    /// that fixes nothing - UX-GUI-003. A run under way or finished always has something to run, so
    /// moving this clause forward changes no other answer.
    ///
    /// <b>It reaches the disabled button only because the markup asks it to.</b> WPF stops serving
    /// tooltips for a disabled control unless <c>ToolTipService.ShowOnDisabled</c> says otherwise,
    /// so a reason written here without that attribute is a sentence nobody can ever read.
    /// </summary>
    public string CarryOutTip =>
        !Showing ? Texts.Of("gui.plan.carryOut.hint")

        // A form that has not asked anything yet has no plan - the form is what to use.
        : _plan is null && _question is { Form.HasProblem: true } ? Texts.Of("gui.plan.blocked.formFix")
        : _plan is null && _question is not null ? Texts.Of("gui.plan.blocked.form")
        : _plan is not { IsRunnable: true } ? Texts.Of("gui.plan.blocked.nothingToRun")

        // Before the rights, because no rights would give this plan something to do.
        : _plan.ChangesNothing ? Texts.Of("gui.plan.blocked.changesNothing")
        : !Elevated ? Texts.Of("gui.plan.blocked.notElevated")
        : Busy ? Texts.Of("gui.plan.blocked.running")
        : _run is not null ? Texts.Of("gui.plan.blocked.alreadyDone")

        // The form moved and the plan on screen is about what it said before - Planned.Recovery.cs.
        : _question is { Outdated: true } ? Texts.Of("gui.plan.blocked.outdated")

        // Something the plan cannot say because it is never in a plan - an account's password (AccountForm).
        : _question?.Form.Withholds(_plan) is { } withheld ? withheld

        // THE SIXTH WAY, SINCE 2026-09-15, AND THE SECOND SOMEBODY CAN CLEAR FROM WHERE THEY
        // STAND: the box of seconds says something that is not seconds. The sentence under the
        // box already says so, and this repeats it on the button because the button is where a
        // person resting on grey looks first.
        : HasWaitingProblem ? Texts.Of("gui.plan.blocked.notSeconds")

        // THE FIFTH WAY THIS BUTTON GOES QUIET, AND IT IS THE ONLY ONE SOMEBODY CAN CLEAR FROM
        // WHERE THEY ARE STANDING. The other four are facts about the session, the run or the
        // plan - this one is a sentence saying what to type, and the tooltip is where a person
        // resting on a grey button finds out there is anything to do at all.
        //
        // A SELECTION carrying a heavy warning is refused rather than asked about (backlog 475), so
        // its button says the sentence the footer does - naming a box that is not on the screen
        // would be the same dead end moved from the footer to the tooltip.
        : !Confirmed ? PlanWords.NotConfirmed(RefusesSelection, TypeTheName)
        : _because is { JustArrived: true } ? Texts.Of("gui.plan.blocked.justArrived")
        : Texts.Of("gui.plan.carryOut.hint");

    /// <summary>Every step, in the order it would happen, numbered as a person would count them.</summary>
    public IReadOnlyList<PlanLine> Steps => _plan is { } plan ? _steps.For(plan) : [];

    private readonly Once<BulkPlan, IReadOnlyList<PlanLine>> _steps = new(plan =>
    {
        var mixed = Mixed(plan);

        // NO STEPS UNDER A PLAN THAT CHANGES NOTHING, since 2026-12-23 - UX-GUI-023. "1. start Spooler" under a
        // sentence saying Spooler is running already reads as two answers to one question.
        return
        [
            .. (plan.ChangesNothing ? [] : plan.Steps).Select((step, index) => new PlanLine(
                Line(step, index + 1, mixed ? PlanWords.Reason(step.Reason) : string.Empty),
                step.Reason == StepReason.Requested))
        ];
    });

    /// <summary>
    /// Whether anything in the plan is there for another reason than being asked for. Why a step is there is said to
    /// tell those apart, so where every step was asked for the words say nothing (UX-GUI-030).
    /// </summary>
    private static bool Mixed(BulkPlan plan) => plan.Steps.Any(step => step.Reason != StepReason.Requested);

    /// <summary>
    /// One step as a person reads it.
    ///
    /// <b>Two templates rather than one, and the second is not a nicety.</b> The shared line is
    /// "number, verb, name, reason" - which for a setting reads "1. set to Disabled Spooler". What a
    /// step of that kind has to say is which entry and which type, in that order, so it gets a line
    /// of its own.
    ///
    /// <b>Cut where the name stands since 2026-09-24</b>, so the panel can set the entry apart from
    /// "stop" and the reason around it - <see cref="NamedSentence"/>.
    /// </summary>
    private static NamedSentence Line(PlanStep step, int number, string reason) =>
        NamedSentence.Around(
            (step.Operation == StepOperation.SetStartType
                ? Texts.Of(
                    "gui.plan.step.startType",
                    number,
                    NamedSentence.Slot,
                    CellFaces.SettingLabel(step.To!.Value),
                    reason)

                // A recovery write says what it writes, as a start type does - only the parts it names.
                : step.Recovering is { } write
                ? Texts.Of("gui.plan.step.recovery", number, NamedSentence.Slot, RecoveryWords.Written(write.Change), reason)

                // An account step says which account, as a start type says which type (since 2026-11-30).
                : step.Account is { } account
                ? PlanWords.AccountStep(step.Operation, number, NamedSentence.Slot, account.Account.Name, reason)

                // WHICH PROCESS, IN THE STEP THAT ENDS IT, since 2026-12-23 - the owner's decision D4. The number
                // stood on the button until then ("End process 4812"), which named a thing nobody had picked.
                : step is { Operation: StepOperation.Terminate, ProcessId: { } process }
                ? Texts.Of("gui.plan.step.terminate", number, process, NamedSentence.Slot, reason)
                : Texts.Of("gui.plan.step", number, PlanWords.Word(step.Operation), NamedSentence.Slot, reason))

            // A step with no reason to give ends at its last word rather than at a space.
            .TrimEnd(),
            step.ServiceName);

    /// <summary>
    /// How many entries come along that nobody picked, as `C2`'s own sentence asks for it.
    ///
    /// Empty when there are none, rather than a line saying zero - a sentence about nothing happening
    /// is a line somebody has to read to learn nothing.
    /// </summary>
    public string Extra => _plan is not { } plan || plan.Extra.Count == 0
        ? string.Empty
        : plan.Extra.Count == 1
            ? Texts.Of("gui.plan.extra.one", plan.Extra[0])
            : Texts.Of("gui.plan.extra.many", plan.Extra.Count, string.Join(", ", plan.Extra));

    /// <summary>
    /// An entry named by more than one of the plans, said out loud rather than tidied away.
    ///
    /// <b>Rule 8 applied to a preview.</b> Somebody who sees a service twice and is told nothing reads
    /// it as a fault in the tool. The repeat is real and harmless - the second attempt finds the entry
    /// already where the first put it - and hiding it would make the preview shorter than the run.
    /// </summary>
    public string Overlapping => _plan is not { } plan || plan.Overlapping.Count == 0
        ? string.Empty
        : Texts.Of("gui.plan.overlapping", string.Join(", ", plan.Overlapping));

    /// <summary>
    /// Everything worth knowing before anybody presses anything - except the warnings that make
    /// the ask heavy, which stand in the footer over the confirmation box as <see cref="Danger"/>
    /// since 2026-09-16 and are not repeated here.
    ///
    /// <b>Lines rather than strings since 2026-09-24</b>, because one of them can carry an offer that
    /// builds the plan again - <see cref="PlanSentence"/> says which, and why never on a record.
    ///
    /// <b>Built once for each plan and each state of the offer, since 2026-09-28</b> - G-7 of the
    /// external performance report counted three builds on every showing, one for each binding that
    /// asks.
    /// </summary>
    public IReadOnlyList<PlanSentence> Warnings => _plan is { } plan ? _warnings.For((plan, StillAQuestion)) : [];

    // "Offered" rather than "Offering" for the element, which DeadCodeGuards reads by name and would take for a
    // caller of ActionBar.Offering.
    private readonly Once<(BulkPlan Plan, bool Offered), IReadOnlyList<PlanSentence>> _warnings = new(on =>
    {
        // "Already in that state" stands at the top of a plan that changes nothing, so it is not said again below.
        var saidByTheNotice = on.Plan.ChangesNothing;

        return PlanSentence.Of(
            [.. on.Plan.Warnings.Where(warning => !Heavy(warning) && !(saidByTheNotice && warning.Kind == PlanWarningKind.AlreadyThere))],
            on.Plan.Action.Kind,
            on.Offered);
    });

    /// <summary>
    /// Whether the plan may still be asked differently - nothing has been carried out and nothing is being. A
    /// sentence offers to build the plan again only then, because after that the sheet is a record.
    /// </summary>
    private bool StillAQuestion => _run is null && !Busy;

    /// <summary>
    /// The entries that get no plan at all, and why.
    ///
    /// <b>The second list the preview carries, and the price of the owner's decision of 2026-08-18
    /// said out loud.</b> A refusal belongs to its own entry and the rest of the selection carries on,
    /// so the panel has to show what will happen AND what will not. Quietly dropping them would make
    /// a selection of twenty with three refused look exactly like a selection of twenty.
    ///
    /// <b>Refusals that say the same thing are gathered into one sentence and a count</b>, which is
    /// the whole of what changed here on 2026-08-25 - the list itself is unchanged, and so is the
    /// decision that put it on screen. How the gathering works and what it deliberately does not
    /// fold together is beside the code that does it.
    ///
    /// <b>Lines rather than strings since 2026-09-30</b>, for the offer under the one refusal a person
    /// can answer from here - dependants in the way of ending a process (W-4, backlog 496).
    /// </summary>
    public IReadOnlyList<PlanSentence> Problems => _plan is { } plan ? _problems.For((plan, StillAQuestion)) : [];

    private readonly Once<(BulkPlan Plan, bool Offered), IReadOnlyList<PlanSentence>> _problems = new(on =>
        PlanSentence.Of(on.Plan.Problems, offering: on.Offered));

    /// <summary>
    /// Where this panel is in the only sequence it has: nothing done, doing it, done.
    ///
    /// <b>Always present while the panel is open, never conditional, and that survived the arrival of
    /// the button.</b> A panel full of steps in the present tense reads as a report of something
    /// done - which was a lie while the window could not carry anything out, and is a DIFFERENT lie
    /// now that it can, because a person who has not pressed anything would read their selection as
    /// already stopped. `docs/11` 9.2: never show an effect somebody might think has already landed.
    ///
    /// <b>The sentence changed together with the button rather than before it or after it</b>, which
    /// is what the note left at Krok 5 asked for in as many words.
    /// </summary>
    /// <b>AND IT LEADS WITH WHY THIS SHEET IS OPEN, WHEN SOMETHING OPENED IT.</b> A forcing plan is
    /// reached only from a failure, and the sheet that carried that failure is closed by the time
    /// this one appears - one question per sheet. So this line is the only place left saying what
    /// happened before, which is the whole of what the offer knew and the new plan does not.
    ///
    /// <b>Only while nothing has been done, which is the same rule the rest of this property
    /// follows.</b> Once there is a result the sentence is a report, and a report opening with the
    /// reason somebody started would put the older of two facts first.
    /// <b>And during a run it says which of the two asks the run is under, since 2026-09-30</b> -
    /// until then pressing Interrupt left no trace on the sheet at all, and a picture of the sheet
    /// after the press was the same file to the byte as one before it. <see cref="Underway"/> words it.
    public string Notice => !Showing ? string.Empty
        : Busy ? Underway.Notice
        : _plan is null && _question is { } asked ? SheetReason.Before(_because, asked.Notice)
        : _run is null && _plan is { ChangesNothing: true } idle ? SheetReason.Before(_because, NothingToDo(idle))
        : _run is null && _question is not null ? SheetReason.Before(_because, SheetQuestion.Under(Warnings.Count, Problems.Count))
        : _run is not { } run
            ? SheetReason.Before(_because, Texts.Of("gui.plan.notice.notYet"))
            : PlanWords.ThenComingBack(FinishedRun.Read(run, Named(run.Plan)).Sentence, run);

    /// <summary>
    /// The first sentence of a plan that would change nothing - UX-GUI-023. It stood as a warning under the steps
    /// until 2026-12-23, below a live red button.
    /// </summary>
    private string NothingToDo(BulkPlan plan) => Asked(plan) == 1
        ? Texts.Of("gui.plan.notice.nothing.one", Named(plan))
        : Texts.Of("gui.plan.notice.nothing.many");

    /// <summary>
    /// Puts a plan on screen, and says whether there was anything to put there.
    ///
    /// <b>The answer is worth having rather than a courtesy.</b> A selection of nothing, or one where
    /// every entry was refused, has no plan - and a panel that opened empty would look exactly like a
    /// feature that is broken.
    /// </summary>
    /// <param name="plan">What would happen, worked out in the core from internal names.</param>
    /// <param name="shownAs">
    /// What a person calls the one entry, when there is one and the caller knows it. Null or empty
    /// means the title names the entry the way the manager does - see <see cref="Subtitle"/>.
    /// </param>
    /// <param name="because">
    /// What happened that led here, for a plan somebody was offered rather than asked for. Empty
    /// for every plan opened from the menu, which is all but one of them.
    /// </param>
    /// <param name="form">The form that asked for it, when one did.</param>
    internal bool Show(BulkPlan plan, string? shownAs = null, SheetReason? because = null, SheetForm? form = null)
    {
        ArgumentNullException.ThrowIfNull(plan);

        // NOT OVER A RUN THAT IS STILL GOING, since 2026-09-29 - G-1, argued at CanClose. The run's
        // report is bound to the plan it was started from, and a new plan put here mid-run would
        // take the button, the report and the way back away from it.
        if (Busy || (!plan.IsRunnable && plan.Problems.Count == 0))
        {
            return false;
        }

        // The form that asked for this plan stays above it, and any other plan takes the form away - also one of the
        // same kind, because the fields over it would be about another service than the steps under them.
        Put(plan, _question?.Form == form ? _question : null, shownAs, because);

        return true;
    }

    /// <summary>
    /// What the sheet holds from now on, all of it replaced together: a plan, a form still waiting for one, or
    /// nothing, which is the sheet put away.
    ///
    /// <b>ONE METHOD, BECAUSE A LEFTOVER IS THE WORST FAULT THIS PANEL COULD HAVE.</b> A report of what happened to
    /// five services, sitting under the steps of a plan for five different ones, with nothing on screen to say the
    /// two do not belong together - so the last run goes whenever the subject changes. And so does whatever was
    /// typed: a name typed to confirm ending one process, still in the box under a plan about a different one, is a
    /// heavy confirmation somebody has already answered without being asked.
    /// </summary>
    private void Put(BulkPlan? plan, SheetQuestion? question, string? shownAs = null, SheetReason? because = null)
    {
        _plan = plan;
        _question = question;
        _shownAs = shownAs ?? string.Empty;
        _because = because ?? question?.Because;
        _run = null;
        _typed = string.Empty;
        Underway.End();

        if (_because is { } reason)
        {
            reason.On = plan;
            reason.Changed = Announce;
        }

        // A plan under a form has caught up with what the form says.
        if (plan is not null && question is not null)
        {
            question.Outdated = false;
        }

        Announce();
    }

    /// <summary>
    /// Tells the screen every answer that has moved since it was last told - called once, after whatever moved them.
    ///
    /// <b>The one place this sheet speaks from</b>, whatever changed: what it holds, a run, a form, or a key in one
    /// of its two boxes. <see cref="Answers"/> says why nobody lists the names.
    /// </summary>
    private void Announce() => _answers.Tell(answer =>
    {
        Raise(answer);

        // The box's own error state is asked for apart from its text - Planned.Waiting.cs.
        if (answer == nameof(WaitingProblem))
        {
            RaiseErrors(nameof(WaitingText));
        }
    });

    /// <summary>
    /// Puts the panel away, and says whether there was one to put away.
    ///
    /// <b>The plan is dropped with it rather than kept.</b> A plan is worked out against the machine
    /// as it was at one moment, so one held after the panel closed would be an answer about a machine
    /// that has moved on - and the next thing to open the panel would have to remember not to trust
    /// it. Escape asks this, and so does the button.
    ///
    /// <b>And it says no while a run is going</b> - G-1, argued at <see cref="CanClose"/>.
    /// </summary>
    internal bool Hide()
    {
        if (!Showing || Busy)
        {
            return false;
        }

        Put(plan: null, question: null);

        return true;
    }

    /// <summary>
    /// A step worth putting in front of somebody.
    ///
    /// A refusal and a step we stopped watching, and nothing else. Skipped steps were never tried,
    /// which the counts already say, and one that was already where it was asked to be is the plan
    /// working rather than failing.
    /// </summary>
    private static bool Failed(StepResult result) =>
        result.Outcome is StepOutcome.Failed or StepOutcome.TimedOut;
}
