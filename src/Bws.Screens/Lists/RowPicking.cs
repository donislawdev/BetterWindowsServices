namespace Bws.Screens;

/// <summary>
/// Which rows of the list are picked, and where the keyboard stands among them. The same rules as the lists of Windows:
/// a click picks one, Shift takes everything between, Ctrl adds or takes back a single one.
///
/// <b>It knows no window</b>, so a list drawn in a terminal picks by the same rules, and they are checked without either.
/// </summary>
internal sealed class RowPicking
{
    private readonly HashSet<EntryRow> _picked = [];
    private int _anchor = -1;

    /// <summary>Other rows are picked than a moment ago.</summary>
    internal event EventHandler? Changed;

    /// <summary>The rows of the list, in the order they stand on the screen.</summary>
    internal IReadOnlyList<EntryRow> Rows { get; private set; } = [];

    /// <summary>Where the keyboard stands, or below nothing where it has not been yet.</summary>
    internal int Current { get; private set; } = -1;

    internal EntryRow? CurrentRow => Current >= 0 ? Rows[Current] : null;

    internal int Count => _picked.Count;

    /// <summary>In the order of the screen, whichever order they were picked in, so a plan reads like the list.</summary>
    internal IReadOnlyList<EntryRow> Picked => _picked.Count == 0 ? [] : [.. Rows.Where(_picked.Contains)];

    internal bool Has(EntryRow row) => _picked.Contains(row);

    internal int IndexOf(EntryRow? row)
    {
        for (var index = 0; row is not null && index < Rows.Count; index++)
        {
            if (ReferenceEquals(Rows[index], row))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Other rows, or the same in another order. What is picked stays picked as long as it is in the list, and what
    /// left it is let go of: nothing may be planned for a service nobody can see.
    /// </summary>
    internal void Follow(IReadOnlyList<EntryRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var (current, anchor) = (CurrentRow, _anchor >= 0 ? Rows[_anchor] : null);
        var before = _picked.Count;
        Rows = rows;
        _picked.IntersectWith(rows);
        Current = IndexOf(current);
        _anchor = IndexOf(anchor) is >= 0 and var stayed ? stayed : Current;

        if (_picked.Count != before)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Goes to a row and picks it.</summary>
    /// <param name="index">The row.</param>
    /// <param name="through">Shift: with everything between it and where the picking began.</param>
    /// <param name="also">Ctrl: beside what is picked already, and a picked one is taken back.</param>
    internal void Go(int index, bool through = false, bool also = false)
    {
        if (index < 0 || index >= Rows.Count)
        {
            return;
        }

        if (!also)
        {
            _picked.Clear();
        }

        // Somebody who came by the keyboard stands on a row and picked none, and picks from there on.
        _anchor = _anchor < 0 ? Current : _anchor;

        if (through && _anchor >= 0)
        {
            for (var at = Math.Min(_anchor, index); at <= Math.Max(_anchor, index); at++)
            {
                _picked.Add(Rows[at]);
            }
        }
        else
        {
            if (!_picked.Add(Rows[index]))
            {
                _picked.Remove(Rows[index]);
            }

            _anchor = index;
        }

        Current = index;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Goes to a row and picks nothing. With it several rows are picked by the keyboard alone.</summary>
    internal void Look(int index)
    {
        if (index >= 0 && index < Rows.Count)
        {
            Current = index;
        }
    }

    /// <summary>Exactly these. The keyboard stays where it is when that row is one of them, and goes to the first of them when not.</summary>
    internal void Only(IEnumerable<EntryRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        _picked.Clear();
        _picked.UnionWith(rows);
        _picked.IntersectWith(Rows);
        Current = CurrentRow is { } stood && _picked.Contains(stood) ? Current : IndexOf(Rows.FirstOrDefault(_picked.Contains));
        _anchor = Current;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// The next row whose words begin with what was typed. The same letter pressed again and again goes from one to the
    /// next, and several typed quickly are one beginning.
    /// </summary>
    internal int Beginning(string typed, Func<EntryRow, string> reads)
    {
        ArgumentException.ThrowIfNullOrEmpty(typed);
        ArgumentNullException.ThrowIfNull(reads);

        var next = typed.All(letter => letter == typed[0]);
        var words = next ? typed[..1] : typed;

        for (var step = next ? 1 : 0; step <= Rows.Count; step++)
        {
            var index = (Math.Max(next ? -1 : 0, Current) + step) % Math.Max(1, Rows.Count);

            if (index >= 0 && index < Rows.Count && reads(Rows[index]).StartsWith(words, StringComparison.CurrentCultureIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }
}
