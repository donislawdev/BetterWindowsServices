using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The menu on a row: which entries it acts on, and what each of its items does.
///
/// <b>Its own file since 2026-08-18, and the size ratchet is what asked - for the third time in this
/// window and the third time pointing at a real seam.</b> The rest of MainWindow is about the window
/// as a whole: what it is made of, where the keyboard goes, when the list may rearrange itself. This
/// is about one thing a person does to a set of rows. What opens a plan over them is <see cref="PlanDoors"/>.
///
/// <b>A partial class rather than a separate type, and the reason CHANGED on 2026-09-15.</b> Until
/// then every item was wired by a Click attribute in MainWindow.xaml, which the compiler resolves
/// against the window's own class - and that was the argument for a partial. The items are a list in
/// <see cref="RowMenu"/> now, built in code in the constructor, because the markup stood on the size
/// ratchet's ceiling and "Show details" needed two lines it did not have. What keeps this a partial
/// is what the items DO: every one of them reads the grid's selection, and the selection is the
/// window's to read.
///
/// <b>What is deliberately NOT here:</b> which rows are picked, which is read from the grid at the
/// moment somebody asks and never kept, and what a copy or a plan SAYS, which is decided in the view
/// models where it can be checked without opening a window.
/// </summary>
public partial class MainWindow
{
    /// <summary>Whether the last right click landed on a row. Read by the menu, set by the click.</summary>
    private bool _pointedAtARow;

    /// <summary>
    /// The row the last right click landed on, for the one item that acts on ONE row.
    ///
    /// <b>Kept between the click and the item, and that is the exception to "never kept" said out
    /// loud.</b> The copies and the previews read the selection, and a right click inside a
    /// selection of five keeps all five - correctly, that is what the selection is for. "Show
    /// details" shows one entry, and the one somebody pointed at is the only honest answer: the
    /// grid's SelectedItem is the anchor of the selection, which may be any of the five. Cleared
    /// on the keyboard route, where there is no pointer and the focused row is the selected row.
    /// </summary>
    private EntryRow? _pointedAt;

    /// <summary>
    /// Puts the pointer's own row under the menu before the menu opens.
    ///
    /// Without it the two copy items would copy whatever was selected EARLIER, so right
    /// clicking one row and getting another row's name - which is a wrong answer delivered
    /// confidently, the worst kind this product can give.
    ///
    /// Which row that is comes from <see cref="RowUnder"/>, which a double click asks as well -
    /// one answer to "what is under the pointer" rather than two that could disagree.
    /// </summary>
    private void PointAtRowBeforeMenu(object sender, MouseButtonEventArgs e)
    {
        var entry = RowUnder(e.OriginalSource);

        _pointedAtARow = entry is not null;
        _pointedAt = entry;

        if (entry is not null)
        {
            PointAt(entry);
        }
    }

    /// <summary>
    /// Puts one entry under the menu, and leaves a selection it is already part of alone.
    ///
    /// <b>A ROW ALREADY PICKED KEEPS THE WHOLE SELECTION, AND ONE OUTSIDE IT REPLACES IT.</b> Since
    /// the grid started taking more than one row this became the difference between a menu that acts
    /// on what somebody pointed at and one that acts on that PLUS whatever was highlighted earlier -
    /// the confidently wrong answer the handler above exists to prevent, arriving by the back door.
    /// Marking a row selected only ever ADDS.
    ///
    /// Right clicking inside a selection has to keep it, or there would be no way to reach the menu
    /// for five rows at once, which is what the selection is for. Every list in Windows works this
    /// way round.
    ///
    /// <b>Apart from the handler so that it can be checked at all, and on the ENTRY rather than on
    /// the row container.</b> A handler the framework calls is reachable only by clicking, and a
    /// container exists only for rows the grid has realised - so a test written against containers
    /// would be a test about scrolling.
    /// </summary>
    internal void PointAt(EntryRow entry)
    {
        if (Entries.SelectedItems.Contains(entry))
        {
            return;
        }

        // ONE LINE, AND THE SECOND WAS MEASURED AWAY RATHER THAN REASONED AWAY. This began as an
        // UnselectAll followed by this, on the assumption that marking one row selected would only add
        // to the others. The mutation registry reported that UnselectAll as MISSED - taking it out
        // broke nothing - because assigning SelectedItem on a grid in Extended mode already clears
        // what else was picked. A line nothing can break is a line that does nothing.
        Entries.SelectedItem = entry;
    }

    /// <summary>
    /// A right click that landed on no row gets no ROW menu - and on a heading it gets the
    /// heading's own.
    ///
    /// The alternative is the fault the handler above exists to prevent, arriving by the back
    /// door: click the header or the empty space under the last row, and the menu offers to copy
    /// whatever was selected some time earlier.
    ///
    /// <b>The keyboard route is left alone</b>, and it is told apart by the cursor position being
    /// negative, which is how WPF reports a menu opened from the menu key. There the focused row
    /// IS the selected row, so there is nothing to point at.
    ///
    /// <b>THE HEADING GOT A MENU OF ITS OWN ON 2026-09-05 - the owner's ask.</b> That space was
    /// free precisely because of the line below: a right click on a heading was suppressed here
    /// and did nothing at all. It is still suppressed - what opens instead is built for the
    /// column that was clicked, by <see cref="OfferTheColumnMenu"/>, which answers false when the
    /// pointer was on neither a row nor a heading and then nothing opens, exactly as before.
    /// </summary>
    private void OfferTheMenuOnlyOnARow(object sender, ContextMenuEventArgs e)
    {
        if (e.CursorLeft < 0)
        {
            // The keyboard opened it, so no row was pointed at - and a row pointed at by a right
            // click some time ago must not be the one "Show details" acts on now.
            _pointedAt = null;

            return;
        }

        if (_pointedAtARow)
        {
            return;
        }

        e.Handled = true;

        OfferTheColumnMenu(e.OriginalSource);
    }

    /// <summary>
    /// The one menu this window opens under a button: which columns the list shows.
    ///
    /// <b>Apart from its handler for the same reason <see cref="Act"/> is</b> - a handler the
    /// framework calls is reachable only by clicking, and what it does is worth asserting. How a
    /// menu opens under a button lives in <see cref="ButtonMenu"/>, which is where it went while
    /// there were two of these and the reasoning was written twice. The second was the examples
    /// button, and it went on 2026-08-13 - its questions are in the search box's tooltip now, cut
    /// to the list on screen since 2026-09-16.
    /// </summary>
    internal bool OpenColumns() => Filters.OpenColumns();

    /// <summary>
    /// Shows everything about the row the menu was opened on - the pointed one when a right
    /// click opened it, the selected one when the menu key did.
    ///
    /// <b>The one item of the row menu that acts on one row rather than on the selection</b>, and
    /// the reason the pointed row is kept at all - see <see cref="_pointedAt"/>. How the panel
    /// opens, and what it puts away first, is <see cref="OpenDetailsOf"/>, which Enter and a
    /// double click share.
    /// </summary>
    internal bool OpenDetailsOfPointed() =>
        (_pointedAt ?? Entries.SelectedItem as EntryRow) is { } entry && OpenDetailsOf(entry);

    /// <summary>
    /// Every entry the picked rows stand for, which for a folded row is a whole per-user family.
    ///
    /// <b>THE HALF OF `A11` THE SPECIFICATION WARNS ABOUT IN ITS OWN WORDS</b>, translated - "or
    /// else an administrator clicks stop on one row and stops four services without knowing it". A row standing
    /// for four session copies has to put all four into the plan, or the preview is shorter than
    /// the run and `ADR-11` has produced the one thing it exists to prevent.
    ///
    /// <b>THE TEMPLATE GOES IN BESIDE ITS INSTANCES, AND THAT IS A MEASUREMENT RATHER THAN A
    /// READING OF THE SENTENCE ABOVE.</b> The glossary says an action on a template concerns all
    /// its instances, which could be read as concerning only them. Measured on this machine on
    /// 2026-08-25 over the whole family: the template and its instance agree on the start type 23
    /// times out of 23, and the template is what a new session's copy is made from. So setting a
    /// folded row to Disabled without the template would disable the copies that exist and leave
    /// the next login making an automatic one - the change would evaporate at the next logon, with
    /// nothing on screen having been wrong. A silently reversible write is worse than a refused
    /// one.
    ///
    /// <b>What that costs, said rather than hidden: a stop over a folded row carries a step for an
    /// entry that is already stopped.</b> A template never runs - 0 of 23 on this machine, against
    /// 8 of its 23 instances - so the runner reads it, finds it where it was asked to be and
    /// reports "already there", which is the truth. <see cref="Bws.Core.Planning.BulkPlan"/> argues
    /// at length that a step like that is named rather than tidied away, and a refusal lands beside
    /// its own entry without holding up the rest of the selection.
    ///
    /// <b>It reads what the rows stand for NOW rather than recomputing the fold</b>, which is what
    /// keeps the plan and the screen the same answer. The fold is recomputed on every pass and
    /// moving the switch is a pass, so a row can never be standing for something different from
    /// what the person pressing the button is looking at.
    /// </summary>
    /// <summary>
    /// How many entries the picked rows stand for, which is what the action bar is told.
    ///
    /// <b>Entries and not rows, since 2026-09-16, counted by the same method that builds every
    /// plan</b> - so a folded family of twenty-four reads as twenty-four to the bar exactly as it
    /// reads to the plan. Two of the bar's buttons take one entry and no more, and a bar told "one
    /// row" over a family would offer a plan over the whole of it.
    /// </summary>
    private int PickedEntries() => Picking.Names(PickedRows()).Count;

    private List<EntryRow> PickedRows() => Entries.SelectedItems.OfType<EntryRow>().ToList();

    /// <summary>
    /// Puts one field of the chosen row on the clipboard, or says why it could not.
    ///
    /// <b>The selection is handed over here rather than bound, and that is a repair rather than a
    /// preference.</b> SelectedItem was bound two way for one afternoon and the window journey
    /// turned flaky inside it: passages reporting a grid that disagreed with its own count line,
    /// with the window saying it was holding still. A two way binding into a list that reconciles
    /// itself once a second is another party in the middle of `A10`, and this needs none of it -
    /// the selection is only ever read at the moment somebody asks for a copy.
    ///
    /// <b>A refusal is reported rather than swallowed</b>, which is rule 8 arriving somewhere it
    /// is easy to think it does not apply. The clipboard belongs to whatever process grabbed it
    /// last, so this genuinely fails on a working machine - and a copy that quietly did nothing
    /// leaves somebody pasting the previous thing they copied into a command that stops a
    /// service.
    ///
    /// Which row and which field is decided by the view model, where it can be checked.
    ///
    /// <b>It answers whether it did anything, since 2026-08-13, because a key press asks.</b> Ctrl+C
    /// over a list with nothing chosen has to be handed back rather than swallowed - the same rule
    /// every other shortcut in this window follows, and the reason it returns a value at all.
    /// </summary>
    internal bool Copy(Func<IReadOnlyList<EntryRow>, string?> field)
    {
        // EVERY ROW THAT IS PICKED, SINCE THE GRID STARTED TAKING MORE THAN ONE. A menu opened over
        // five highlighted rows and acting on one of them is the same confidently wrong answer that
        // PointAtRowBeforeMenu exists to prevent, and it would arrive with nothing on screen to say
        // which of the five had been used.
        //
        // Read here rather than kept, which is the repair described above. Filtered by type rather
        // than cast, so a grid holding something unexpected drops it instead of throwing over a
        // clipboard operation.
        var rows = Entries.SelectedItems.OfType<EntryRow>().ToList();

        if (field(rows) is not string text || text.Length == 0)
        {
            return false;
        }

        Put(text);

        // The press did something either way: it either copied, or it said out loud that it could
        // not. Handing it back after saying so would let it reach whatever is behind this window.
        return true;
    }

    /// <summary>
    /// Puts one string on the clipboard, or says why it could not - and answers whether it is there.
    ///
    /// <b>Apart from the method above since 2026-09-02, and the reason is a second caller rather
    /// than tidiness.</b> The plan sheet grew a copy button under each terminal command, and that
    /// button has no row and no field - it has a string. Everything below it was already right and
    /// had to stop being reachable only through a row.
    ///
    /// <b>A refusal is reported rather than swallowed</b>, which is rule 8 arriving somewhere it is
    /// easy to think it does not apply. The clipboard belongs to whatever process grabbed it last,
    /// so this genuinely fails on a working machine - and a copy that quietly did nothing leaves
    /// somebody pasting the previous thing they copied into a command that stops a service.
    /// </summary>
    internal bool Put(string text)
    {
        try
        {
            // The flushing overload, so the text outlives this process. Copying a service name
            // and closing the window is an ordinary thing to do.
            Clipboard.SetDataObject(text, copy: true);

            return true;
        }
        catch (System.Runtime.InteropServices.ExternalException refusal)
        {
            _model.Says.CouldNotDo(refusal.Message);

            return false;
        }
    }
}
