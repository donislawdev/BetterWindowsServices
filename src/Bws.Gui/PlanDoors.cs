using Bws.Core;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The question behind an open sheet, kept because the sheet itself keeps the answer - a restart as
/// administrator asks it again (<see cref="HandOver"/>).
/// </summary>
/// <param name="Action">What was asked.</param>
/// <param name="ByName">
/// Whether it is about the entries the action names rather than about the picked rows - a forcing sheet
/// opened from a failure can be about a dependant of the row somebody picked. Backlog 504, owner's decision
/// 2026-10-05: the hand-over carries that name, so the window after a restart asks the same question rather
/// than the same kind of question about another entry.
/// </param>
/// <param name="Because">Why this sheet is open, when the press alone does not say. It stays when an offer on the sheet is taken.</param>
internal sealed record SheetAsk(BulkAction Action, bool ByName = false, SheetReason? Because = null);

/// <summary>
/// Every way a plan gets onto the sheet: over the picked rows, from an offer under a sentence of the plan, over
/// one entry by its name, and under a form that is still being filled in.
///
/// <b>ONE CLASS BECAUSE ALL OF THEM SHARE ONE TICKET.</b> A plan is worked out off the window's thread, so two
/// can be in flight and finish in the order they please. Whichever was asked for last is the one the sheet
/// shows, and that is decided in <see cref="WorkedOut"/> and nowhere else - an answer about Stop landing under
/// a heading somebody opened for Start is the preview and the question parting company, which is the worst
/// fault this product can have.
///
/// <b>Not a partial of the window</b>: nothing here needs the grid, only the rows picked in it at the moment
/// somebody asks, and a way to give the sheet the keyboard.
/// </summary>
internal sealed class PlanDoors
{
    /// <summary>
    /// How long the form has to stay still before a plan is worked out for it. Long enough that typing
    /// "1d" does not build a plan for "1", short enough that the plan appears while somebody is still
    /// looking at the field - an estimate, not a measurement.
    /// </summary>
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(300);

    private readonly MainViewModel _model;
    private readonly Func<IReadOnlyList<EntryRow>> _picked;
    private readonly Action _keyboard;

    /// <summary>
    /// Which plan was asked for most recently. Read and written on the window's thread only, before and after
    /// an await that comes back to it, which is what makes an ordinary field enough.
    /// </summary>
    private int _asks;

    /// <param name="picked">
    /// The rows picked in the list, read at the moment somebody asks and never kept.
    /// </param>
    /// <param name="keyboard">Gives the sheet the keyboard, once it is open.</param>
    internal PlanDoors(MainViewModel model, Func<IReadOnlyList<EntryRow>> picked, Action keyboard)
    {
        _model = model;
        _picked = picked;
        _keyboard = keyboard;
    }

    /// <summary>
    /// The question behind the plan that is open - or nothing, over a form. A form is not a question a restart
    /// can carry yet, so it opens the list, and the form is filled in again there.
    /// </summary>
    internal SheetAsk? Behind { get; private set; }

    /// <summary>
    /// Works out what an operation over the picked rows would do, and puts it on screen - true when a sheet opened.
    ///
    /// <b>Internal names rather than rows</b>, because that is what identity is: `ADR-14`,
    /// and a plan built from display names would work on one machine and not the next.
    ///
    /// <b>The cascade is NOT asked for, which matches the command line's own default and is a safety
    /// property rather than a preference.</b> Asking to stop one service is not asking to stop seven.
    /// What the plan does instead is name the ones in the way, in a warning, so `C2`'s promise about
    /// saying what would be dragged in is kept without quietly widening what was asked. <b>Since
    /// 2026-09-30 the sheet offers to ask again with them</b> (W-4 of the stability report) - and that
    /// offer comes through <see cref="TakeTheOffer"/>, never a menu.
    /// </summary>
    /// <param name="kind">What was asked for, in the words a person used.</param>
    /// <param name="to">The startup setting to write, and nothing at all for every other ask.</param>
    /// <param name="alsoStop">
    /// Whether the setting carries a stop - the offer under "keeps running" was taken, which asks
    /// this same question again over the same rows with this one word changed.
    /// </param>
    /// <param name="dependents">Whether the running dependants in the way are stopped first.</param>
    internal async Task<bool> Preview(ActionKind kind, StartSetting? to = null, bool alsoStop = false, bool dependents = false)
    {
        if (PickedFor(kind) is not { } over)
        {
            return false;
        }

        // Mutually exclusive with the details panel - the two share a column. Done before the waiting rather
        // than after it, so the window answers the press at once even though the plan takes a moment.
        _model.Chosen.Hide();

        return await Open(
            new SheetAsk(new BulkAction(kind, over.Names, IncludeDependents: dependents, To: to, AlsoStop: alsoStop))).ConfigureAwait(true);
    }

    /// <summary>
    /// Takes up an offer under a sentence of the plan: the same ask over the same entries with one word
    /// changed - so the sheet on the screen becomes the same sheet with more steps.
    ///
    /// <b>THE SAME SHEET HERE, WHERE THE OFFER UNDER A FAILURE OPENS A NEW ONE, and the difference
    /// is the one <see cref="OpenFresh"/> names.</b> That sheet is a record of a run and may not grow a
    /// second question. This one has not run - it is still the question, and taking the offer
    /// changes the question before anybody answers it. PlanSentence offers nothing on a record.
    ///
    /// <b>Only from the shape each offer stands under.</b> The stop rides on a start type plan
    /// setting Disabled that does not already stop. The dependants join any other plan that did not
    /// already ask for them - PlanSentence decides which plans offer it, and a startup setting is
    /// not one of them. Anything else answers false and opens nothing.
    ///
    /// <b>And only while the sheet still offers it</b> - asked of the same lines that draw the
    /// button, so the door and the button cannot disagree.
    ///
    /// <b>BOTH ARE ASKED OVER THE NAMES OF THE PLAN ON THE SHEET, NOT OVER THE PICKED ROWS.</b> A forcing sheet
    /// opened from a failure (<see cref="OpenFresh"/>) is about the entry that failed, which can be a dependant of
    /// the row that was picked, and a plan an assistant asked for (<see cref="OpenProposed"/>) is about whatever it
    /// named, with nothing picked at all.
    /// </summary>
    internal async Task<bool> TakeTheOffer(PlanOffer offer)
    {
        if (Behind is not { } asked
            || _model.Planned.Plan is not { } shown
            || !_model.Planned.Warnings.Concat(_model.Planned.Problems).Any(line => line.HasOffer && line.Offer == offer))
        {
            return false;
        }

        if (offer == PlanOffer.AlsoStop)
        {
            return asked.Action is { Kind: ActionKind.SetStartType, To: StartSetting.Disabled, AlsoStop: false }
                && await Open(asked with { Action = asked.Action with { AlsoStop = true } }).ConfigureAwait(true);
        }

        if (offer != PlanOffer.InTheWay || asked.Action.IncludeDependents || shown.Action.IncludeDependents)
        {
            return false;
        }

        return await Open(asked with { Action = shown.Action with { IncludeDependents = true } }).ConfigureAwait(true);
    }

    /// <summary>
    /// Opens a new sheet over one entry by its manager's name: the plan that ends the process, from under a failure,
    /// and a quick fix from its card on the Tools page.
    ///
    /// <b>A NEW SHEET RATHER THAN A SECOND QUESTION ON THE ONE REPORTING THE FAILURE.</b>
    /// A sheet that has been carried out is a RECORD, and `docs/11` 3.12 says
    /// a sheet asks one question and is answered once. Growing a second ask onto a record would put
    /// a report of what happened and a proposal about what could still happen on one surface, with
    /// one button underneath and nothing saying which of the two it belongs to.
    ///
    /// <b>The reason travels across and the plan does not.</b> What opens here is worked out
    /// against the machine as it is at this moment - the entry may have finished stopping while
    /// somebody read the failure, in which case the core refuses to build anything and says so.
    /// </summary>
    internal async Task<bool> OpenFresh(NamedAsk offer)
    {
        ArgumentNullException.ThrowIfNull(offer);

        // A sheet reporting a failure is never under a run, so this is the card's line: the sheet is a layer over
        // the page, and a card is not meant to be reachable under it.
        if (UnderARun())
        {
            return false;
        }

        // THE OLD SHEET GOES FIRST, BEFORE THE WAITING RATHER THAN AFTER IT. Working the new plan
        // out means asking the manager, which takes a moment - and a record of a failed run left
        // standing under a press somebody has already made reads as a button that did nothing.
        _model.Planned.Hide();
        _model.Chosen.Hide();

        return await Open(new SheetAsk(
            new BulkAction(offer.Kind, [offer.ServiceName], IncludeDependents: offer.Dependents), ByName: true, new SheetReason(offer.Because))).ConfigureAwait(true);
    }

    /// <summary>
    /// Opens the sheet on a plan an assistant asked for (<see cref="ProposalDoor"/>), already worked out, because the
    /// door had to look at it first and what it looked at is what goes on the screen.
    ///
    /// <b>An account opens its form instead</b>, filled in with what was asked: a password is typed by the person and
    /// is never part of a proposal. Every other ask, a recovery included, opens as a plan to read.
    /// </summary>
    internal async Task<bool> OpenProposed(BulkPlan plan, SheetReason because)
    {
        ArgumentNullException.ThrowIfNull(plan);

        _model.Chosen.Hide();

        if (plan.Action.Account is not { } account)
        {
            ++_asks;

            return Put(new SheetAsk(plan.Action, ByName: true, because), plan);
        }

        var name = plan.Action.ServiceNames[0];
        var form = AccountForm.Proposed(name, _model.RowOf(name)?.Entry.Account ?? Reading<string>.NotRead(), account);
        var asking = plan.Action with { Account = null };

        if (!OpenForm(form, asking, because))
        {
            return false;
        }

        await Replan(form, asking, Label(asking)).ConfigureAwait(true);

        return true;
    }

    /// <summary>
    /// Opens the sheet on a form, over the picked rows - the recovery form (backlog 555 part a2) or the account
    /// form (part c). An account over one entry only, the owner's decision of 2026-11-25 - a password belongs to
    /// one account, and services.msc asks one at a time.
    ///
    /// <b>The form starts from what the listing read</b>, which is on the rows already, so opening it asks
    /// the manager nothing. The plan it leads to reads the entry again before it is built, and that is what
    /// it compares and writes against - the form only shows a starting point.
    /// </summary>
    /// <param name="kind">Which form: <see cref="ActionKind.SetRecovery"/> or <see cref="ActionKind.SetAccount"/>.</param>
    internal bool AskForm(ActionKind kind)
    {
        if (PickedFor(kind) is not { } over)
        {
            return false;
        }

        _model.Chosen.Hide();

        SheetForm form = kind == ActionKind.SetAccount
            ? AccountForm.Of(over.Names[0], over.Rows[0].Entry.Account)
            : RecoveryForm.Of([.. over.Rows.SelectMany(row => row.Instances.Prepend(row)).Select(row => row.Entry.Recovery)]);

        return OpenForm(form, new BulkAction(kind, over.Names));
    }

    /// <summary>Puts a form on the sheet, with a plan under it from the first change on.</summary>
    /// <param name="asking">The entries the form writes to, as an ask of its kind with nothing in it yet.</param>
    private bool OpenForm(SheetForm form, BulkAction asking, SheetReason? because = null)
    {
        var label = Label(asking);

        if (!_model.Planned.Ask(form, asking, label, because))
        {
            return false;
        }

        ++_asks;
        form.Edited += async (_, _) => await Replan(form, asking, label).ConfigureAwait(true);

        Behind = null;
        _keyboard();

        return true;
    }

    /// <summary>
    /// Works out the plan for what the form says now, once it has stayed still for <see cref="Settle"/>. A plan
    /// for "1" under a field reading "1d" is dropped like any other late answer, and the button is grey from the
    /// edit to the plan that matches it (<see cref="SheetQuestion.Outdated"/>).
    /// </summary>
    private async Task Replan(SheetForm form, BulkAction asking, string? label)
    {
        var ticket = ++_asks;

        if (form.Asks(asking) is not { } asked)
        {
            _model.Planned.Ask(form, asking, label);

            return;
        }

        if (_model.Planned.Question is { } question)
        {
            question.Outdated = true;
        }

        await Task.Delay(Settle).ConfigureAwait(true);

        // The sheet may have been closed over the form as well, which takes no ticket.
        if (ticket != _asks
            || _model.Planned.Question?.Form != form
            || await WorkedOut(asked, ticket).ConfigureAwait(true) is not { } plan
            || _model.Planned.Question?.Form != form)
        {
            return;
        }

        if (!_model.Planned.Show(plan, label, form: form))
        {
            _model.Planned.Ask(form, asking, label);
        }
    }

    /// <summary>
    /// Works the plan out and puts it on the sheet - false when something else was asked for meanwhile or the sheet
    /// would not take it.
    /// </summary>
    private async Task<bool> Open(SheetAsk ask) =>
        await WorkedOut(ask.Action, ++_asks).ConfigureAwait(true) is { } plan && Put(ask, plan);

    /// <summary>
    /// A plan on the sheet, with the keyboard on it.
    ///
    /// <b>Where the keyboard lands is part of it rather than a courtesy.</b> A sheet's main button can end a
    /// process, so Enter arriving with nothing to say where focus is would be an instruction nobody gave.
    /// </summary>
    /// <param name="ask">What is asked, kept as <see cref="Behind"/> once the sheet is open.</param>
    private bool Put(SheetAsk ask, BulkPlan plan)
    {
        if (!_model.Planned.Show(plan, Label(ask.Action), ask.Because))
        {
            return false;
        }

        Behind = ask;
        _keyboard();

        return true;
    }

    /// <summary>
    /// The plan, or nothing when another was asked for while this one was being worked out. Dropped rather than
    /// shown: the sheet has no way to say which of two questions it is answering.
    /// </summary>
    private async Task<BulkPlan?> WorkedOut(BulkAction action, int ticket)
    {
        var plan = await _model.PlanAsync(action).ConfigureAwait(true);

        return ticket == _asks ? plan : null;
    }

    /// <summary>
    /// The rows somebody picked and the entries they stand for, when a sheet may be opened over them for this kind
    /// of ask - or nothing, with the reason on the status line.
    ///
    /// <b>Refused here as well as on the bar and in the row's menu</b>, which offer only what fits: a card of the
    /// Tools tab and a script pressing the button through automation arrive here too, and a refusal nobody hears
    /// is a press that did nothing - rule 8.
    /// </summary>
    private (IReadOnlyList<EntryRow> Rows, IReadOnlyList<string> Names)? PickedFor(ActionKind kind)
    {
        if (UnderARun())
        {
            return null;
        }

        var rows = _picked();
        var names = Picking.Names(rows);

        if (names.Count == 0)
        {
            return null;
        }

        // UX-GUI-003: the core would refuse every one of them anyway, and the sheet would be a plan of nothing.
        if (Picking.OnlyDrivers(rows))
        {
            _model.Says.CouldNotDo(Texts.Of("gui.action.onlyDrivers"));

            return null;
        }

        if (names.Count > 1 && WhyNot.OneAtATime(kind) is { } reason)
        {
            _model.Says.CouldNotDo(reason);

            return null;
        }

        return (rows, names);
    }

    /// <summary>
    /// Whether a plan is being carried out, said on the status line - G-1, argued at Planned.CanClose. The sheet
    /// would refuse a new plan anyway, and this says so where a menu item can say anything at all.
    /// </summary>
    private bool UnderARun()
    {
        if (!_model.Planned.Busy)
        {
            return false;
        }

        _model.Says.CouldNotDo(Texts.Of("gui.plan.blocked.running"));

        return true;
    }

    /// <summary>
    /// What a person calls the one entry an ask is about, beside its name and never instead of it: the title then
    /// reads "Performance Logs and Alerts" rather than "pla", with the internal name under it. Nothing over several.
    ///
    /// <b>Looked up over every row the window holds</b> rather than carried: a card is pressed from the Tools page and
    /// an assistant asks from outside, where the list may be narrowed to anything. An entry that has gone since gives
    /// nothing, and the title falls back to the internal name.
    /// </summary>
    private string? Label(BulkAction asked) => asked.ServiceNames.Count == 1 ? _model.RowOf(asked.ServiceNames[0])?.DisplayName : null;
}
