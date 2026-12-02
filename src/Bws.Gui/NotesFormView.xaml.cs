using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Bws.Gui;

/// <summary>
/// The tags and note of one entry, in place of the list - the markup says the rest.
///
/// <b>It asks and does not answer</b>, like the form before a snapshot beside it: going back, saving and starting
/// again as administrator are events, and the window decides what each one does.
/// </summary>
public partial class NotesFormView : UserControl
{
    public NotesFormView()
    {
        InitializeComponent();
    }

    /// <summary>Somebody asked for the list back.</summary>
    internal event EventHandler? Finished;

    /// <summary>Somebody asked for what the form says to be written.</summary>
    internal event EventHandler? SaveRequest;

    /// <summary>The button that starts this tool again as administrator - the window wires it as it wires the status row's.</summary>
    internal Button Elevate => ElevateButton;

    /// <summary>
    /// Puts the keyboard in the tags box once the view is on screen - somebody who opened this is about to type.
    /// At input priority, for the reason SnapshotFormView.TakeTheKeyboard gives.
    /// </summary>
    internal void TakeTheKeyboard() =>
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Input, () => TagsBox.Focus());

    private void Back(object sender, RoutedEventArgs e) => Finished?.Invoke(this, EventArgs.Empty);

    private void Save(object sender, RoutedEventArgs e) => SaveRequest?.Invoke(this, EventArgs.Empty);
}
