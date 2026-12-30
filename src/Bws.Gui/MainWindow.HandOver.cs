namespace Bws.Gui;

/// <summary>
/// The first look at the machine, and this window's side of <see cref="HandingOver"/>, which the new window shares.
/// </summary>
public partial class MainWindow
{
    private readonly HandingOver _handing;

    private HeldOnScreen WhatIsHeld() =>
        new(PickedRows, PickAgain, () => Entries.IsMouseOver || Entries.IsKeyboardFocusWithin, Search.Commit);

    /// <summary>
    /// The first reading, and everything that has to wait for it. Out of the constructor since
    /// 2026-09-23, when the hand-over joined it and the shape guard counted the constructor among
    /// the methods standing near the ceiling of length.
    /// </summary>
    private async Task FirstLook()
    {
        await _model.LoadAsync().ConfigureAwait(true);

        // AFTER THE FIRST READING AND NOT BEFORE IT. The order somebody left the list in is handed
        // to the view that holds the rows, and until this line has run there are no rows and no
        // view - so an order applied while the columns were being built would be dropped without a
        // word.
        SortAsKept();

        await _handing.TakeWhatArrived().ConfigureAwait(true);

        // ONLY IF SOMEBODY CAN SEE IT - a window started minimised reads the machine once and waits
        // to be looked at, and coming back starts the timer with a tick (WatchWhileSeen).
        _looked = true;

        if (Seen)
        {
            _timer.Start();
        }
    }

    /// <summary>What this window would hand to the one that replaces it - <see cref="HandingOver.Now"/>.</summary>
    internal HandOver HandOverNow() => _handing.Now();

    /// <summary>Puts back what the window this one replaced was showing - <see cref="HandingOver.TakeOverAsync"/>.</summary>
    internal Task TakeOverAsync(HandOver? carried, bool refused) => _handing.TakeOverAsync(carried, refused);

    /// <summary>
    /// Picks the rows whose manager's name was handed over and answers how many it found. Names and
    /// not display names, `ADR-14`, compared the way the manager compares them - without case.
    /// </summary>
    private int PickAgain(HashSet<string> wanted)
    {
        var found = 0;

        Entries.UnselectAll();

        foreach (var row in _model.Rows.Where(row => wanted.Contains(row.ServiceName)))
        {
            Entries.SelectedItems.Add(row);
            found++;
        }

        return found;
    }
}
