using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;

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

    internal RowsSheet()
    {
        _ground = new RowGround(this);
        _pictures = new RowPictures(this, Under);
        _typing = new RowTyping(this);
        _tip = new RowTip(this);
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
            _pictures.Settle();
            Under();
        };
        Picking.Changed += (_, _) => Under();
        IsKeyboardFocusedChanged += (_, _) => Under();
        Unloaded += (_, _) => Leave();
    }

    /// <summary>What happens to a row that was opened, with Enter or a double click.</summary>
    internal Action<EntryRow>? Opens { get; set; }

    /// <summary>The button over a column, so that a reader of the screen can say under what a value stands.</summary>
    internal Func<ListedColumn, UIElement?>? HeadingOf { get; init; }

    internal RowPicking Picking { get; } = new();

    internal RowScroll Scroll { get; } = new();

    /// <summary>The columns that have room, in the order of the screen.</summary>
    internal IReadOnlyList<ListedColumn> Shown { get; private set; } = [];

    /// <summary>Colours, sizes and letters, read anew after the person chose others.</summary>
    internal RowLook Looks => _look is { } look && ReferenceEquals(look.For, Look.Now)
        ? look
        : _look = new RowLook(VisualTreeHelper.GetDpi(this).PixelsPerDip * Look.Now.Whole);

    /// <summary>Whether what is drawn is still right: not after another look, and not after the page was left.</summary>
    internal bool IsStale => !ReferenceEquals(_look?.For, Look.Now) || !InSight.Any();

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

    /// <summary>Moves the list just as far as it takes to see the row.</summary>
    internal void Bring(int index)
    {
        var top = index * Looks.Height;

        if (index < 0)
        {
            return;
        }

        if (top < Scroll.Down)
        {
            Scroll.To(Scroll.Across, top);
        }
        else if (top + Looks.Height > Scroll.Down + Scroll.Room.Height)
        {
            Scroll.To(Scroll.Across, top + Looks.Height - Scroll.Room.Height);
        }
    }

    /// <summary>
    /// Picks a row somebody came to from elsewhere. It stands in the middle, with what is around it, and never half cut
    /// under the headings.
    /// </summary>
    internal void Show(EntryRow row)
    {
        if (Picking.IndexOf(row) is >= 0 and var index)
        {
            Picking.Go(index);
            Scroll.To(Scroll.Across, Math.Max(0, index - (int)(Scroll.Room.Height / Looks.Height / 2)) * Looks.Height);
        }
    }

    /// <summary>The keyboard or the pointer went to a row, and a reader of the screen is told which.</summary>
    internal void Went()
    {
        Bring(Picking.Current);
        Under();

        if (AutomationPeer.ListenerExists(AutomationEvents.AutomationFocusChanged)
            && UIElementAutomationPeer.CreatePeerForElement(this) is RowsPeer peer)
        {
            peer.Row(Picking.CurrentRow)?.RaiseAutomationEvent(AutomationEvents.AutomationFocusChanged);
        }
    }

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
        Focus();
        _typing.Pressed(e);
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
    private void Leave()
    {
        Scroll.Rest();
        _tip.Hide();
        _pictures.Clear();
    }

    private void Under() => _ground.Draw(_pictures.Shown, _over);
}
