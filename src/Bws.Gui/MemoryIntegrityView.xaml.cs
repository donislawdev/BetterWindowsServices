using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// Which drivers Windows would block with Memory integrity on, in place of the tools - the markup says the rest.
///
/// <b>It asks and does not answer</b>, like every other page of this window: going back, checking again, the export
/// and the way to the list are events, and <see cref="ToolDoors"/> decides what each one does.
/// </summary>
public partial class MemoryIntegrityView : UserControl
{
    private bool _heldTheKeyboard;

    public MemoryIntegrityView()
    {
        InitializeComponent();

        Table.ShowRequest += (_, _) => ShowRequest?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Somebody asked for the tools back.</summary>
    internal event EventHandler? Finished;

    /// <summary>Somebody asked for the files to be checked once more.</summary>
    internal event EventHandler? AgainRequest;

    /// <summary>Somebody asked for the answer as a file.</summary>
    internal event EventHandler? ExportRequest;

    /// <summary>Somebody asked for the list of what is picked in the table.</summary>
    internal event EventHandler? ShowRequest;

    /// <summary>The lines as the table shows them, in the order somebody sorted them into.</summary>
    internal IReadOnlyList<CheckedDriverRow> InTheOrderOnScreen() => Table.InTheOrderOnScreen();

    /// <summary>
    /// Puts the keyboard on this page once it is on screen: the card somebody pressed has gone with the others, and
    /// the keyboard would be left on nothing. On the way back, which works from the first moment. At input priority,
    /// for the reason SnapshotFormView.TakeTheKeyboard gives.
    /// </summary>
    internal void TakeTheKeyboard() =>
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Input, () => BackButton.Focus());

    /// <summary>
    /// Says how a check ended to a screen reader, and gives "Check again" the keyboard back if it had it - a button
    /// that goes off while it holds the keyboard loses it to nothing (`docs/10` trap 35).
    /// </summary>
    internal void Ended(string said)
    {
        if (_heldTheKeyboard && Keyboard.FocusedElement is null or Window)
        {
            AgainButton.Focus();
        }

        _heldTheKeyboard = false;

        UIElementAutomationPeer.CreatePeerForElement(AgainButton)?.RaiseNotificationEvent(
            AutomationNotificationKind.ActionCompleted,
            AutomationNotificationProcessing.MostRecent,
            said,
            "memoryIntegrity");
    }

    private void Back(object sender, RoutedEventArgs e) => Finished?.Invoke(this, EventArgs.Empty);

    private void Again(object sender, RoutedEventArgs e)
    {
        _heldTheKeyboard = AgainButton.IsKeyboardFocused;

        AgainRequest?.Invoke(this, EventArgs.Empty);
    }

    private void Export(object sender, RoutedEventArgs e) => ExportRequest?.Invoke(this, EventArgs.Empty);

    private void ShowInTheList(object sender, RoutedEventArgs e) => ShowRequest?.Invoke(this, EventArgs.Empty);
}
