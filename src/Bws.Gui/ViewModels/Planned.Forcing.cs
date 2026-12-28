using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>
/// One failed step as the panel shows it, and the stronger ask standing under it when there is one.
///
/// <b>Public because WPF cannot see an internal type from outside this assembly</b>, which costs a
/// blank section with nothing in the build to say so - the same reason <see cref="PlanLine"/> is
/// public.
///
/// <b>An object rather than the string this list used to hold, and the offer is why.</b> A way out
/// printed under the whole section would be a button with no entry attached: a selection of twenty
/// produces a list of failures, and the one thing an escalation must know is WHICH of them it is
/// about. Standing it beside its own sentence is `docs/11` 9.2 point 4 - never ask about something
/// whose effect was not shown - and it is the same move this panel already made once, when the
/// reason a button is grey came down from the title to sit beside the button.
/// </summary>
public sealed class PlanFailure
{
    internal PlanFailure(string text, NamedAsk? offer)
    {
        Text = text;
        Offer = offer;
    }

    /// <summary>What went wrong, in the words <see cref="PlanWords"/> chose.</summary>
    public string Text { get; }

    /// <summary>The stronger ask this failure allows, or nothing at all. Most failures allow none.</summary>
    internal NamedAsk? Offer { get; }

    /// <summary>What the offer says on it. Empty when there is none, which the template reads.</summary>
    public string Label => Offer?.Label ?? string.Empty;

    /// <summary>Whether anything is offered here at all.</summary>
    public bool HasOffer => Offer is not null;
}

/// <summary>
/// An ask about ONE named entry, opened on a sheet of its own with the reason it was opened - the
/// stronger ask worked out from a step that did not get there, and since 2026-10-20 a quick fix's card
/// on the Tools tab (PlanDoors.OpenFresh takes both).
///
/// <b>Everything the next sheet needs and nothing about the one it came from.</b> Pressing the
/// offer builds a plan from scratch against the machine as it is at that moment - so what travels
/// is the ask, not a half-made plan somebody could carry out later against a machine that moved.
///
/// <b>Named Escalation until the fixes arrived</b>, when the second door made the old name a claim
/// about only one of them. One record and one door rather than two, because what they share is the
/// part that has to be right: a plan for a named entry, the dependants as asked, the reason on the
/// sheet, and the ask remembered for a restart as administrator.
/// </summary>
/// <param name="Kind">
/// Which forcing ask, decided by the ask that failed rather than by the step.
///
/// <b>Section 15.3 of the analysis, and it is the correction that reading edge cases bought.</b> A
/// stop step failing inside a RESTART must offer a forced restart: an offer that ended at killing
/// the process would leave the machine without the service somebody had just asked to bring back.
/// </param>
/// <param name="Because">
/// Why this sheet is open, carried into it so the new one does not have to guess.
///
/// The sheet it came from is closed by then - one question per sheet - so this sentence is the
/// only thing left saying what happened before.
/// </param>
/// <param name="Dependents">
/// Whether the entries standing on this one are taken down first and brought back after. Never for an
/// escalation - the forcing plan decides what dies with the process - and always for a quick fix,
/// which is a restart with dependants by definition (QuickFix.Ask).
/// </param>
internal sealed record NamedAsk(ActionKind Kind, string ServiceName, string Label, string Because, bool Dependents = false);

/// <summary>
/// The one ask this panel can offer that ends a process, and everything that stands between
/// somebody and it.
///
/// <b>Its own file since 2026-09-07, and the size ratchet is what asked - for the eighth time in
/// this window and the eighth time pointing at a real seam.</b> The rest of <see cref="Planned"/>
/// describes a plan and reports a run. This is the one question the panel ASKS BACK: a step did
/// not get there, and there is a stronger thing that would. Everything about it is different in
/// kind - it is the only place the panel proposes an action of its own, and the only one where
/// pressing the main button ends something that cannot decline.
///
/// <b>Nothing here decides what a forcing plan would DO.</b> The steps, the neighbours that share
/// the process, the refusals and the warnings are all worked out in the core, where they are
/// testable without a machine to break. What this adds is which failures may be escalated at all,
/// what the offer says, and how much typing stands in front of the button.
/// </summary>
public sealed partial class Planned
{
    /// <summary>ERROR_DEPENDENT_SERVICES_RUNNING - the manager's refusal to stop what something running needs.</summary>
    private const int DependentsStillRunning = 1051;

    /// <summary>ERROR_ACCESS_DENIED.</summary>
    private const int AccessDenied = 5;

    private string _typed = string.Empty;

    /// <summary>Why this sheet is open, when something offered it. Empty for every other plan.</summary>
    private SheetReason? _because;

    /// <summary>The same, for whoever put it there to see whether the sheet still shows what it was opened with (ProposalDoor).</summary>
    internal SheetReason? OpenedFor => _because;

    /// <summary>
    /// What somebody has typed into the confirmation box.
    ///
    /// <b>Two way, which is the only two way binding this panel has, and it is bound rather than
    /// read off the control for the reason every other decision here is: what stands between a
    /// person and ending a process has to be checkable without opening a window.</b>
    /// </summary>
    public string Typed
    {
        get => _typed;
        set
        {
            // THE BUTTON AND ITS REASON MOVE WITH IT, ON EVERY KEYSTROKE. Without that the box accepts the name
            // and the button stays grey - which reads as the confirmation not working, and is the one failure
            // that would make somebody type it again harder.
            _typed = value ?? string.Empty;
            Announce();
        }
    }

    /// <summary>
    /// Whether this plan carries a warning heavy enough that the footer stops and asks - by the name
    /// typed back on one entry, and by a refusal on a selection (<see cref="NeedsTyping"/>,
    /// <see cref="RefusesSelection"/>).
    ///
    /// <b>Only where the effect reaches further than the one entry somebody named - the owner's
    /// decision of 2026-09-06, taken against making it universal.</b> `docs/11` 9.2 point 2 says
    /// the weight of a confirmation follows the size of what it does, and a heaviest step asked for
    /// everywhere stops meaning anything. Measured on this machine on 2026-08-01: 105 of 110
    /// processes host exactly one service, so on the ordinary forcing plan this box never appears
    /// and the footer is the one that shipped.
    ///
    /// <b>Read off the warnings rather than worked out again</b>, because the core already asked
    /// both questions and answered them into the preview a person is looking at. Asking a second
    /// time is a second answer to a question with one answer, and the two only have to disagree
    /// once for the box to be missing from a sheet whose own warning says the machine will stop.
    ///
    /// <b>THIS REACHED THE ORDINARY STOP ON 2026-09-09 WITHOUT A LINE HERE CHANGING, AND THAT IS
    /// WHY THERE IS A PARAGRAPH ABOUT IT.</b> The core began raising
    /// <see cref="PlanWarningKind.CriticalService"/> on a plain stop that day, and because this
    /// property reads warnings rather than action kinds, the box appeared on such a plan by itself.
    /// The owner's decision was to keep it: stopping one of those seven entries takes the machine
    /// down, and the sentence two paragraphs up - the weight of a confirmation follows the size of
    /// what it does - points here rather than at an exemption for the ordinary verb.
    ///
    /// <b>Reading warnings rather than kinds is what made that free, and it is worth naming as the
    /// property it is</b>: the question this asks is "does the preview say the effect reaches past
    /// the entry somebody named", and every future warning that means yes joins on its own. The
    /// cost of the same property is that one arriving which does NOT mean yes would join too, so
    /// the list below is a decision each time rather than a default.
    /// </summary>
    public bool AsksHeavily =>
        Showing
        && _run is null
        && _plan is { ChangesNothing: false } plan
        && plan.Warnings.Any(Heavy);

    /// <summary>
    /// Whether the entry's name has to be typed before this plan may be carried out - a heavy ask
    /// about exactly one entry, so there is exactly one name that means "I read it".
    /// </summary>
    public bool NeedsTyping => AsksHeavily && Asked(_plan!) == 1;

    /// <summary>
    /// Whether this is a SELECTION carrying a heavy warning, which the footer refuses rather than
    /// asks about - backlog 475, the owner's decision of 2026-09-29.
    ///
    /// <b>What stood here before was a dead end that said it was a door.</b> A stop over a whole
    /// scope put the machine's critical entries in one plan, the box asked for the FIRST entry's
    /// name, and <see cref="Confirmed"/> refused every plan about more than one entry - so the name
    /// was typed and the button stayed grey for good. One name agreeing to several entries that
    /// each take the machine down is exactly what that refusal was written against, so the refusal
    /// stays and the box goes: the sentence says to deselect them or deal with each on its own,
    /// where the one-entry box asks for that entry's name. The same answer the window already gives
    /// a forcing ask over a selection, before any plan is built.
    /// </summary>
    public bool RefusesSelection => AsksHeavily && Asked(_plan!) > 1;

    /// <summary>
    /// Whether a warning is one of the three that make the ask heavy - the list that used to be
    /// written inside <see cref="NeedsTyping"/> and is read by <see cref="Danger"/> as well since
    /// 2026-09-16, so the box and the sentence over it can never disagree about which warnings
    /// they are about. Still a decision each time a kind is added, exactly as the paragraph above
    /// says.
    ///
    /// <b>Decided on 2026-09-30 for the three recovery warnings of a forced stop: NOT heavy</b>, the
    /// owner's decision. A restart makes the effect smaller rather than larger - the service comes
    /// back - and on the owner's machine 79 of 114 processes would carry it, so a typed name there
    /// would become the ritual `docs/11` 9.2 warns about. The two recovery outcomes that do reach
    /// past the entry, a computer restart and a critical process, are refusals and never get here.
    /// </summary>
    private static bool Heavy(PlanWarning warning) =>
        warning.Kind is PlanWarningKind.TerminationTakesWithIt
            or PlanWarningKind.CriticalService
            or PlanWarningKind.CriticalStartType;

    /// <summary>
    /// Why the name has to be typed, in the words of the warnings that made it so - one sentence
    /// per line - and nothing at all on a plan that asks for no name.
    ///
    /// <b>The owner's remark of 2026-09-16, over a stop of PlugPlay: the sentence saying the
    /// machine would go down stood in "Worth knowing", in the scrolling half of the sheet, in the
    /// same white as "it will be back after the next restart" - and the box under it said only
    /// "Type PlugPlay to confirm". A person typing the name did not know what they were agreeing
    /// to.</b> So the heavy sentences stand in the FOOTER, over the box, in the danger style - the
    /// footer is the one part of the sheet that never scrolls, which is the argument PlanFooter.xaml
    /// already makes for the box itself - and they leave "Worth knowing", because the same red
    /// block in two places on one sheet would read as two problems.
    ///
    /// <b>One string rather than a list</b>, so the footer binds one TextBlock the way it binds
    /// <see cref="TypeToConfirm"/>, and the tree keeps one node for a reader to meet.
    ///
    /// <b>One sentence per kind rather than per warning since 2026-09-29</b> - a stop over a whole
    /// scope stood a sentence here for every plan touching such an entry and left no room for a
    /// single step. PlanWords.Describe over a list says what it gathers and what it does not.
    /// </summary>
    public string Danger => !AsksHeavily || _plan is not { } plan
        ? string.Empty
        : string.Join(Environment.NewLine, PlanWords.Describe(plan.Warnings.Where(Heavy)));

    /// <summary>Whether there is a reason for the ask to show - true exactly when the box is.</summary>
    public bool HasDanger => Danger.Length > 0;

    /// <summary>
    /// The name that has to be typed, which is the manager's own rather than the one on the title.
    ///
    /// <b>`ADR-14`, and here it is not a formality.</b> The display name is translated, so asking
    /// for it would ask a different word of the same machine in Warsaw and in Seattle - and it is
    /// not the string anybody would type into a command afterwards. This is the name already
    /// standing under the title for exactly that reason.
    /// </summary>
    public string TypeTheName => _plan is not { } plan || plan.Action.ServiceNames.Count == 0
        ? string.Empty
        : plan.Action.ServiceNames[0];

    /// <summary>The whole instruction, so the label above the box is one bound string.</summary>
    public string TypeToConfirm => NeedsTyping
        ? Texts.Of("gui.plan.confirm.type", TypeTheName)
        : string.Empty;

    /// <summary>
    /// Whether the name has been typed back, or was never asked for.
    ///
    /// <b>Ignoring case and surrounding space, which is a decision rather than laziness.</b>
    /// Service names are matched without case by the manager itself, so demanding one spelling
    /// would refuse a name that IS the name. What this has to be sure of is that somebody read the
    /// entry and wrote it out - and a trailing space is a keyboard, not a change of mind.
    /// </summary>
    ///
    /// <b>A PLAN ASKING ABOUT MORE THAN ONE ENTRY CAN NEVER BE CONFIRMED, and that is a refusal
    /// rather than an oversight.</b> There is no single name to type for a plan that would end
    /// several processes, so accepting one name would be somebody agreeing to the first entry and
    /// getting all of them. For a FORCING ask it is unreachable, since 2026-09-16 by a refusal
    /// rather than by the absence of a door: the offer under a failure carries one name, the command
    /// line takes one name, and the window's own Force stop and Force restart refuse a selection
    /// standing for more than one entry before any plan is built - PlanDoors.Preview, with section
    /// 15.6 of the analysis as the reason.
    ///
    /// <b>For an ordinary stop it became reachable on 2026-09-09 and nobody saw it until backlog
    /// 475</b> - a selection holding one of the critical entries carries a heavy warning since that
    /// day. The button stayed dead as this paragraph promised, but the box asked for a name that
    /// changed nothing. Since 2026-09-29 the footer says so instead of asking:
    /// <see cref="RefusesSelection"/>. **A hole that refuses beats a hole that agrees** - and a
    /// refusal has to say it is one.
    public bool Confirmed =>
        !AsksHeavily
        || (NeedsTyping
            && TypeTheName.Length > 0
            && string.Equals(_typed.Trim(), TypeTheName, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The entries that did not get where they were asked to go, one line each, with the manager's
    /// own words where it refused - and under the ones that can be forced, a way to.
    ///
    /// <b>Rule 8 of the untouchable rules, at the moment it matters most.</b> A run that half
    /// worked and says only "done" is the silent partial answer that rule exists against - and here
    /// the person is holding a machine somebody else depends on.
    ///
    /// <b>Walked run by run rather than over <see cref="BulkRun.Results"/>, and that is not a
    /// detail.</b> Whether an offer belongs under a failure depends on what was ASKED - a stop or a
    /// restart - and the ask lives on the plan rather than on the step. Flattening the results
    /// first throws exactly that away, and the offer would then have to guess its own word.
    ///
    /// Steps never attempted are not listed. They are not failures and the counts in
    /// <see cref="Notice"/> already carry them, so a line each would bury the one or two lines
    /// somebody has to act on.
    /// </summary>
    public IReadOnlyList<PlanFailure> Failures => _run is { } run ? _failures.For(run) : [];

    private readonly Once<BulkRun, IReadOnlyList<PlanFailure>> _failures = new(run =>
    [
        .. run.Runs.SelectMany(one => one.Results
            .Where(Failed)
            .Select(result => new PlanFailure(PlanWords.Describe(one, result), Offered(one, result))))
    ]);

    /// <summary>
    /// Whether a stronger ask belongs under this failure, and what it would be.
    ///
    /// <b>The four conditions are section 15.2 of the analysis, written out rather than
    /// summarised, because the fourth is the one that is easy to leave out.</b> A step that gave up
    /// with no process number has nothing to end, and an offer under it would lead to a sheet the
    /// core refuses to build - a button that opens an apology.
    ///
    /// <b>The second condition covers a refusal as well as a timeout, and that is the widening
    /// edge-case reading paid for.</b> The design showed the offer under "gave up after 60 s" only.
    /// An entry that does not accept a stop at all - the one this tool started warning about the
    /// day before - is refused outright rather than watched, so its step ends as
    /// <see cref="StepOutcome.Failed"/>. That is the case where ending the process is the ONLY road
    /// left, and it was the one case the offer would not have appeared under.
    ///
    /// <b>The fifth condition is not in the analysis and is mine: the ask that failed has to be one
    /// that can be escalated.</b> A stop step inside a plan that was ALREADY forcing has an
    /// escalation standing behind it in the same plan - offering another would propose a second
    /// sheet identical to the one already on screen. And an ask with no stop in it cannot arrive
    /// here at all, which <see cref="Forcing"/> answers by having no arm for it.
    ///
    /// <b>The sixth arrived with the external stability report (W-4), on the owner's decision of
    /// 2026-09-29: no offer under the two refusals ending a process does not answer.</b> Error 1051 is
    /// the manager refusing because something running depends on the entry - the forced plan behind
    /// the offer refuses that since the same day, so the button would open an apology, and until then
    /// it ended the process under the dependants. Error 5 is a refusal of rights, and a stronger ask
    /// does not bring rights with it.
    /// </summary>
    private static NamedAsk? Offered(PlanRun run, StepResult result)
    {
        if (result.Step.Operation != StepOperation.Stop
            || result.Status == EntryStatus.Stopped
            || !result.ProcessId.IsPresent
            || result.ErrorCode is DependentsStillRunning or AccessDenied
            || Forcing(run.Plan.Action.Kind) is not { } kind)
        {
            return null;
        }

        return new NamedAsk(kind, result.Step.ServiceName, Label(kind), Because(result));
    }

    /// <summary>
    /// Which forcing ask stands behind an ordinary one, and nothing for the two that have no stop
    /// to escalate.
    ///
    /// <b>Named as a mapping rather than a pair of ifs</b> because it answers two questions with
    /// one table: whether an offer exists, and which word it wears. Splitting them would let the
    /// word drift from the ask, which is the fault section 15.3 caught in the design.
    /// </summary>
    private static ActionKind? Forcing(ActionKind kind) => kind switch
    {
        ActionKind.Stop => ActionKind.ForceStop,
        ActionKind.Restart => ActionKind.ForceRestart,
        _ => null
    };

    /// <summary>
    /// What the offer says on it, with the key inside each call.
    ///
    /// <b>The heading word rather than the button word, on the owner's decision of 2026-09-06.</b>
    /// The offer says "Force stop" because that is what an administrator is looking for - the button
    /// on the sheet it opens names the process, because by then there is a number to name.
    /// </summary>
    private static string Label(ActionKind kind) => kind == ActionKind.ForceStop
        ? Texts.Of("gui.plan.offer.forceStop")
        : Texts.Of("gui.plan.offer.forceRestart");

    /// <summary>
    /// Why the next sheet is open, in one sentence, read off the step rather than assumed.
    ///
    /// <b>NO NUMBER OF SECONDS SINCE 2026-09-30, AND THE ONE THAT STOOD HERE WAS OFTEN FALSE.</b> The
    /// sentence said "gave up after" the run's ceiling, while a step also gives up when the entry
    /// breaks its own promise - after two seconds, say - and from that day the ceiling counts time
    /// without progress, so a stop can give up after three minutes. What is true in every one of those
    /// cases is that the entry stopped making progress, and that is what it says now.
    ///
    /// <b>Two sentences, because giving up and being refused are different things.</b> The manager
    /// took the first request and we stopped watching - it declined the second outright. Telling
    /// somebody the first failed would be a claim about something nobody saw, which is the
    /// distinction <see cref="StepOutcome"/> draws and this carries onto a screen.
    /// </summary>
    private static string Because(StepResult result) =>
        result.Outcome == StepOutcome.TimedOut
            ? Texts.Of("gui.plan.because.timedOut")
            : Texts.Of("gui.plan.because.refused");
}
