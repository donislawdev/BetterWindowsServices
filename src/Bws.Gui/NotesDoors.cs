using System.Windows;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The window's half of the tags and note form (backlog 556 part C, 2026-12-02): "Tags and note..." under "Edit..."
/// or in the row's menu opens it over the one entry picked, "Back to the list" and Escape put it away, and "Save"
/// writes it.
///
/// <b>A type of its own rather than more lines in MainWindow</b>, which stands on its ceiling of methods - the
/// shape HistoryDoors has. Everything past a press lives in <see cref="NotesEditing"/>, where a test reaches it
/// without a window.
/// </summary>
internal static class NotesDoors
{
    /// <param name="actions">The bar whose "Edit..." menu carries the form's item.</param>
    /// <param name="view">The form where the list was.</param>
    /// <param name="model">The list's model.</param>
    /// <param name="window">
    /// What only the window has: the rows picked in the list at the moment of asking, and how it starts this tool
    /// again as administrator.
    /// </param>
    internal static void Open(
        ActionBar actions,
        NotesFormView view,
        MainViewModel model,
        (Func<IReadOnlyList<EntryRow>> Picked, RoutedEventHandler Elevate) window)
    {
        var (picked, elevate) = window;

        actions.NotesRequest += (_, _) => model.OpenNotes(picked());
        view.Finished += (_, _) => model.Notes.PutAway();
        view.SaveRequest += async (_, _) => await model.Notes.SaveAsync().ConfigureAwait(true);
        view.Elevate.Click += elevate;

        model.Notes.PropertyChanged += (_, changed) =>
        {
            // Somebody who opened the form is about to type, so the keyboard goes into the tags. The form is on
            // screen already - Middle hears of a view before anybody here does.
            if (changed.PropertyName == nameof(NotesEditing.Form) && model.Notes.Form is not null)
            {
                view.TakeTheKeyboard();
            }
        };
    }
}
