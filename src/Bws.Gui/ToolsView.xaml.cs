using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The Tools tab - `docs/PROJEKT-TOOLS-20261020.md`.
///
/// <b>It decides nothing.</b> Which sections and cards there are is <see cref="ToolsPage"/>, whether a card
/// can be pressed is the card's, and what a press opens is the window's (ToolDoors). This forwards the press, the
/// shape ActionBar gives its buttons, and remembers which card it was, so the keyboard can go back to it.
/// </summary>
public partial class ToolsView : UserControl
{
    private Button? _pressed;

    public ToolsView() => InitializeComponent();

    /// <summary>A card was pressed - the window opens what it stands for.</summary>
    internal event EventHandler<CardAsked>? CardRequest;

    private void CardPressed(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ToolCard card } button)
        {
            _pressed = button;
            CardRequest?.Invoke(this, new CardAsked(card));
        }
    }

    /// <summary>
    /// Puts the keyboard back on the card whose answer has just been put away, so somebody working without a mouse is
    /// where they were. At input priority, once the cards are on screen again - SnapshotFormView.TakeTheKeyboard says why.
    /// </summary>
    internal void GiveTheKeyboardBack() =>
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Input, () => _pressed?.Focus());
}

/// <summary>Which card was pressed.</summary>
internal sealed class CardAsked(ToolCard card) : EventArgs
{
    internal ToolCard Card { get; } = card;
}
