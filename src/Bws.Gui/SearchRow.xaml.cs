using System.Windows.Controls;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The row the window is asked from - one field and the count that answers it.
///
/// It holds no logic at all, which is the whole point of the seam: what the text MEANS is the query
/// language, what it SELECTS is <see cref="MainViewModel"/>, and what the count says is
/// <see cref="Says"/>. All three can be checked without opening a window.
///
/// <b>A UserControl for the same reason FilterRow is one</b> - one mechanism for "a part of the
/// window in its own file" rather than two that have to be told apart. The argument in full is at
/// the head of <see cref="FilterRow"/>, and it was the owner's decision on 2026-08-13.
/// </summary>
public partial class SearchRow : UserControl, ISearchField
{
    public SearchRow()
    {
        InitializeComponent();

        // Whatever takes the keyboard from the box - a chip reached with Tab or clicked, a row of the
        // list - finds the model already holding what the box says. See Commit.
        QueryBox.LostKeyboardFocus += (_, _) => Commit();
    }

    /// <summary>
    /// Hands the text in the box to the model now rather than when the box would have.
    ///
    /// <b>The binding waits 400 ms after the last key</b>, so a list over eight hundred rows is
    /// narrowed once per burst of typing rather than once per character. The price, found by G-9 of
    /// the external stability report of 2026-09-29: anything that READS the query inside those
    /// 400 ms reads the one from before the last few keys - a chip writing its member into the old
    /// text, Escape finding the box empty and doing nothing, a restart carrying a shorter query. So
    /// the window asks for the text before each of those, and the delay stays for typing.
    ///
    /// The one piece of plumbing in this row, and it is about the binding rather than about what
    /// the text means.
    /// </summary>
    internal void Commit() =>
        QueryBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

    /// <summary>
    /// The field itself, so the window can put the caret in it and listen for typing.
    ///
    /// <b>Exposed rather than handled in here, and the reason is the same one FilterRow gives for
    /// its button.</b> Ctrl+F belongs to the WINDOW - it is a shortcut over the whole of it, decided
    /// beside every other shortcut, and a copy of that decision living in this file would be a
    /// second place that has to agree with the first. The typing timer is the window's too: it
    /// exists to keep a once-a-second reading of the machine off somebody's keystrokes, and this
    /// row knows nothing about readings.
    /// </summary>
    internal TextBox Box => QueryBox;

    /// <summary>
    /// The list under the field, so the window can take a click on one of its rows.
    ///
    /// Exposed for the reason <see cref="Box"/> is: which row a click means and what gets written
    /// is decided beside Enter, Down and Escape in the window, and this row knows nothing about
    /// either the keys or the language.
    /// </summary>
    internal ListBox List => SuggestionList;

    /// <summary>
    /// Whether a press landed in the field - the box, its mark and its sentence - or in the list
    /// under it. Those are the two places a press keeps the list open, and SearchTyping
    /// says why every other place closes it.
    /// </summary>
    internal bool Holds(object? pressed) =>
        pressed is System.Windows.DependencyObject node
        && (Trees.Within(node, SearchField) || Trees.Within(node, SuggestionPopup.Child));

    /// <summary>
    /// Opens the guide to the language under the box, or closes it when it is the list already open -
    /// the button at the end of the field, F1 in it, and "How to search" in the help menu. The
    /// owner's second choice of 2026-11-16.
    ///
    /// <b>The keyboard goes to the box first, at input priority</b>, because the guide is the list
    /// under the box and that list closes the moment the box loses the keyboard. Asked for from the
    /// help menu, the menu is still closing and handing the keyboard back to the button it hangs
    /// from - so the box takes it after that, the lesson MainWindow.GiveTheBoxTheKeyboard paid for.
    /// Always handled: the press asked for the guide, whether or not a list was open.
    /// </summary>
    internal bool OpenGuide()
    {
        if (DataContext is not MainViewModel model)
        {
            return false;
        }

        if (model.Suggesting.Guiding)
        {
            model.Suggesting.Close();

            return true;
        }

        _ = Dispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Input,
            () =>
            {
                QueryBox.Focus();
                model.Suggesting.Guide(QueryBox.Text);
            });

        return true;
    }

    private void GuideRequested(object sender, System.Windows.RoutedEventArgs e) => OpenGuide();

    TextBox ISearchField.Box => QueryBox;

    ListBox ISearchField.List => SuggestionList;

    SearchGuide ISearchField.GuideCard => GuideCard;

    Button ISearchField.SaveButton => SaveButton;

    SaveSearchSheet ISearchField.SaveSheet => SaveSheet;

    bool ISearchField.Holds(object? pressed) => Holds(pressed);

    void ISearchField.Commit() => Commit();
}
