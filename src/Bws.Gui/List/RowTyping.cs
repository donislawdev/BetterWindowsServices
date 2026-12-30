using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace Bws.Gui;

/// <summary>
/// What a key or a press of the mouse does in the list, the way every list of Windows does it.
/// </summary>
internal sealed class RowTyping
{
    /// <summary>Letters typed within this time are one beginning, as in File Explorer.</summary>
    private static readonly TimeSpan Together = TimeSpan.FromSeconds(1);

    private readonly RowsSheet _sheet;
    private string _typed = string.Empty;
    private long _typedAt;

    internal RowTyping(RowsSheet sheet) => _sheet = sheet;

    internal void Pressed(Point at, MouseButton button, ModifierKeys modifiers, bool twice = false)
    {
        var picking = _sheet.Picking;
        var index = _sheet.At(at);

        if (index < 0)
        {
            return;
        }

        if (button == MouseButton.Left)
        {
            picking.Go(index, modifiers.HasFlag(ModifierKeys.Shift), modifiers.HasFlag(ModifierKeys.Control));
            _sheet.Place.Went();

            if (twice)
            {
                _sheet.Open(picking.Rows[index]);
            }
        }
        else if (button == MouseButton.Right && !picking.Has(picking.Rows[index]))
        {
            // On one of several picked rows the menu is for all of them.
            picking.Go(index);
            _sheet.Place.Went();
        }
    }

    internal bool Key(Key key, ModifierKeys modifiers)
    {
        var picking = _sheet.Picking;

        if (picking.Rows.Count == 0 || modifiers.HasFlag(ModifierKeys.Alt))
        {
            return false;
        }

        var also = modifiers.HasFlag(ModifierKeys.Control);

        if (key == System.Windows.Input.Key.Enter && modifiers == ModifierKeys.None && picking.CurrentRow is { } row)
        {
            _sheet.Open(row);

            return true;
        }

        if (To(key) is { } to)
        {
            to = Math.Clamp(to, 0, picking.Rows.Count - 1);

            if (also && !modifiers.HasFlag(ModifierKeys.Shift))
            {
                // The keyboard goes on and leaves what is picked alone. Ctrl and space then adds the row it stands on.
                picking.Look(to);
            }
            else
            {
                picking.Go(to, modifiers.HasFlag(ModifierKeys.Shift), also);
            }
        }
        else if (key == System.Windows.Input.Key.Space && also && picking.Current >= 0)
        {
            picking.Go(picking.Current, also: true);
        }
        else if (key == System.Windows.Input.Key.A && modifiers == ModifierKeys.Control)
        {
            picking.Only(picking.Rows);

            return true;
        }
        else
        {
            return false;
        }

        _sheet.Place.Went();

        return true;
    }

    /// <summary>Letters typed on the list go to the first row that begins with them.</summary>
    internal bool Letter(string text)
    {
        if (text.Length == 0 || char.IsControl(text[0]) || _sheet.Shown.Count == 0 || (text == " " && _typed.Length == 0))
        {
            return false;
        }

        _typed = Stopwatch.GetElapsedTime(_typedAt) > Together ? text : _typed + text;
        _typedAt = Stopwatch.GetTimestamp();
        var index = _sheet.Picking.Beginning(_typed, row => RowLook.Words(row, _sheet.Shown[0].Column));

        if (index >= 0)
        {
            _sheet.Picking.Go(index);
            _sheet.Place.Went();
        }

        return true;
    }

    private int? To(Key key)
    {
        var current = _sheet.Picking.Current;
        var page = Math.Max(1, (int)(_sheet.Scroll.Room.Height / _sheet.Looks.Height) - 1);

        return key switch
        {
            System.Windows.Input.Key.Down => current + 1,
            System.Windows.Input.Key.Up => current - 1,
            System.Windows.Input.Key.PageDown => current + page,
            System.Windows.Input.Key.PageUp => current - page,
            System.Windows.Input.Key.Home => 0,
            System.Windows.Input.Key.End => int.MaxValue,
            _ => null,
        };
    }
}
