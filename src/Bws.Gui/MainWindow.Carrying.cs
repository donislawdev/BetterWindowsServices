using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Gui;

/// <summary>
/// Carrying out a plan, as this window does it - <see cref="RunKeeper"/>, which the new window shares - and the one
/// thing only a window can do about a run: refuse to close under it.
/// </summary>
public partial class MainWindow
{
    private readonly RunKeeper _run;

    /// <summary>How a plan is carried out, unless somebody handed this window another way - <see cref="RunKeeper.CarriedOutBy"/>.</summary>
    internal Func<BulkPlan, TimeSpan, CancellationToken, CancellationToken, Action<PlanStep, int>, AccountPassword?, Task<BulkRun>> CarriedOutBy
    {
        get => _run.CarriedOutBy;
        init => _run.CarriedOutBy = value;
    }

    /// <summary>Carries out the plan on screen - <see cref="RunKeeper.CarryOut"/>.</summary>
    internal Task<bool> CarryOut() => _run.CarryOut();

    /// <summary>Hands this window a run it did not start, for a test - <see cref="RunKeeper.TakeThisAsARun"/>.</summary>
    internal void TakeThisAsARun(Task running, CancellationTokenSource stopping) => _run.TakeThisAsARun(running, stopping);

    /// <summary>
    /// The window refuses to disappear while it is half way through changing a machine.
    ///
    /// <b>THE STATE (T) OF RULE 10, AND THE ONE THIS PROJECT HAS ALREADY PAID FOR ONCE.</b> WPF
    /// ends the process when the last window closes, so without this a run interrupted by somebody
    /// reaching for the corner of the window leaves a cascade switched off and prints nothing at
    /// all - which is exactly what two presses of Ctrl+C used to do in the command line, found by a
    /// run on a virtual machine rather than by thinking about it.
    ///
    /// So the close is refused ONCE, the run is asked to stop, and the close is asked for again
    /// when it has. The steps that give back what earlier steps took still run, because that is what
    /// asking to stop means here - the same first level the command line offers.
    ///
    /// <b>AND THE SHEET SAYS SO, SINCE 2026-09-30 - backlog 497.</b> Until then this asked the first
    /// level and waited with nothing on the screen changing, and since the step limit counts time
    /// without progress, an entry reporting progress forever made that wait endless - the window
    /// could only be ended from the task manager. The close now goes through the same door as the
    /// Interrupt button, so the sheet shows the first level asked, says the window will close when
    /// the run has ended, and offers the second level on the sheet after the same wait. A second
    /// reach for the corner is not the second level - that is the same double-press Underway guards
    /// against on the button.
    /// </summary>
    protected override async void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_run.InFlight is not { } running)
        {
            base.OnClosing(e);

            return;
        }

        // BASE IS NOT CALLED ON THE REFUSED ATTEMPT, SINCE 2026-09-03 - backlog 308(e). Calling it
        // is what raises the Closing event, and the column layout is written from a handler on that
        // event - so a close refused half way through a run wrote the file, and the close that
        // followed wrote it again. Two writes of one layout, one of them while the window is not
        // going anywhere, and both through a path that has nowhere to report a failure.
        //
        // Skipping it here is the ordinary shape of a cancelled close rather than a shortcut: the
        // event means "this window is closing", and after this line it is not.
        e.Cancel = true;
        _run.AskToStop(closing: true);

        await running.ConfigureAwait(true);

        // The run is over, so the check above lets it through this time.
        Close();
    }
}
