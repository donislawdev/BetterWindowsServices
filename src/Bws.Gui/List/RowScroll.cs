using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>
/// How far down and across the list has been moved, and the short way there after a turn of the wheel.
///
/// <b>Moving takes no layout pass.</b> The rows are pictures, so a step is one offset and the few rows that came into
/// sight. That is why the list has two plain bars of its own and not the scrolling container of WPF, which measures
/// what it holds.
/// </summary>
internal sealed class RowScroll
{
    /// <summary>What the wheel is asked to turn by for one step, in the numbers of Windows.</summary>
    private const double Notch = 120;

    /// <summary>The part of the way that is left, taken in every picture of the screen. It gets there in a tenth of a second.</summary>
    private const double Part = 0.34;

    private double _scale = 1;
    private double _wanted;
    private bool _moving;

    internal event EventHandler? Moved;

    /// <summary>What can be seen at once.</summary>
    internal Size Room { get; private set; }

    /// <summary>Everything there is to see.</summary>
    internal Size Whole { get; private set; }

    internal double Down { get; private set; }

    internal double Across { get; private set; }

    internal double MostDown => Math.Max(0, Whole.Height - Room.Height);

    internal double MostAcross => Math.Max(0, Whole.Width - Room.Width);

    /// <summary>Another size of the window or of the list. Where it stood is kept as far as there still is such a place.</summary>
    internal void Fit(Size room, Size whole, double scale)
    {
        (Room, Whole, _scale) = (room, whole, scale);
        To(Across, Down);
    }

    /// <summary>Goes there at once.</summary>
    internal void To(double across, double down)
    {
        Rest();
        Put(across, down);
    }

    /// <summary>The wheel was turned. Windows says how many rows that is, and whether this person wants to see movement.</summary>
    internal void Turn(int by, double row)
    {
        var lines = SystemParameters.WheelScrollLines;
        // Below nothing means a page at a time.
        var step = lines < 0 ? Room.Height : lines * row;
        _wanted = Math.Clamp((_moving ? _wanted : Down) - (by / Notch * step), 0, MostDown);

        if (!SystemParameters.ClientAreaAnimation)
        {
            Put(Across, _wanted);
        }
        else if (!_moving)
        {
            _moving = true;
            CompositionTarget.Rendering += Glide;
        }
    }

    internal static bool Sideways => Keyboard.Modifiers == ModifierKeys.Shift;

    /// <summary>Nothing moves by itself any more. Without it a list that was closed would go on being drawn.</summary>
    internal void Rest()
    {
        if (_moving)
        {
            _moving = false;
            CompositionTarget.Rendering -= Glide;
        }
    }

    private void Glide(object? sender, EventArgs e)
    {
        var left = _wanted - Down;

        if (Math.Abs(left) <= 1)
        {
            Rest();
            Put(Across, _wanted);

            return;
        }

        Put(Across, Down + (Math.Sign(left) * Math.Max(1, Math.Abs(left) * Part)));
    }

    private void Put(double across, double down)
    {
        // On a whole pixel of the screen, or the words blur while the list moves.
        double Pixel(double at, double most) => Math.Round(Math.Clamp(at, 0, most) * _scale) / _scale;

        (Across, Down) = (Pixel(across, MostAcross), Pixel(down, MostDown));
        Moved?.Invoke(this, EventArgs.Empty);
    }
}
