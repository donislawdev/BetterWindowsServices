namespace Bws.Gui;

/// <summary>
/// How much room the words of a column ask for, in the letters of the theme. The one thing about columns that cannot be
/// worked out without letters, so it stands beside the list, and the rest is arithmetic (<see cref="ColumnRoom"/>).
/// </summary>
internal sealed class ColumnNeeds
{
    private readonly Dictionary<string, HashSet<string>> _met = new(StringComparer.Ordinal);
    private readonly RowsSheet _rows;
    private readonly ColumnRoom _room;

    internal ColumnNeeds(RowsSheet rows, ColumnRoom room) => (_rows, _room) = (rows, room);

    /// <summary>
    /// How many times as large as usual the letters are. Wide letters get wider columns only where that leaves nothing
    /// out of sight.
    /// </summary>
    internal double Words
    {
        get
        {
            var (text, wide) = (Look.Now.Text, Look.Now.Text * Look.Wide);
            var stay = _room.Columns.Where(column => column.Chosen && ColumnStarts.Of(column.Column).Leaves == 0);

            return stay.Sum(column => column.Least(wide)) <= _rows.ActualWidth ? wide : text;
        }
    }

    /// <summary>
    /// Meets the words of the columns that hold only a few known ones. Every word is measured once, and once more when
    /// the letters change. What a column asks for only grows, so nothing moves while somebody types into the search box.
    /// </summary>
    internal void Meet(IReadOnlyCollection<EntryRow> rows, bool anew)
    {
        // A hidden column forgets too, and is measured in the new letters when somebody chooses it.
        foreach (var column in anew ? _room.Columns : [])
        {
            column.Asks = 0;
        }

        foreach (var column in _room.Columns.Where(column => column.Chosen && RowLook.FewWords(column.Column)))
        {
            if (!_met.TryGetValue(column.Column.Id, out var met))
            {
                met = new HashSet<string>(StringComparer.Ordinal);
                _met.Add(column.Column.Id, met);
            }

            var fresh = rows.Select(row => RowLook.Words(row, column.Column)).Where(met.Add).ToList();
            var all = column.Asks == 0;
            var widest = (all ? met : (IEnumerable<string>)fresh).Select(word => _rows.Looks.Takes(word, column.Column)).DefaultIfEmpty().Max();
            column.Asks = all ? widest : Math.Max(column.Asks, widest);
        }
    }

    /// <summary>The width that shows every value of this column whole, and its heading, as far as the list is that wide.</summary>
    internal double Longest(IReadOnlyCollection<EntryRow> rows, ListedColumn column) => Math.Min(
        _rows.ActualWidth,
        rows.Select(row => _rows.Looks.Takes(RowLook.Words(row, column.Column), column.Column))
            .Append(_rows.Looks.Takes(Texts.Of(column.Column.LabelKey), column.Column) + Look.Size("IconNormal"))
            .Max());
}
