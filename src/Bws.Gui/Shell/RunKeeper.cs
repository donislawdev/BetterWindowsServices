using System.Windows.Threading;
using Bws.Core.Planning;
using Bws.Core;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The run of a plan as a window sees it: the task, the two ways to stop it and what is asked again when it is over.
///
/// <b>Apart from the window since 2026-12-30</b>, when a second window needed the same thing. A second copy of the
/// one method that changes machines is the copy nobody would notice falling behind.
///
/// <b>What is deliberately NOT here: anything that decides what a run will do.</b> Cascade, order, warnings and
/// refusals are worked out in the core before a preview is drawn, and the writer is constructed in
/// <see cref="Carrying"/>, which is on the short list <c>PlanOnlyGuards</c> keeps. This holds a task, a token, and
/// what a window has to know to refuse to close half way.
/// </summary>
/// <param name="model">What the run reads the plan from and reports to.</param>
/// <param name="reported">What happens on screen once a report stands on the sheet - the keyboard goes to its button.</param>
internal sealed class RunKeeper(MainViewModel model, Action reported)
{
    /// <summary>
    /// The run that is happening, while one is, so that closing the window can wait for it.
    ///
    /// <b>Held rather than started and forgotten, which is what BackgroundWorkGuards is about</b> -
    /// and here it buys something specific rather than tidiness: without it, closing the window
    /// during a run ends the process, and this is the tool that leaves half a cascade switched off.
    /// The command line has three levels of Ctrl+C for that failure, found on a virtual machine
    /// rather than by reasoning.
    /// </summary>
    private Task? _running;

    /// <summary>Asks the run in progress to stop before its next step. Null when none is.</summary>
    private CancellationTokenSource? _stopping;

    /// <summary>
    /// Asks the run in progress to stop altogether and put nothing back - the second level, since
    /// 2026-09-30 (backlog 497). Null when none is. Cancelled only when Underway agrees.
    /// </summary>
    private CancellationTokenSource? _abandoning;

    /// <summary>The run a window has to wait for before it may close, and nothing when none is going.</summary>
    internal Task? InFlight => _running is { IsCompleted: false } running ? running : null;

    /// <summary>
    /// How a plan is carried out: <see cref="Carrying.Out"/>, unless somebody handed this window
    /// another way.
    ///
    /// <b>PRODUCTION CODE THAT EXISTS FOR A TEST, WHICH IS A COST RATHER THAN A PATTERN - the same
    /// trade <see cref="TakeThisAsARun"/> was taken on and the same argument for taking it.</b>
    /// What it buys is the failure path of the one method in this window that changes machines.
    /// Until 2026-09-03 nothing could execute it at all: reaching it needs a run that throws, the
    /// only run this window could start was a real one against a real manager, and a test suite
    /// that started one would stop services on whatever machine ran it. So the repair backlog 298
    /// asked for would have shipped with a green suite that had never been down that road.
    ///
    /// <b>It takes a plan and hands back a report, and that narrowness is the whole safety
    /// argument.</b> Nothing here can become a road to a write that skips a plan - which is what
    /// `PlanOnlyGuards` exists to prevent - because a plan is the first thing it is given. The
    /// writer is still built in exactly one place, <see cref="Carrying"/>, and that guard reads
    /// the sources for the construction rather than for a call.
    ///
    /// <b>Set while a window is being built and never after</b>, so a run cannot be swapped out from under one that is
    /// already using it. The window's own property is init only, which is what holds that.
    /// </summary>
    internal Func<BulkPlan, TimeSpan, CancellationToken, CancellationToken, Action<PlanStep, int>, AccountPassword?, Task<BulkRun>> CarriedOutBy
    {
        get;
        set;
    } = Carrying.Out;

    /// <summary>
    /// Carries out the plan on screen, off the drawing thread, and shows what came of it.
    ///
    /// <b>Not the panel and not the view model, and each of the three
    /// reasons is a different one.</b> The panel must not reach for a manager, or rule 1 would have
    /// two composition points instead of one. The view model must not either, or it becomes a class
    /// no test can call without touching a machine. And the token has to outlive the button press,
    /// because closing the window uses it too.
    ///
    /// <b>Asked again here rather than trusted from the button being live.</b> A disabled button is
    /// a statement about pixels, and the press that matters is the one arriving while a run is
    /// already going - from a second click, or from the keyboard, at the moment the first one has
    /// not yet reached the screen.
    ///
    /// <b>And the run itself is asked about, not only the panel, since 2026-09-29</b> - G-1 of the
    /// external stability report. Until then the panel could be put away mid-run, which lowered the
    /// flag this reads, and a second run started beside the first. The panel now refuses that
    /// (Planned.CanClose), and this refuses independently, because the fields below belong to ONE
    /// run and a second one would overwrite them.
    /// </summary>
    internal async Task<bool> CarryOut()
    {
        if (_running is { IsCompleted: false } || !model.Planned.CanCarryOut || model.Planned.Plan is not { } plan)
        {
            return false;
        }

        using var stopping = new CancellationTokenSource();
        using var abandoning = new CancellationTokenSource();

        // THE PASSWORD OF AN ACCOUNT FORM, TAKEN BEFORE THE SHEET BECOMES A RECORD - the form leaves the sheet the
        // moment the run starts. Wiped when this method ends, whatever the run did (AccountPassword).
        using var password = model.Planned.Question?.Account?.Password();

        _stopping = stopping;
        _abandoning = abandoning;

        var watching = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        // The same tick moves the clock on the line and offers the second level once it is due.
        watching.Tick += (_, _) => model.Planned.Underway.Tick();

        // What the run came back with, and nothing for as long as it has not.
        BulkRun? ran = null;

        try
        {
            // INSIDE THE TRY RATHER THAN ABOVE IT, so that the finally covers every line that has
            // told the panel anything. Two statements outside it was two statements whose failure
            // left the panel saying a run was under way with nothing to end it.
            model.Planned.Starting();

            // A SECOND HAND ON THE LINE UNDER THE PLAN. `docs/11` section 7 asks for progress above
            // ten seconds, and until 2026-09-09 the line said which step was happening and nothing
            // about how long it had been happening - so a stop fifty seconds into its ceiling and
            // one two seconds in read identically.
            //
            // THE TIMER LIVES HERE AND NOT IN THE PANEL, which is the same division everything else
            // in this file makes: a DispatcherTimer in a view model is a view model no test can
            // build without a dispatcher, and what it would be testing is WPF's clock. The panel
            // owns what the line SAYS - Planned.Tick - and this owns when it is asked.
            watching.Start();

            // ON THE INTERFACE THREAD, WHICH IS WHAT MAKES THE LINE BELOW SAFE. Progress<T> takes
            // the context it is built on and posts back to it, so the steps arriving from a worker
            // thread reach a bound property here rather than there. Built per run rather than kept,
            // because building it anywhere else would capture whatever thread happened to be there.
            var announce = new Progress<(PlanStep Step, int Number)>(
                what => model.Planned.Underway.Announce(what.Step, what.Number));

            // THE CEILING COMES FROM THE PANEL RATHER THAN FROM A CONSTANT, SINCE 2026-09-09 -
            // backlog 330. Read here, at the press, rather than held anywhere: the box is on the
            // sheet in front of somebody and what they last typed into it is what they meant.
            var running = CarriedOutBy(
                plan,
                TimeSpan.FromSeconds(model.Planned.Waiting),
                stopping.Token,
                abandoning.Token,
                (step, number) => ((IProgress<(PlanStep, int)>)announce).Report((step, number)),
                password);

            _running = running;

            ran = await running.ConfigureAwait(true);
            model.Planned.Finished(ran);
        }
        catch (InvalidOperationException refusal) when (ran is null)
        {
            // ONLY WHILE THERE IS NO RUN TO REPORT. Once there is, what throws is a sentence of its report, and
            // answering it with an empty run would say nothing was done to services that were stopped a moment ago.
            //
            // The one this path documents: a plan with problems, which CanCarryOut should already
            // have refused. Said out loud rather than swallowed - and rather than left to end the
            // process, because a tool that changes services and then vanishes is the worst way to
            // learn that something was wrong with the plan.
            model.Planned.Finished(new BulkRun { Plan = plan, Runs = [] });
            model.Says.CouldNotDo(refusal.Message);

            return false;
        }
        finally
        {
            watching.Stop();

            _running = null;
            _stopping = null;
            _abandoning = null;

            // AND THE PANEL STOPS SAYING A RUN IS UNDER WAY, WHICH UNTIL 2026-09-03 ONLY THE TWO
            // ENDINGS ABOVE DID - backlog 298. Both of them go through Finished, so anything else
            // thrown between Starting and here left the flag raised: the button dead, the tooltip
            // explaining that a run is in progress, and the step name of whatever was happening
            // when it stopped. The exception itself is deliberately NOT caught - it carries on to
            // the window's own net, which puts the sentence in the status line, and a catch here
            // would take that away in exchange for nothing.
            //
            // A no-op on every ordinary path, because Finished has already lowered the flag.
            model.Planned.NoLongerRunning();

            // AND THE KEYBOARD GOES TO THE BUTTON THAT CLOSES THE REPORT, since 2026-11-16. The
            // button pressed to start the run greyed under the keyboard, and a control that greys
            // hands the keyboard to the window rather than to anything near it - `docs/10` trap 35 -
            // so after a run Enter did nothing at all.
            if (model.Planned.HasResult)
            {
                reported();
            }

            // Whatever moved, moved. Asking now rather than waiting up to a second means the list
            // agrees with the panel by the time somebody looks up from it. KEEPING what is known about
            // files since 2026-09-29 - the plan wrote none, `ADR-13`.
            //
            // HERE BECAUSE IT FOLLOWS FROM THE RUN, not from its report: a sentence that could not be written
            // leaves the services just as changed. And here rather than in the try, where an exception from
            // refreshing the list would land in the catch meant for a refused plan. One thrown here goes to
            // the window's own net and the report stays. The fields above are cleared first, so the run is
            // over before the list is asked again.
            if (ran is not null)
            {
                await model.LoadKeepingAsync().ConfigureAwait(true);
            }
        }

        return true;
    }

    /// <summary>
    /// Hands this a run it did not start.
    ///
    /// <b>PRODUCTION CODE THAT EXISTS FOR A TEST, WHICH IS A COST RATHER THAN A PATTERN - the
    /// owner's decision of 2026-08-19.</b> It was taken because the alternative was two behaviours
    /// with no guard at all: the refusal to close half way through changing a machine, which is the
    /// state (T) this project has already paid for once, and whether pressing the interrupt reaches
    /// the run rather than only appearing on screen. Both need a run in flight, and the only run
    /// this window can start is a real one against a real manager - which a test suite must never
    /// do, because it would stop services on whatever machine ran it.
    ///
    /// <b>IT TAKES A TASK AND A TOKEN SOURCE, AND NOTHING THAT COULD BECOME A RUN, and that
    /// narrowness is the whole safety argument.</b> No plan, no runner, nothing able to construct a
    /// writer - so this cannot grow into a second road to a write that skips a plan, which is what
    /// `PlanOnlyGuards` exists to prevent. Whatever arrives here has been started by somebody else
    /// or never completes at all, and this window only ever waits on it.
    ///
    /// <b>The precedent is a day old and is the same shape.</b> <see cref="ViewModels.Planned"/>
    /// takes its elevation from outside rather than asking the session, because a test on an
    /// elevated machine would otherwise pass without the code doing anything. Here the reason is
    /// the mirror of that one: a test cannot produce the state at all, rather than always producing
    /// the same one.
    /// </summary>
    internal void TakeThisAsARun(Task running, CancellationTokenSource stopping)
    {
        _running = running;
        _stopping = stopping;
    }

    /// <summary>
    /// Asks the run in flight to stop before its next step, and does nothing when there is none. The steps giving back
    /// what earlier ones took still run.
    ///
    /// <b>Asked whatever the sheet says</b> - the test seam hands this runs with the sheet idle, and stopping a run must
    /// never depend on a picture of it. Not async: cancelling is instant, and the waiting belongs to whoever is awaiting
    /// the run.
    /// </summary>
    /// <param name="closing">Whether the window is closing, which the sheet then says.</param>
    internal void AskToStop(bool closing = false)
    {
        model.Planned.Underway.Interrupt(closing);
        _stopping?.Cancel();
    }

    /// <summary>
    /// The second level, since 2026-09-30 (backlog 497): stop watching and put nothing back. Asked only when Underway
    /// agrees, which is the whole of what keeps a press nobody meant from leaving a machine with nothing put back.
    /// </summary>
    internal void LeaveTheRestUndone()
    {
        if (model.Planned.Underway.Abandon())
        {
            _abandoning?.Cancel();
        }
    }
}
