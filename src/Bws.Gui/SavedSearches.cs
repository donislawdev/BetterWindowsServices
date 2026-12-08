using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Bws.Core.Querying;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The searches saved under a name, on the window's side - decision D14 of 2026-12-01: a bookmark button in the
/// search field and Ctrl+S open a small sheet under it, the saved ones stand first in the list under an empty
/// box, and Delete on one of them deletes it.
///
/// <b>What a saved search is and what may be saved is the core's</b> (Bws.Core.Querying.SavedQueries), because
/// the command line reads the same list - <c>bws list --saved</c>. How the list is kept beside another window
/// is <see cref="KeptColumns"/>. What the sheet says is <see cref="SavingSearch"/>. All three can be checked
/// without a window. What is left here is what only a window knows: which button and which key, and where the
/// keyboard goes.
///
/// <b>A static class beside the window rather than methods of it</b>, the shape RecentSearches.Watch and
/// SettingsDoor have, because MainWindow stands on its ceiling of methods. Ctrl+S is named in the one table
/// (Shortcuts) and MainWindow.Act answers it "not mine", so the handler here, added after the window's own,
/// hears it - the road Ctrl+comma takes to SettingsDoor.
/// </summary>
internal static class SavedSearches
{
    /// <summary>Ties the field, the sheet and the list under the box to the kept list.</summary>
    internal static void Watch(MainWindow window, SearchRow search, MainViewModel model, KeptColumns kept)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(kept);

        model.Suggesting.SavedQueries = () => kept.SavedQueries;
        model.Saving.Kept = () => kept.SavedQueries;

        Followed(search, model);
        Opened(window, search, model, kept);
        Deleted(search, model, kept);
    }

    /// <summary>
    /// Ctrl+S: opens the sheet over the search in the box, or saves when the sheet is open already - the second
    /// press of the key everybody uses to save, said the same way the button and Enter say it. Not while a plan
    /// sheet is up, where the window is asking another question, and not while the box is put away with the list
    /// (ListOnScreen, which is what MainWindow.ArrangeTheChrome hides the field by).
    /// Apart from the handler so that a test can ask it: a test cannot hold Control down (KeyPresses).
    /// </summary>
    internal static bool Heard(Shortcut wanted, SearchRow search, MainViewModel model, KeptColumns kept)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(model);

        if (wanted != Shortcut.SaveSearch || model.Planned.Showing || !model.ListOnScreen)
        {
            return false;
        }

        if (model.Saving.IsOpen)
        {
            Save(search, model, kept);

            return true;
        }

        return Open(search, model);
    }

    /// <summary>
    /// The button is on while the box holds a search that reads and the model has read it - asked again at every
    /// keystroke and every query the model takes, because the box runs ahead of the model by 400 ms.
    /// </summary>
    private static void Followed(SearchRow search, MainViewModel model)
    {
        void Follow() => model.Saving.Follow(search.Box.Text, model.AsTyped());

        search.Box.TextChanged += (_, _) => Follow();

        model.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(MainViewModel.QueryText))
            {
                Follow();
            }
        };

        Follow();
    }

    /// <summary>The button, the key, the sheet's own two buttons, and where the keyboard goes after.</summary>
    private static void Opened(MainWindow window, SearchRow search, MainViewModel model, KeptColumns kept)
    {
        var sheet = search.SaveSheet;

        search.SaveButton.Click += (_, _) => Open(search, model);

        // AFTER the window's own handler, which answers this key with "not mine" (MainWindow.Act).
        window.PreviewKeyDown += (_, e) => e.Handled = e.Handled || Heard(Shortcuts.For(e.Key, e.KeyboardDevice.Modifiers), search, model, kept);

        sheet.SaveRequest += (_, _) => Save(search, model, kept);
        sheet.Finished += (_, _) => model.Saving.Close();

        // THE SHEET GOES AWAY WHEN THE KEYBOARD GOES SOMEWHERE ELSE IN THE WINDOW - a click in the list, on a
        // chip, back in the box. A sheet left open under a search somebody has moved on from saves a search
        // they no longer see. Not when the keyboard leaves the window (NewFocus is nothing then): a person
        // who looked at another program comes back to the sheet they left.
        sheet.LostKeyboardFocus += (_, e) =>
        {
            if (model.Saving.IsOpen && e.NewFocus is Visual to && !sheet.IsAncestorOf(to) && Window.GetWindow(to) == window)
            {
                model.Saving.Close();
            }
        };

        // AND THE KEYBOARD COMES BACK TO THE BOX when the sheet closes while it holds the keyboard - saved,
        // cancelled or Escape. A collapsed sheet keeps the focus it had until the framework moves it on, and
        // it would move it to the window rather than to where somebody was typing.
        model.Saving.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(SavingSearch.IsOpen) && !model.Saving.IsOpen && sheet.IsKeyboardFocusWithin)
            {
                _ = search.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => search.Box.Focus());
            }
        };
    }

    /// <summary>
    /// Opens the sheet over what the box says. The box hands its text to the model first, for the reason
    /// SearchRow.Commit gives - Ctrl+S inside the 400 ms after a key would save the text before it.
    /// </summary>
    private static bool Open(SearchRow search, MainViewModel model)
    {
        search.Commit();

        if (!model.Saving.Open(model.AsTyped().Text))
        {
            return false;
        }

        model.Suggesting.Close();
        search.SaveSheet.TakeTheKeyboard();

        return true;
    }

    /// <summary>
    /// Saves what the sheet holds and says so on the line under the list - only once it is on disk. Nothing
    /// happens when the main button would do nothing (SavingSearch.Take), and the sheet stays.
    /// </summary>
    private static void Save(SearchRow search, MainViewModel model, KeptColumns kept)
    {
        if (model.Saving.Take() is not { } taken)
        {
            return;
        }

        switch (kept.Save(taken, model.Says))
        {
            case SaveAnswer.Saved:
                model.Says.Did(Texts.Of("gui.save.saved", taken.Name));
                break;

            case SaveAnswer.Replaced:
                model.Says.Did(Texts.Of("gui.save.replaced", taken.Name));
                break;

            case SaveAnswer.Full:
                model.Says.CouldNotDo(Texts.Of("gui.save.mistake.full", SavedQueries.MostKept));
                break;

            default:
                NotOnDisk(model, kept);
                break;
        }

        search.Box.Focus();
    }

    /// <summary>
    /// Delete on a saved search deletes it - only on such a row and only with the list open, the rule Delete
    /// on a search made lately follows (RecentSearches), and for the same reason: the list of them opens only on
    /// an empty box, so the key has nothing of its own to do there. No way back, and the sentence says so -
    /// decision D14: the query is in that sentence, so it can be typed again.
    /// </summary>
    private static void Deleted(SearchRow search, MainViewModel model, KeptColumns kept) =>
        search.Box.PreviewKeyDown += (_, e) => e.Handled = e.Handled || Delete(e.Key, search, model, kept);

    /// <summary>
    /// Delete pressed in the box: whether it was this - a saved search chosen in the open list - and done. Internal
    /// rather than private for SavedSearchGuards, because it deletes a person's search with no way back.
    /// </summary>
    internal static bool Delete(Key key, SearchRow search, MainViewModel model, KeptColumns kept)
    {
        if (key != Key.Delete || Keyboard.Modifiers != ModifierKeys.None
            || model.Suggesting is not { IsOpen: true, Chosen: { IsSaved: true } chosen })
        {
            return false;
        }

        if (kept.Unsave(chosen.Meaning, model.Says))
        {
            model.Says.Did(Texts.Of("gui.save.deleted", chosen.Meaning, chosen.Word));
        }
        else
        {
            NotOnDisk(model, kept);
        }

        model.Suggesting.Forgot(search.Box.Text);

        return true;
    }

    /// <summary>
    /// A change that holds in this window only: the file is one the window promised at startup to leave alone,
    /// so the change goes when the window does - said rather than left to be found out. A write the file refused
    /// has said its own sentence already (gui.layout.notKept).
    /// </summary>
    private static void NotOnDisk(MainViewModel model, KeptColumns kept)
    {
        if (!kept.Writes)
        {
            model.Says.AboutTheLayout(Texts.Of("gui.save.notOnDisk"));
        }
    }
}
