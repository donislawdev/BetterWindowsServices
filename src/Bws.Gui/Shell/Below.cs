using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Bws.Gui;

/// <summary>
/// A panel that opens under a button: built when it is asked for, let go when it closes. It moves left where it would
/// hang over the edge of the window, because on a window that is not maximised it would lie on somebody else's.
///
/// Escape, a press beside it and a second press of the button close it, and the keyboard goes back to the button.
/// </summary>
internal sealed class Below
{
    /// <summary>What stays free between the panel and the right edge of the window.</summary>
    private const double Edge = 12;

    private readonly ButtonBase _button;
    private readonly Func<FrameworkElement> _make;
    private bool _justClosed;

    internal Below(ButtonBase button, Func<FrameworkElement> make)
    {
        ArgumentNullException.ThrowIfNull(button);

        _button = button;
        _make = make;
        button.Click += (_, _) => Pressed();
        button.MouseLeave += (_, _) => _justClosed = false;
    }

    /// <summary>The panel while it is open.</summary>
    internal Popup? Now { get; private set; }

    internal void Open()
    {
        if (Now is not null)
        {
            return;
        }

        var panel = _make();
        Now = new Popup
        {
            PlacementTarget = _button,
            Placement = PlacementMode.Custom,
            CustomPopupPlacementCallback = Place,
            StaysOpen = false,
            AllowsTransparency = true,
            Child = panel,
        };
        Now.Closed += (_, _) => Closed();
        panel.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
                e.Handled = true;
            }
        };
        KeyboardNavigation.SetTabNavigation(panel, KeyboardNavigationMode.Cycle);
        Now.IsOpen = true;
        _ = panel.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    internal void Close()
    {
        if (Now is { } open)
        {
            open.IsOpen = false;
        }
    }

    /// <summary>The press that closed it may have been on the button itself: the panel closes first and the click comes after.</summary>
    private void Pressed()
    {
        var closing = _justClosed;
        _justClosed = false;

        if (!closing)
        {
            Open();
        }
    }

    private void Closed()
    {
        var held = Now?.Child is { IsKeyboardFocusWithin: true };
        Now = null;
        // Asked by the place and not by IsMouseOver, which is false for as long as the closing panel holds the mouse.
        _justClosed = Mouse.LeftButton == MouseButtonState.Pressed && new Rect(_button.RenderSize).Contains(Mouse.GetPosition(_button));

        if (held || Keyboard.FocusedElement is null)
        {
            _button.Focus();
        }
    }

    private CustomPopupPlacement[] Place(Size popup, Size target, Point offset)
    {
        var over = 0.0;

        if (Window.GetWindow(_button)?.Content is FrameworkElement whole)
        {
            // The callback is asked in pixels, and everything else here is in units.
            var pixel = PresentationSource.FromVisual(_button)?.CompositionTarget?.TransformToDevice.M11 ?? 1;
            over = (_button.TranslatePoint(default, whole).X * pixel) + popup.Width - ((whole.ActualWidth - Edge) * pixel);
        }

        return [new CustomPopupPlacement(new Point(-Math.Max(0, over), target.Height), PopupPrimaryAxis.Horizontal)];
    }
}
