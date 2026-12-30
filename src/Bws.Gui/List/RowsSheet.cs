using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bws.Gui;

/// <summary>
/// The surface the rows are drawn on: which rows are in sight, what lies under them, and where the keyboard and the
/// pointer stand.
///
/// What lies under the words - the pointer, the selection, the keyboard - is a picture of its own, so pointing at a row
/// does not lay out a single word (<see cref="RowPictures"/>).
/// </summary>
internal sealed class RowsSheet : FrameworkElement
{
    private readonly RowGround _ground;
    private readonly RowPictures _pictures;
    private readonly RowTyping _typing;
    private readonly RowTip _tip;
    private RowLook? _look;
    private int _over = -1;
    private bool _telling;

    internal RowsSheet()
    {
        _ground = new RowGround(this);
        _pictures = new RowPictures(this, Under);
        _typing = new RowTyping(this);
        _tip = new RowTip(this);
        Place = new RowPlace(this);
        AddVisualChild(_ground.Picture);
        AddVisualChild(_pictures.Names);
        AddVisualChild(_pictures.Behind);
        ClipToBounds = true;
        Focusable = true;
        // The row that holds the keyboard is drawn with a line around it, and a second one around the list says less.
        FocusVisualStyle = null;
        KeyboardNavigation.SetDirectionalNavigation(this, KeyboardNavigationMode.Contained);

        Scroll.Moved += (_, _) =>
        {
            // The pointer stands still and another row comes under it.
            _tip.Hide();
            _over = IsMouseOver ? At(Mouse.GetPosition(this)) : -1;
            _pictures.Settle();
            Under();
            TellWhatIsInSight();
        };
        Picking.Changed += (_, _) =>
        {
            Under();
            (UIElementAutomationPeer.FromElement(this) as RowsPeer)?.Picked();
        };
        IsKeyboardFocusedChanged += (_, _) => Place.Stand(IsKeyboardFocused, RowPlace.ByKeys);
        Unloaded += (_, _) => Leave();
    }

    /// <summary>What happens to a row that was opened, with Enter or a double click.</summary>
    internal Action<EntryRow>? Opens { get; set; }

    /// <summary>The button over a column, so that a reader of the screen can say under what a value stands.</summary>
    internal Func<ListedColumn, UIElement?>? HeadingOf { get; init; }

    internal RowPicking Picking { get; } = new();

    internal RowScroll Scroll { get; } = new();

    internal RowPlace Place { get; }

    /// <summary>The columns that have room, in the order of the screen.</summary>
    internal IReadOnlyList<ListedColumn> Shown { get; private set; } = [];

    /// <summary>Colours, sizes and letters, read anew after the person chose others.</summary>
    internal RowLook Looks
    {
        get
        {
            if (_look is null || !ReferenceEquals(_look.For, Look.Now))
            {
                _look = new RowLook(VisualTreeHelper.GetDpi(this).PixelsPerDip * Look.Now.Whole);
            }

            return _look;
        }
    }

    /// <summary>The rows that are drawn now, from the top.</summary>
    internal IEnumerable<int> InSight => _pictures.Indexes;

    protected override int VisualChildrenCount => 3;

    internal void Open(EntryRow row) => Opens?.Invoke(row);

    /// <summary>Everything in sight is drawn anew: other rows, another width, another look.</summary>
    internal void Again(IReadOnlyList<ListedColumn> columns)
    {
        Shown = [.. columns.Where(column => column.Shown > 0)];
        _pictures.Clear();
        _over = -1;
        _tip.Hide();
        Resize();

        if (IsKeyboardFocused && Picking.Current < 0)
        {
            Place.Stand(here: true);
        }
    }

    /// <summary>The columns stand as they did, and only the room is another one.</summary>
    internal void Resize() => Scroll.Fit(
        RenderSize,
        new Size(Shown.Sum(column => column.Shown), Picking.Rows.Count * Looks.Height),
        Looks.Scale);

    /// <summary>The window stands on a monitor with another scale.</summary>
    internal void Restyle() => _look = null;

    /// <summary>The row there, or below nothing.</summary>
    internal int At(Point point)
    {
        var index = (int)((point.Y + Scroll.Down) / Looks.Height);

        return point.Y >= 0 && index < Picking.Rows.Count ? index : -1;
    }

    /// <summary>The column there, or nothing right of the last one.</summary>
    internal ListedColumn? ColumnAt(double x)
    {
        var left = 0.0;

        foreach (var column in Shown)
        {
            // The first column stands still when the list is moved sideways.
            if (x < left + column.Shown - (left == 0 ? 0 : Scroll.Across))
            {
                return column;
            }

            left += column.Shown;
        }

        return null;
    }

    /// <summary>What lies under the words is drawn anew: the pointer, the selection, the keyboard.</summary>
    internal void Under() => _ground.Draw(_pictures.Shown, _over);

    protected override Visual GetVisualChild(int index) => index switch
    {
        0 => _ground.Picture,
        1 => _pictures.Names,
        _ => _pictures.Behind,
    };

    protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters) =>
        new PointHitTestResult(this, hitTestParameters.HitPoint);

    protected override AutomationPeer OnCreateAutomationPeer() => new RowsPeer(this);

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        e.Handled = true;

        if (RowScroll.Sideways)
        {
            Scroll.To(Scroll.Across - e.Delta, Scroll.Down);
        }
        else
        {
            Scroll.Turn(e.Delta, Looks.Height);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        PointAt(At(e.GetPosition(this)));
        _tip.Soon();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        PointAt(-1);
        _tip.Hide();
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        _tip.Hide();
        // First the row and then the keyboard, so that a reader of the screen hears one row and not two. A second press may
        // have opened something that has the keyboard now, and it keeps it.
        var here = IsKeyboardFocused;
        _typing.Pressed(e.GetPosition(this), e.ChangedButton, Keyboard.Modifiers, twice: e.ClickCount == 2);

        if (!here)
        {
            Focus();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        e.Handled = e.Handled || _typing.Key(e.Key, Keyboard.Modifiers);
    }

    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        e.Handled = e.Handled || _typing.Letter(e.Text);
    }

    private void PointAt(int index)
    {
        if (index != _over)
        {
            _over = index;
            Under();
        }
    }

    /// <summary>The page was left. Nothing moves, nothing listens, and the list can be forgotten.</summary>
    /// <summary>A reader keeps the rows it was given. It gets the new ones once the list has a moment, not with every step of a turn.</summary>
    private void TellWhatIsInSight()
    {
        if (!_telling && UIElementAutomationPeer.FromElement(this) is RowsPeer peer)
        {
            _telling = true;
            _ = Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                _telling = false;
                peer.Moved();
            });
        }
    }

    private void Leave()
    {
        Scroll.Rest();
        _tip.Hide();
        _pictures.Clear();
    }
}
