using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The window's half of the check (backlog 669, 2026-12-22): "Check this list..." under "Audit..." opens it over what
/// the list shows, "Back to the list" and Escape put it away, "Check" reads the machine and answers, and "Show these in
/// the list" goes back to a list of exactly the entries that did not pass.
///
/// <b>A type of its own rather than more lines in MainWindow</b>, which stands on its ceiling of methods - the shape
/// HistoryDoors has. Everything past a press lives in <see cref="Checking"/>, where a test reaches it without a window.
/// </summary>
internal static class CheckDoors
{
    /// <param name="actions">The bar whose "Audit..." menu carries the item.</param>
    /// <param name="view">The check where the list was.</param>
    /// <param name="model">The list's model.</param>
    /// <param name="window">
    /// What only the window has: the search box, which holds its last keys back for a moment and has to be asked for
    /// them before the list is taken at its word, and the clipboard.
    /// </param>
    internal static void Open(ActionBar actions, CheckView view, MainViewModel model, (SearchRow Search, Action<string> Copy) window)
    {
        var (search, copy) = window;

        actions.CheckRequest += (_, _) =>
        {
            search.Commit();
            model.OpenTheCheck();
        };

        view.Finished += (_, _) => model.Checking.PutAway();
        view.CheckRequest += async (_, _) => await Run(view, model.Checking).ConfigureAwait(true);
        view.Answer.ShowRequest += (_, _) => model.ShowWhatDidNotPass();
        view.Answer.CopyRequest += (_, asked) => copy(asked.Command);

        model.Checking.PropertyChanged += (_, changed) =>
        {
            // The form is on screen already - Middle hears of a view before anybody here does.
            if (changed.PropertyName == nameof(Checking.Form) && model.Checking.Form is not null)
            {
                view.TakeTheKeyboard();
            }
        };
    }

    private static async Task Run(CheckView view, Checking checking)
    {
        var held = view.HoldsTheKeyboard;

        await checking.RunAsync().ConfigureAwait(true);

        if (checking.Form?.Answer is { } answer)
        {
            view.Answered(answer.Verdict, held);
        }
    }
}
