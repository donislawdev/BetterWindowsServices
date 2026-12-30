using System.Windows;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>What a hand-over needs from the list and the box of the window on screen.</summary>
/// <param name="Picked">The rows picked now.</param>
/// <param name="PickAgain">Picks the rows of these entries and answers how many it found.</param>
/// <param name="Held">Whether the pointer or the keyboard is in the list.</param>
/// <param name="CommitTheBox">Hands the model what the box says now, rather than after the pause that ends typing.</param>
internal sealed record HeldOnScreen(Func<IEnumerable<EntryRow>> Picked, Func<HashSet<string>, int> PickAgain, Func<bool> Held, Action CommitTheBox);

/// <summary>
/// Restarting as administrator without starting again from nothing - UX-GUI-004 (c).
///
/// <b>Two halves in one file because they are one agreement.</b> The window without rights writes down what it was
/// showing just before it starts its replacement, and the replacement reads that back after its first look at the
/// machine. <see cref="HandOver"/> holds what crosses and why it is read as hostile - this is where a window puts it
/// and takes it from.
/// </summary>
internal sealed class HandingOver(MainViewModel model, PlanDoors plans, ProposalDoor proposals, HeldOnScreen screen)
{
    /// <summary>What starts the program again. A test puts its own here, because the real one asks for rights.</summary>
    internal Func<IReadOnlyList<string>, string?> StartsAgain { get; set; } = Elevation.Restart;

    /// <summary>
    /// What the window this one replaced was showing, if it handed anything over, and then what an assistant asked for -
    /// last, so that its plan is what the person ends up looking at. After the first reading, because the names these
    /// carry are matched against the rows.
    /// </summary>
    internal async Task TakeWhatArrived()
    {
        if (Application.Current is App { HandedOver: var handed, Proposed: var asked })
        {
            await TakeOverAsync(handed.Carried, handed.Refused).ConfigureAwait(true);
            await proposals.Take(asked.Proposed, asked.Refused, before: handed.Carried?.Allowed).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// What this window would hand to the one that replaces it, read from the screen now. Internal
    /// for a guard, because the button that uses it may never be pressed in a test - a press is a
    /// UAC prompt and a closed host.
    /// </summary>
    internal HandOver Now()
    {
        // WHAT IS IN THE BOX RATHER THAN WHAT THE MODEL HAS HEARD SO FAR - G-9 of the external
        // stability report. The box hands its text over 400 ms after the last key, so a restart
        // pressed straight after typing would carry the query from before the last few characters.
        screen.CommitTheBox();

        // A plan an assistant asked for travels beside this in its own argument, so here it is only the names.
        var proposed = proposals.Now;
        var open = model.Planned.Showing && proposed is null ? plans.Behind : null;
        var named = proposed?.Action ?? (open is { ByName: true } ? open.Action : null);

        return new()
        {
            Scope = model.Scope,
            Query = model.QueryText,
            Picked = named is not null ? [.. named.ServiceNames] : [.. screen.Picked().Select(row => row.ServiceName)],
            Asked = open?.Action.Kind,
            To = open?.Action.To,
            AlsoStop = open?.Action.AlsoStop == true,
            Dependents = open?.Action.IncludeDependents == true,
            Allowed = proposals.Allowed
        };
    }

    /// <summary>
    /// Puts back what the window this one replaced was showing, after the first reading - the rows
    /// to match names against do not exist before it.
    ///
    /// <b>The plan is asked for again, never carried</b>, and asked through the same door a press
    /// uses, so everything a press would be refused - drivers alone, a forcing ask over several - is
    /// refused here as well. Nothing is carried out: the person still presses, and a forcing plan
    /// still wants the name typed.
    ///
    /// <b>What could not come back is said</b> - a refused hand-over, a selection too large to carry,
    /// picked entries no longer in the list. A person who restarted expects their work, and a window
    /// quietly showing less would look like the whole of it (rule 8).
    /// </summary>
    internal async Task TakeOverAsync(HandOver? carried, bool refused)
    {
        if (refused)
        {
            model.Says.AboutTheHandOver(Texts.Of("gui.handOver.refused"));
        }

        if (carried is null)
        {
            return;
        }

        // THE HOLD IS LET GO FOR THE LENGTH OF THE TAKE-OVER - G-7 of the external stability report.
        // A new window very often opens under the pointer, and the list then refuses to rearrange
        // itself (`A10`) - so the scope and the query below changed nothing on screen and the picks
        // were looked for among the rows of the list the window opened on. This is the window's
        // first content rather than a list moving under somebody's hand, which is what the hold is for.
        model.Interacting = false;

        model.OverviewScreen.Showing = false;
        model.Scope = carried.Scope;
        model.QueryText = carried.Query;

        if (carried.PickedLeftBehind)
        {
            model.Says.AboutTheHandOver(Texts.Of("gui.handOver.pickedLeftBehind"));
        }

        if (carried.QueryLeftBehind)
        {
            model.Says.AboutTheHandOver(Texts.Of("gui.handOver.queryLeftBehind"));
        }

        var wanted = new HashSet<string>(carried.Picked, StringComparer.OrdinalIgnoreCase);
        var found = screen.PickAgain(wanted);
        var gone = wanted.Count - found;

        // And back to whatever the pointer and the keyboard say now, the way ListReleased asks.
        model.Interacting = screen.Held();

        if (gone > 0)
        {
            model.Says.AboutTheHandOver(gone == 1
                ? Texts.Of("gui.handOver.gone.one", gone)
                : Texts.Of("gui.handOver.gone.many", gone));
        }

        if (found > 0 && carried.Asked is { } kind)
        {
            await plans.Preview(kind, carried.To, carried.AlsoStop, carried.Dependents).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Starts this program again with the rights this session does not have. True when the window that asked should close.
    ///
    /// <b>The order is the decision.</b> The new session is on its way before this one goes, so a person who answers no to
    /// the prompt still has the window they had - which is why the answer is read rather than assumed.
    ///
    /// <b>Nothing about starting a process is here</b>, and that is not tidiness: Elevation.cs is one of the two files in
    /// this product allowed to name one, held by a guard that reads the sources.
    /// </summary>
    /// <param name="kept">The layout of the columns, written before the other window reads it.</param>
    /// <param name="columns">The columns as they are.</param>
    /// <param name="also">What else this window was started with and the other one needs.</param>
    internal bool Replaced(KeptColumns? kept, IColumnsOnScreen columns, params IReadOnlyList<string> also)
    {
        IReadOnlyList<string> handOver = [.. also, .. proposals.CarriedBy(Now())];

        // THE LAYOUT GOES ON DISK BEFORE THE REPLACEMENT EXISTS, AND NOTHING AFTERWARDS - G-7 of the external stability
        // report. The replacement reads the same file while this window closes, and until 2026-10-05 the write on Closing
        // raced that read. Written here, the read finds a finished file, and Leave stops the closing write - nobody can
        // move a column in between. A refused write does not stop this one, where it stops the language restart:
        // SettingsDoor.Restart says why the two differ.
        kept?.KeepNow(columns, model.Says);

        if (StartsAgain(handOver) is { } trouble)
        {
            model.Says.CouldNotDo(trouble);

            return false;
        }

        kept?.Leave();

        return true;
    }
}
