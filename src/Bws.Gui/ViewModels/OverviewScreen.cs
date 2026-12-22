namespace Bws.Gui.ViewModels;

/// <summary>
/// The machine overview: whether it is on screen and what it says - `G`.
///
/// <b>IT REPLACES THE LIST RATHER THAN SITTING OVER IT - owner's decision, 2026-08-25.</b> The
/// specification asks for, translated, "not a raw alphabetical list but a short summary", and a band
/// above the list is still a list as the first thing on screen. The list is behind it and comes
/// back the moment anybody asks a question.
///
/// <b>AND THERE IS A WAY BACK, WHICH THE SPECIFICATION DOES NOT MENTION AND WHICH IT NEEDS.</b> The
/// preferences file is written when the window closes, so without one this screen would appear once
/// in the life of a profile - and the person it is written for is an administrator opening the tool
/// on their twentieth unknown server, who wants it every time.
///
/// <b>A view in the middle like the others</b> (<see cref="Middle"/>), and it knows nothing about them or about
/// the list. What asking one of its questions does to the list is <see cref="MainViewModel.Ask"/>.
/// </summary>
public sealed class OverviewScreen : Observable, IMiddleView
{
    private readonly Func<IReadOnlyList<EntryRow>> _rows;
    private readonly Func<bool> _counted;
    private bool _showing;

    /// <param name="rows">Every row the window holds, whatever the list shows of them.</param>
    /// <param name="counted">
    /// Whether a reading has ever arrived. It keeps this screen from claiming zero before the window has read
    /// anything (backlog 263): it opens in the window's constructor, while the first reading is still out.
    /// </param>
    internal OverviewScreen(Func<IReadOnlyList<EntryRow>> rows, Func<bool> counted)
    {
        _rows = rows;
        _counted = counted;
    }

    /// <summary>
    /// Whether the overview is on screen instead of the list.
    ///
    /// <b>Set by the window from the kept file at startup, and by a person before and after.</b> It
    /// is not read from anywhere inside this class, because "has this profile seen it" is a fact
    /// about a file and this class has never been allowed to know about one.
    /// </summary>
    public bool Showing
    {
        get => _showing;

        set
        {
            if (_showing == value)
            {
                return;
            }

            _showing = value;

            // The numbers are worked out when the screen appears rather than kept in step with the
            // machine. Measured: narrowing costs 0.42-2.25 ms over 810 entries and there are six of
            // them, so the whole screen is under 15 ms - and a screen recomputed once a second
            // would be six passes per tick for a panel nobody is looking at most of the time.
            Raise(nameof(Lines));
            Raise(nameof(Findings));
            Raise(nameof(Showing));
        }
    }

    /// <summary>
    /// What the overview says right now, worked out when it is asked for.
    ///
    /// <b>Against every row the window holds rather than against the scope</b>, and each line
    /// carries its own <c>!type:driver</c> instead - see <see cref="Overview.Of"/>. The
    /// scope is a state somebody can have moved before opening this, and a summary of the machine
    /// that changed depending on which tab was last clicked would be a summary of a tab.
    /// </summary>
    public IReadOnlyList<OverviewLine> Lines => _showing ? Overview.Of(_rows(), _counted()) : [];

    /// <summary>
    /// The same lines as <see cref="Lines"/>, grouped the way the screen draws them - each
    /// headline number holding the qualifications written under it.
    ///
    /// <b>The panel binds to this and the guards read <see cref="Lines"/>, and that is on
    /// purpose.</b> This is a projection of that list rather than a second answer, so a test asking
    /// what the screen counts and a card drawing it cannot come apart - see <see cref="Overview.Findings"/>.
    /// </summary>
    public IReadOnlyList<OverviewFinding> Findings => Overview.Findings(Lines);

    /// <summary>The number `G` promises and this build cannot count - <see cref="Overview.Missing"/>.</summary>
    public string Missing => Overview.Missing;

    /// <inheritdoc />
    MiddleView IMiddleView.Stands => _showing ? MiddleView.Overview : MiddleView.List;

    /// <summary>
    /// Counts the machine again after a full reading, while the screen is up.
    ///
    /// <b>THE LISTING ARRIVES AFTER THE WINDOW DOES.</b> The screen is asked for in the window's constructor and
    /// the first reading is still out then, so without this every number on it is zero and stays zero. Found by
    /// opening the window rather than by reasoning - six zeroes on a machine with 798 entries.
    ///
    /// <b>ON A FULL READING RATHER THAN ON EVERY TICK</b>, which is the same restraint `A10` puts on the
    /// list itself. The cheap reading moves a status once a second, and rebuilding six buttons
    /// under somebody's pointer to change one of them is the shape that rule exists to prevent.
    /// </summary>
    internal void CountAgain()
    {
        if (_showing)
        {
            Raise(nameof(Lines));
            Raise(nameof(Findings));
        }
    }

    /// <inheritdoc />
    bool IMiddleView.PutAway()
    {
        var was = _showing;
        Showing = false;

        return was;
    }
}
