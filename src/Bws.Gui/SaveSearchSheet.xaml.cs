using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Bws.Gui;

/// <summary>
/// The sheet that saves the search in the box under a name - the markup says the rest.
///
/// <b>It asks and does not answer</b>, like the tags and note form: saving and putting it away are events, and
/// the window decides what each one does (SavedSearches.Watch).
/// </summary>
public partial class SaveSearchSheet : UserControl
{
    public SaveSearchSheet()
    {
        InitializeComponent();

        // ENTER IN THE NAME BOX SAVES, heard here rather than through a default button. A default button answers
        // Enter anywhere in the window it is not handled, and this sheet is in the window all the time, collapsed
        // or not - the box is the one place Enter means this sheet.
        NameBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
            {
                SaveRequest?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }
        };
    }

    /// <summary>Somebody asked for the search to be saved - the main button, or Enter in the name box.</summary>
    internal event EventHandler? SaveRequest;

    /// <summary>Somebody asked for the sheet to go away without saving.</summary>
    internal event EventHandler? Finished;

    /// <summary>
    /// Puts the keyboard in the name box with what is there selected, once the sheet is on screen - somebody who
    /// opened it is about to type, and a name already there is the one they are most likely to replace. At input
    /// priority, for the reason SnapshotFormView.TakeTheKeyboard gives.
    /// </summary>
    internal void TakeTheKeyboard() =>
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        });

    private void Save(object sender, RoutedEventArgs e) => SaveRequest?.Invoke(this, EventArgs.Empty);

    private void Cancel(object sender, RoutedEventArgs e) => Finished?.Invoke(this, EventArgs.Empty);
}
