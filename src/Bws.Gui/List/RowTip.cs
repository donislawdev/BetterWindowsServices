using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace Bws.Gui;

/// <summary>
/// The small words over a cell: the whole text of one that had to be cut, what a mark means, the form an account was
/// written in. Nothing for the rest, because a tip that repeats what is already read is in the way of the next row.
/// </summary>
internal sealed class RowTip
{
    /// <summary>As long as Windows waits before it says anything over a control.</summary>
    private readonly DispatcherTimer _soon = new() { Interval = TimeSpan.FromMilliseconds(500) };

    private readonly RowsSheet _sheet;
    private ToolTip? _tip;

    internal RowTip(RowsSheet sheet)
    {
        _sheet = sheet;
        _soon.Tick += (_, _) => Show();
    }

    /// <summary>The pointer moved. What is said about where it was goes, and what is under it now is said in a moment.</summary>
    internal void Soon()
    {
        Hide();
        _soon.Start();
    }

    internal void Hide()
    {
        _soon.Stop();

        if (_tip is not null)
        {
            _tip.IsOpen = false;
        }
    }

    /// <summary>What there is to say about a cell, or nothing.</summary>
    internal static string? For(EntryRow row, ListedColumn column, RowLook looks)
    {
        if (column.Column.Face == ColumnFace.Status && row.AgainstShape == CellShapes.Against)
        {
            return Texts.Of("gui.against.mark.yes");
        }

        if (column.Column.Face == ColumnFace.StartType && row.StartShape == CellShapes.Missing)
        {
            return Texts.Of("gui.start.mark.missing");
        }

        if (column.Column.Holds?.Invoke(row.Entry) is { } held)
        {
            return Texts.Of("gui.cell.held", held);
        }

        var words = RowLook.Words(row, column.Column);

        return looks.Takes(words, column.Column) > column.Shown + 1 ? words : null;
    }

    private void Show()
    {
        _soon.Stop();
        var point = Mouse.GetPosition(_sheet);
        var index = _sheet.At(point);

        if (index < 0 || _sheet.ColumnAt(point.X) is not { } column || For(_sheet.Picking.Rows[index], column, _sheet.Looks) is not { } words)
        {
            return;
        }

        _tip ??= new ToolTip { Placement = PlacementMode.Relative, PlacementTarget = _sheet };
        _tip.Content = words;
        _tip.HorizontalOffset = point.X + 12;
        _tip.VerticalOffset = ((index + 1) * _sheet.Looks.Height) - _sheet.Scroll.Down + 4;
        _tip.IsOpen = true;
    }
}
