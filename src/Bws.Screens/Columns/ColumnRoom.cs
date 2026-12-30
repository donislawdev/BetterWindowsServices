namespace Bws.Screens;

/// <summary>One column as it stands in the list now.</summary>
internal sealed class ListedColumn
{
    internal ListedColumn(Column column, bool chosen, ColumnWidth? kept)
    {
        Column = column;
        Chosen = chosen;
        Kept = kept;
    }

    internal Column Column { get; }

    /// <summary>Whether somebody wants to see it. Whether there is room for it is <see cref="Shown"/>.</summary>
    internal bool Chosen { get; set; }

    /// <summary>What a person set, or nothing for a column nobody touched.</summary>
    internal ColumnWidth? Kept { get; set; }

    /// <summary>
    /// What its longest word takes, for a column of a few known words. English is short: the same words in another
    /// language, or in larger letters, get the width they need and not three dots in every row.
    /// </summary>
    internal double Asks { get; set; }

    /// <summary>How wide it is on the screen. Nothing for one that is not chosen or found no room.</summary>
    internal double Shown { get; set; }

    internal bool Fixed => Kept is { IsShare: false };

    internal double Share => Fixed ? 0 : Kept?.Value ?? ColumnStarts.Of(Column).Share;

    internal double Most => Kept is null ? ColumnStarts.Of(Column).Most : double.PositiveInfinity;

    /// <summary>The least it takes when words are this many times as large as Windows draws them.</summary>
    internal double Least(double words) =>
        Fixed ? Kept!.Value.Value * words : Math.Max(ColumnStarts.Of(Column).Least * words, Asks);
}

/// <summary>
/// Who gets how much room in the list, and what of it is kept in the settings file.
///
/// <b>Arithmetic and nothing else</b>: no pixel, no letter and no window, so it is checked over any set of columns in
/// any width without drawing one, and a list in a terminal can ask it the same question in characters.
/// </summary>
internal sealed class ColumnRoom
{
    /// <summary>Narrower than this a column could no longer be taken hold of to widen it again.</summary>
    internal const double Narrowest = 60;

    private readonly List<ListedColumn> _columns = [];

    /// <summary>Every column there is, in the order of the list, the ones nobody chose included.</summary>
    internal IReadOnlyList<ListedColumn> Columns => _columns;

    internal KeptSort? Sort { get; set; }

    /// <summary>Takes a layout over and says which widths of it could not be read. Those columns start as new ones.</summary>
    internal IReadOnlyList<string> Take(ColumnLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var refused = new List<string>();
        _columns.Clear();

        foreach (var kept in layout.Columns)
        {
            if (Screens.Columns.Of(kept.Id) is not { } column)
            {
                continue;
            }

            var width = ColumnWidth.Parsed(kept.Width);
            if (width is null && kept.Width is not null)
            {
                refused.Add(kept.Id);
            }

            _columns.Add(new ListedColumn(column, kept.Shown, Holdable(width)));
        }

        Sort = layout.Sort;

        return refused;
    }

    /// <summary>A width from the settings file can be one no hand could set, and that column could not be widened again.</summary>
    private static ColumnWidth? Holdable(ColumnWidth? width) =>
        width is { IsShare: false, Value: < Narrowest } ? new ColumnWidth(Narrowest, IsShare: false) : width;

    /// <summary>What there is to keep: the order, what is chosen, the widths a person set and the sorting.</summary>
    internal ColumnLayout Layout() => new(
        [.. _columns.Select(column => new KeptColumn(column.Column.Id, column.Chosen, column.Kept?.ToString()))], Sort);

    /// <summary>
    /// Gives every column its width for this much room. True when one of them changed.
    ///
    /// Those that hold a few known words get what they need. What is left goes to the others by their share, and one
    /// that is full passes the rest on. Where there is not even room for what they need, some leave, in their order.
    /// Where that is not enough either, the list is wider than its room and can be moved sideways.
    /// </summary>
    /// <param name="words">How many times as large as usual the letters are.</param>
    internal bool Fit(double room, double words)
    {
        var stay = _columns.Where(column => column.Chosen).ToList();

        while (stay.Sum(column => column.Least(words)) > room && First(stay) is { } leaves)
        {
            stay.Remove(leaves);
        }

        var given = Shared(stay, room, words);
        var changed = false;

        foreach (var column in _columns)
        {
            var wide = Math.Floor(given.GetValueOrDefault(column));
            changed |= Math.Abs(wide - column.Shown) >= 1;
            column.Shown = wide;
        }

        return changed;
    }

    /// <summary>A person dragged the edge of a column. From then on it stays as wide as it was set.</summary>
    internal void Drag(ListedColumn column, double wide, double words)
    {
        ArgumentNullException.ThrowIfNull(column);

        column.Kept = new ColumnWidth(Math.Clamp(Math.Round(wide / words), Narrowest, ColumnWidth.Widest), IsShare: false);
    }

    /// <summary>Puts a column before another one, or at the end when there is no other.</summary>
    internal bool Move(ListedColumn column, ListedColumn? before)
    {
        ArgumentNullException.ThrowIfNull(column);

        if (column == before)
        {
            return false;
        }

        var was = _columns.IndexOf(column);
        _columns.RemoveAt(was);
        var at = before is null ? _columns.Count : _columns.IndexOf(before);
        _columns.Insert(at, column);

        return at != was;
    }

    /// <summary>The one that leaves next. The last column of the list never does.</summary>
    private static ListedColumn? First(List<ListedColumn> stay) => stay.Count == 1
        ? null
        : stay.Where(column => ColumnStarts.Of(column.Column).Leaves > 0).MinBy(column => ColumnStarts.Of(column.Column).Leaves);

    private static Dictionary<ListedColumn, double> Shared(List<ListedColumn> stay, double room, double words)
    {
        var given = stay.ToDictionary(column => column, column => column.Least(words));
        var open = stay.Where(column => column.Share > 0).ToList();
        var left = room - given.Values.Sum();

        while (left > 0 && open.Count > 0)
        {
            var shares = open.Sum(column => column.Share);
            // The one that is full keeps its most and leaves the sharing, unless it is the last one in it.
            var full = open.Count == 1 ? [] : open.Where(column => given[column] + (left * column.Share / shares) > column.Most * words).ToList();

            if (full.Count == 0 || full.Count == open.Count)
            {
                open.ForEach(column => given[column] += left * column.Share / shares);

                break;
            }

            foreach (var column in full)
            {
                var most = Math.Max(given[column], column.Most * words);
                left -= most - given[column];
                given[column] = most;
                open.Remove(column);
            }
        }

        return given;
    }
}
