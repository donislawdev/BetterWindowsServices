using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>
/// The line of headings over the list. A click sorts, the edge of a heading is dragged to widen its column, and the
/// heading itself to move it. They are ordinary buttons: a heading is met a few times and a row thousands of times, so
/// only the rows give up being controls.
/// </summary>
internal sealed class EntryHeadings : Border
{
    private readonly Grid _all = new();
    private readonly StackPanel _first = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly StackPanel _rest = new() { Orientation = Orientation.Horizontal };
    private readonly Border _behind = new() { ClipToBounds = true };
    private readonly Border _here = new() { HorizontalAlignment = HorizontalAlignment.Left, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
    private readonly List<(ListedColumn Column, Button Heading, Thumb Edge)> _headings = [];
    private Point? _pressed;
    private ListedColumn? _moving;

    internal EntryHeadings()
    {
        ClipToBounds = true;
        SetResourceReference(StyleProperty, "HeadingLine");
        _here.SetResourceReference(BackgroundProperty, "AccentText");
        _here.SetResourceReference(WidthProperty, "WidthDropLine");
        _behind.Child = _rest;
        _all.Children.Add(_behind);
        _all.Children.Add(_first);
        _all.Children.Add(_here);
        Child = _all;
    }

    /// <summary>Somebody wants the list in the order of this column.</summary>
    internal required Action<ListedColumn> Sorts { get; init; }

    /// <summary>The keyboard came to this heading, which may stand past the edge of the list.</summary>
    internal required Action<ListedColumn> Reaches { get; init; }

    /// <summary>An edge was dragged, and the column should be this wide.</summary>
    internal required Action<ListedColumn, double> Widens { get; init; }

    /// <summary>The edge was let go.</summary>
    internal required Action Widened { get; init; }

    /// <summary>The edge was pressed twice: as wide as its longest words.</summary>
    internal required Action<ListedColumn> Fits { get; init; }

    /// <summary>A heading was dropped before another one, or at the end.</summary>
    internal required Action<ListedColumn, ListedColumn?> Moves { get; init; }

    /// <summary>Makes the headings anew, for these columns in this order.</summary>
    internal void Show(IReadOnlyList<ListedColumn> columns, KeptSort? sort)
    {
        var held = _headings.Find(one => one.Heading.IsKeyboardFocused).Column;
        var before = _headings.ToList();
        _headings.Clear();
        _first.Children.Clear();
        _rest.Children.Clear();

        foreach (var column in columns)
        {
            // The same parts again where they say the same: one of them may be held by the mouse right now, and a new one
            // in its place would end the pull after a few pixels.
            var mark = sort?.Id == column.Column.Id ? sort : null;
            var (_, heading, edge) = before.Find(one => one.Column == column);
            heading = heading is not null && Equals(heading.Tag, mark) ? heading : Heading(column, mark);
            edge ??= Edge(column);
            // A line stands between two columns, so the last one in sight has none. It can still be dragged.
            edge.SetResourceReference(StyleProperty, column == columns[^1] ? "HeadingGripLast" : "HeadingGrip");
            var into = _headings.Count == 0 ? _first : _rest;
            into.Children.Add(heading);
            into.Children.Add(edge);
            _headings.Add((column, heading, edge));
        }

        Widen();

        // Sorting by the keyboard makes the headings anew, and the keyboard stays on the one that was pressed.
        Of(held)?.Focus();
    }

    /// <summary>The columns are the same and only their widths are new.</summary>
    internal void Widen()
    {
        foreach (var (column, heading, _) in _headings)
        {
            heading.Width = Math.Max(0, column.Shown - Look.Size("WidthGrip"));
            // Over the words of the column and not over their mark, whose room grows with the letters.
            ((FrameworkElement)heading.Content).Margin = new Thickness(RowLook.Marked(column.Column) ? RowLook.Gutter : 0, 0, 0, 0);
        }

        _behind.Margin = new Thickness(_headings.Count == 0 ? 0 : _headings[0].Column.Shown, 0, 0, 0);
    }

    /// <summary>The list was moved sideways, and the headings go with it. The first one stands still.</summary>
    internal void Across(double by) => _rest.RenderTransform = new TranslateTransform(-by, 0);

    internal Button? Of(ListedColumn? column) => _headings.Find(one => one.Column == column).Heading;

    private Button Heading(ListedColumn column, KeptSort? sort)
    {
        var words = new TextBlock { Text = Texts.Of(column.Column.LabelKey), TextTrimming = TextTrimming.CharacterEllipsis };
        var inside = new DockPanel();

        if (sort is not null)
        {
            var arrow = new Icon();
            arrow.SetResourceReference(Icon.PictureProperty, sort.Descending ? "IconArrowDown" : "IconArrowUp");
            arrow.SetResourceReference(MarginProperty, "GapBeforeSmall");
            DockPanel.SetDock(arrow, Dock.Right);
            inside.Children.Add(arrow);
        }

        inside.Children.Add(words);
        inside.HorizontalAlignment = column.Column.Face == ColumnFace.Number ? HorizontalAlignment.Right : HorizontalAlignment.Left;

        // A narrow column cuts its name, and nowhere else does it stand.
        var heading = new Button { Content = inside, DataContext = column, Tag = sort, ToolTip = words.Text };
        heading.SetResourceReference(StyleProperty, "HeadingButton");
        AutomationProperties.SetName(heading, words.Text);
        AutomationProperties.SetAutomationId(heading, column.Column.Id);
        AutomationProperties.SetItemStatus(heading, sort is null ? string.Empty
            : sort.Descending ? Texts.Of("gui.columns.sorted.down") : Texts.Of("gui.columns.sorted.up"));
        heading.Click += (_, _) => Sorts(column);
        heading.GotKeyboardFocus += (_, _) =>
        {
            if (RowPlace.ByKeys)
            {
                Reaches(column);
            }
        };
        heading.PreviewMouseLeftButtonDown += (_, e) => Press(e.GetPosition(this));
        heading.PreviewMouseMove += (_, e) => e.Handled = e.LeftButton == MouseButtonState.Pressed && Drag(column, e.GetPosition(this));
        heading.PreviewMouseLeftButtonUp += (_, e) => e.Handled = LetGo(e.GetPosition(this));
        heading.LostMouseCapture += (_, _) => Let();

        return heading;
    }

    private Thumb Edge(ListedColumn column)
    {
        var edge = new Thumb { Focusable = false };
        edge.DragDelta += (_, e) => Widens(column, column.Shown + e.HorizontalChange);
        edge.DragCompleted += (_, e) =>
        {
            if (Math.Abs(e.HorizontalChange) > 0)
            {
                Widened();
            }
        };
        edge.MouseDoubleClick += (_, _) => Fits(column);

        return edge;
    }

    internal void Press(Point at) => _pressed = at;

    /// <summary>A pressed heading that moves far enough is on its way to another place, and a line shows where to.</summary>
    internal bool Drag(ListedColumn column, Point at)
    {
        if (_pressed is not { } from
            || (_moving is null && Math.Abs(at.X - from.X) < SystemParameters.MinimumHorizontalDragDistance * 2))
        {
            return false;
        }

        _moving = column;
        Of(column)!.CaptureMouse();
        var before = Before(at.X);
        var left = before is null
            ? _headings[^1].Edge.TranslatePoint(new Point(_headings[^1].Edge.ActualWidth, 0), this).X
            : Of(before)!.TranslatePoint(default, this).X;
        _here.Margin = new Thickness(Math.Max(0, left - (_here.Width / 2)), 0, 0, 0);
        _here.Visibility = Visibility.Visible;

        return true;
    }

    /// <summary>True where a column was moved, so that letting go of it is not also a click that sorts.</summary>
    internal bool LetGo(Point at)
    {
        var moving = _moving;
        Let();

        if (moving is null)
        {
            return false;
        }

        Of(moving)?.ReleaseMouseCapture();
        Moves(moving, Before(at.X));

        return true;
    }

    private void Let()
    {
        (_pressed, _moving) = (null, null);
        _here.Visibility = Visibility.Collapsed;
    }

    /// <summary>The column whose middle is right of the pointer. Past the last one there is none.</summary>
    private ListedColumn? Before(double x) =>
        _headings.Find(one => one.Heading.TranslatePoint(new Point(one.Column.Shown / 2, 0), this).X > x).Column;
}
