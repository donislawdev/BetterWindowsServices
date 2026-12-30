using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bws.Gui;

/// <summary>
/// The words of the rows in sight, as pictures: drawn when a row comes into sight and only moved after that.
///
/// <b>The first column stands still when the list is moved sideways</b>, or the values further right would belong to
/// nobody. So a row is two pictures, one for its name and one for the rest.
/// </summary>
internal sealed class RowPictures
{
    private readonly ContainerVisual _rest = new();
    private readonly SortedDictionary<int, Picture> _shown = [];
    private readonly Stack<Picture> _spare = new();
    private readonly HashSet<EntryRow> _changed = [];
    private readonly RowsSheet _sheet;
    private readonly Action _repainted;

    /// <param name="sheet">The list these are the rows of.</param>
    /// <param name="repainted">A row in sight says something else than before.</param>
    internal RowPictures(RowsSheet sheet, Action repainted)
    {
        (_sheet, _repainted) = (sheet, repainted);
        Behind.Children.Add(_rest);
    }

    /// <summary>The first column.</summary>
    internal ContainerVisual Names { get; } = new();

    /// <summary>The other columns, which go behind the first one when the list is moved sideways.</summary>
    internal ContainerVisual Behind { get; } = new();

    /// <summary>The rows in sight by where they stand in the list, from the top.</summary>
    internal IEnumerable<(int Index, EntryRow Row)> Shown => _shown.Select(one => (one.Key, one.Value.Row!));

    internal IEnumerable<int> Indexes => _shown.Keys;

    /// <summary>Nothing is drawn any more, and no row is listened to.</summary>
    internal void Clear()
    {
        foreach (var index in _shown.Keys.ToList())
        {
            PutAway(index);
        }
    }

    /// <summary>Draws the rows that came into sight, lets go of those that left it, and moves the rest.</summary>
    internal void Settle()
    {
        if (PresentationSource.FromVisual(_sheet) is null)
        {
            // Not on the screen. A drawn row is listened to, and the rows live as long as the program, so they would hold
            // a list nobody sees. It is drawn when its page is opened.
            return;
        }

        var (scroll, height, rows) = (_sheet.Scroll, _sheet.Looks.Height, _sheet.Picking.Rows);
        var first = (int)(scroll.Down / height);
        var last = Math.Min(rows.Count - 1, (int)((scroll.Down + scroll.Room.Height) / height));

        foreach (var index in _shown.Keys.Where(index => index < first || index > last).ToList())
        {
            PutAway(index);
        }

        for (var index = first; index <= last; index++)
        {
            if (!_shown.ContainsKey(index))
            {
                Draw(index, rows[index], height);
            }
        }

        Names.Offset = new Vector(0, -scroll.Down);
        _rest.Offset = new Vector(-scroll.Across, -scroll.Down);
        var still = _sheet.Shown.Count == 0 ? 0 : _sheet.Shown[0].Shown;
        Behind.Clip = scroll.Across > 0
            ? new RectangleGeometry(new Rect(still, 0, Math.Max(0, scroll.Room.Width - still), scroll.Room.Height))
            : null;
    }

    private void Draw(int index, EntryRow row, double height)
    {
        if (!_spare.TryPop(out var picture))
        {
            picture = new Picture(new DrawingVisual(), new DrawingVisual());
            Names.Children.Add(picture.Name);
            _rest.Children.Add(picture.Rest);
        }

        picture.Row = row;
        Paint(picture);
        picture.Name.Offset = picture.Rest.Offset = new Vector(0, index * height);
        _shown.Add(index, picture);
        // Only the rows in sight are listened to: there are thirty of them, and eight hundred in the list.
        row.PropertyChanged += Changed;
    }

    private void Paint(Picture picture)
    {
        var left = 0.0;

        using var name = picture.Name.RenderOpen();
        using var rest = picture.Rest.RenderOpen();

        foreach (var column in _sheet.Shown)
        {
            _sheet.Looks.Cell(left == 0 ? name : rest, picture.Row!, column.Column, left == 0, left, column.Shown);
            left += column.Shown;
        }
    }

    private void PutAway(int index)
    {
        _shown.Remove(index, out var picture);
        picture!.Row!.PropertyChanged -= Changed;
        picture.Row = null;
        picture.Name.RenderOpen().Close();
        picture.Rest.RenderOpen().Close();
        _spare.Push(picture);
    }

    /// <summary>A service changed while its row is in sight. One change says several things at once, and it is drawn once.</summary>
    private void Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (_changed.Count == 0)
        {
            _ = _sheet.Dispatcher.BeginInvoke(DispatcherPriority.Render, Repaint);
        }

        _changed.Add((EntryRow)sender!);
    }

    private void Repaint()
    {
        foreach (var picture in _shown.Values.Where(picture => _changed.Contains(picture.Row!)))
        {
            Paint(picture);
        }

        _changed.Clear();
        _repainted();
    }

    /// <summary>A row on the screen: its name, which stands still sideways, and the rest of it.</summary>
    private sealed record Picture(DrawingVisual Name, DrawingVisual Rest)
    {
        internal EntryRow? Row { get; set; }
    }
}
