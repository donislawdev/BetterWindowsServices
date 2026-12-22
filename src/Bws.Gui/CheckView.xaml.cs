using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Bws.Gui;

/// <summary>
/// The check of the list on screen, in place of the list - the markup says the rest.
///
/// <b>It asks and does not answer</b>, like every other view that stands there: going back, checking, showing the
/// entries that did not pass and copying the command are events, and the window decides what each one does
/// (<see cref="CheckDoors"/>).
/// </summary>
public partial class CheckView : UserControl
{
    public CheckView()
    {
        InitializeComponent();
    }

    /// <summary>Somebody asked for the list back.</summary>
    internal event EventHandler? Finished;

    /// <summary>Somebody asked for the check to be made.</summary>
    internal event EventHandler? CheckRequest;

    /// <summary>The answer under the question, whose own two presses the window hears.</summary>
    internal CheckAnswerView Answer => Given;

    /// <summary>
    /// Puts the keyboard in the box once the view is on screen - somebody who opened this is about to type.
    /// At input priority, for the reason SnapshotFormView.TakeTheKeyboard gives.
    /// </summary>
    internal void TakeTheKeyboard() =>
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ExpectedBox.Focus());

    /// <summary>
    /// Says the answer to a screen reader, and gives the button the keyboard back if it had it.
    /// </summary>
    /// <remarks>
    /// <b>The button goes off while the machine is read</b>, and a control that is off loses the keyboard - to
    /// nothing, so the next Tab would start from the top of the window. Only when nothing else has taken it since.
    /// </remarks>
    /// <param name="verdict">The answer in one sentence.</param>
    /// <param name="heldTheKeyboard">Whether the button had the keyboard when it was pressed.</param>
    internal void Answered(string verdict, bool heldTheKeyboard)
    {
        if (heldTheKeyboard && Keyboard.FocusedElement is null or Window)
        {
            CheckButton.Focus();
        }

        UIElementAutomationPeer.CreatePeerForElement(CheckButton)?.RaiseNotificationEvent(
            AutomationNotificationKind.ActionCompleted,
            AutomationNotificationProcessing.MostRecent,
            verdict,
            "check");
    }

    /// <summary>Whether the button has the keyboard now - asked before it goes off.</summary>
    internal bool HoldsTheKeyboard => CheckButton.IsKeyboardFocused;

    private void Back(object sender, RoutedEventArgs e) => Finished?.Invoke(this, EventArgs.Empty);

    private void Check(object sender, RoutedEventArgs e) => CheckRequest?.Invoke(this, EventArgs.Empty);
}
