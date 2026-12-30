using System.Windows;
using System.Windows.Threading;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// Keeps the list as fresh as the machine while somebody looks at it, and leaves the machine alone while nobody does,
/// while somebody types and while somebody moves the list.
///
/// <b>Apart from the window since 2026-12-30</b>, when a second window needed the same thing. The measurements beside
/// each number were made on the window of 0.7.0.
/// </summary>
internal sealed class MachineWatch
{
    /// <summary>
    /// How often the machine is asked what moved.
    ///
    /// Measured before choosing it: the cheap reading cost 13-22 ms over 810 entries against 423-500 ms for a full one,
    /// so asking every second spends under two per cent of one processor. Still true on 2026-09-28: a median of 13.6 ms
    /// over an hour of ticks on 797 entries, against 107-113 ms for a full reading as it now runs. A slower tick would be
    /// cheaper and would also be a window that tells you about a service three seconds after you stopped it, which is
    /// the habit `A10` exists to break.
    /// </summary>
    private static readonly TimeSpan AskEvery = TimeSpan.FromSeconds(1);

    /// <summary>
    /// How long after the last keystroke the machine is read again, and how long the box waits before it narrows the list.
    ///
    /// <b>MEASURED RATHER THAN CHOSEN, on 2026-08-19, with real keys at a real pace.</b> The first character of a search
    /// echoed in 105 ms, the second in 88 and the third in 61, dropping to 7-8 once the query left one row - so the cost
    /// is not the query, it is how many rows are LEFT, and every search starts with the expensive ones. What the wait
    /// fixes is the ECHO: Nielsen puts typing under 50 ms to feel like direct manipulation.
    ///
    /// <b>FOUR HUNDRED, AND THE FIRST ANSWER WAS A HUNDRED AND FIFTY, WHICH WAS WORSE THAN NONE.</b> A person typing at
    /// 200 ms a character and a delay of 150 collide by arithmetic: the filter starts 150 ms after a character, and the
    /// NEXT one arrives 50 ms into it and queues behind it. So the rule is not "short enough to feel live", it is
    /// <b>longer than the gap between two keystrokes</b>.
    ///
    /// <b>THE WAITING ITSELF IS Binding.Delay IN THE MARKUP</b>, which defers the source and never touches what is in the
    /// box. A version that pushed the box into the model from a timer lost three keystrokes out of 248, because a two way
    /// binding then writes the SOURCE back over what was typed meanwhile. <b>So this number and the one in the markup have
    /// to agree</b>, and what is left of it here is the one question a binding cannot answer - whether somebody is typing.
    /// </summary>
    private static readonly TimeSpan AfterTyping = TimeSpan.FromMilliseconds(400);

    /// <summary>
    /// How long after the last scroll. Shorter than typing's, because the two gestures end differently: keystrokes arrive
    /// in a series with gaps of their own, and a wheel stops dead.
    /// </summary>
    private static readonly TimeSpan AfterScrolling = TimeSpan.FromMilliseconds(250);

    private readonly Window _window;
    private readonly MainViewModel _model;
    private readonly DispatcherTimer _asking;
    private readonly DispatcherTimer _typing = Pause(AfterTyping);
    private readonly DispatcherTimer _scrolling = Pause(AfterScrolling);
    private bool _looked;

    /// <summary>Follows a window that is being built: whether it is seen, and when it goes.</summary>
    internal MachineWatch(Window window, MainViewModel model)
    {
        ArgumentNullException.ThrowIfNull(window);

        _window = window;
        _model = model;

        // On the interface thread by design. The tick itself does nothing but start a reading that runs elsewhere, and
        // having it arrive here means nothing from a worker thread ever touches what is on screen - `docs/06`, part 4.
        _asking = new DispatcherTimer(DispatcherPriority.Background) { Interval = AskEvery };
        _asking.Tick += async (_, _) => await Tick().ConfigureAwait(true);

        window.IsVisibleChanged += async (_, _) => await WhileSeen().ConfigureAwait(true);
        window.StateChanged += async (_, _) => await WhileSeen().ConfigureAwait(true);
        window.Closed += (_, _) => Gone();
    }

    /// <summary>Whether the machine is being left alone right now because somebody is moving the list.</summary>
    internal bool HoldingForScroll => _scrolling.IsEnabled;

    /// <summary>Whether anybody can see the window - shown and not minimised.</summary>
    private bool Seen => _window.IsVisible && _window.WindowState != WindowState.Minimized;

    /// <summary>
    /// The first reading is done, so the asking begins - only if somebody can see it. A window started minimised reads the
    /// machine once and waits to be looked at, and coming back starts the timer with a tick.
    /// </summary>
    internal void Looked()
    {
        _looked = true;

        if (Seen)
        {
            _asking.Start();
        }
    }

    /// <summary>
    /// Somebody typed. Restarted rather than left running, which is what makes it a burst rather than a metronome: seven
    /// characters typed quickly narrow the list once.
    /// </summary>
    internal void Typed() => Again(_typing);

    /// <summary>
    /// Somebody moved the list, so leave the machine alone until they stop.
    ///
    /// <b>A MOVE OF ZERO IS NOT A MOVE, AND THIS TEST IS THE WHOLE SAFETY OF THE FEATURE.</b> A list also reports when its
    /// EXTENT changes under rows that have not moved, which is exactly what a refresh does when the machine gains or loses
    /// an entry. Without this, a refresh would start the timer that suppresses refreshes, and the list would stop updating
    /// itself for as long as it was on screen, silently, with every row still showing something true.
    ///
    /// <b>Why it is not `A10`, which already holds the list.</b> That rule holds the ORDER of the rows, and it holds it by
    /// working the rearrangement out and then refusing to apply it. This skips the whole of that rather than paying for it
    /// and discarding it. The cost is stated rather than hidden: cells stop being refreshed for the length of a gesture and
    /// a quarter second after it.
    /// </summary>
    internal void Moved(double vertical, double horizontal)
    {
        if (vertical != 0 || horizontal != 0)
        {
            Again(_scrolling);
        }
    }

    /// <summary>
    /// The asking runs while the window is seen and stops while it is not. A window minimised for an afternoon has no
    /// business asking the manager anything - and on a machine whose list of entries changed, a tick does a full reading,
    /// second phase included.
    ///
    /// <b>Two events lead here, and until 2026-09-28 there was one</b> - backlog 467. WPF leaves IsVisible true on a
    /// minimised window: measured with tools/perf-probe/window-idle.ps1 -Minimised, 375 ms of processor in 36 s.
    ///
    /// <b>Coming back asks at once rather than a second later</b>, because the list on screen is what the machine looked
    /// like when the window went away. <b>Not before the first reading</b>, which starts the timer itself when it is done:
    /// a tick there would begin a full reading of its own and the first look, finding a reading out, would return without
    /// sorting what arrives.
    /// </summary>
    private async Task WhileSeen()
    {
        if (!Seen)
        {
            _asking.Stop();

            return;
        }

        if (!_looked || _asking.IsEnabled)
        {
            return;
        }

        _asking.Start();

        await Tick().ConfigureAwait(true);
    }

    private async Task Tick()
    {
        // NOT WHILE SOMEBODY IS MID-WORD OR MID-GESTURE, AND THIS IS A MEASUREMENT RATHER THAN A COURTESY. On 2026-08-19
        // this tick queued the interface thread for 35 and 49 ms, twice in twelve seconds - the signature of a
        // once-a-second timer. It is cheap most of the time and expensive when the machine actually moved, and a person
        // typing at five characters a second meets it constantly.
        //
        // NOT DONE BY HOLDING THE LIST, WHICH WAS THE OBVIOUS VERSION AND IS WRONG. `A10`'s hold runs through
        // Holding.MayRearrange, and Apply asks the same question - so a window that held while somebody typed would refuse
        // the narrowing their own query asked for.
        if (_typing.IsEnabled || _scrolling.IsEnabled)
        {
            return;
        }

        // The fade runs on every tick rather than only when something moved, or the last thing to change would stay lit
        // until the next thing did.
        await _model.RefreshAsync().ConfigureAwait(true);
        _model.FadeHighlights();
    }

    /// <summary>
    /// The window has gone, so nothing goes on asking the machine anything for it. Two halves - backlog 300: stopping the
    /// timer says nothing to a reading already out, which would come back and rebuild rows for a window nobody can see.
    /// What it does not do is stop the work itself - <see cref="Readings.NoLongerWanted"/>.
    /// </summary>
    private void Gone()
    {
        _asking.Stop();
        _model.NoLongerWanted();
    }

    /// <summary>
    /// A timer that says "just now". IT STOPS ITSELF AND THAT IS THE WHOLE HANDLER: with nothing attached it would run for
    /// ever, IsEnabled would stay true after the first character somebody ever typed, and the window would have stopped
    /// refreshing itself permanently, quietly. Input priority, so that it ends beside the presses it is about.
    /// </summary>
    private static DispatcherTimer Pause(TimeSpan length)
    {
        var pause = new DispatcherTimer(DispatcherPriority.Input) { Interval = length };

        pause.Tick += (_, _) => pause.Stop();

        return pause;
    }

    /// <summary>
    /// Stopped before started rather than started twice, because a running DispatcherTimer keeps its original deadline when
    /// Start is called on it again - so a second gesture would be measured from the first one.
    /// </summary>
    private static void Again(DispatcherTimer pause)
    {
        pause.Stop();
        pause.Start();
    }
}
