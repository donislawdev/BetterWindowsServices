using System.Windows;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>
/// What lies under the words of the rows in sight: which are picked, where the pointer and the keyboard are, which
/// changed a moment ago, and the lines between them. It is drawn at every move of the pointer, so it holds no words.
/// </summary>
internal sealed class RowGround(RowsSheet sheet)
{
    /// <summary>The ground of a row keeps clear of both edges of the list.</summary>
    private const double Aside = 4;

    internal DrawingVisual Picture { get; } = new();

    internal void Draw(IEnumerable<(int Index, EntryRow Row)> shown, int over)
    {
        var (looks, wide) = (sheet.Looks, sheet.Scroll.Room.Width);
        using var at = Picture.RenderOpen();

        foreach (var (index, row) in shown)
        {
            var top = (index * looks.Height) - sheet.Scroll.Down;
            // The row keeps clear of the line below it, so the line never crosses a picked row.
            var ground = new Rect(Aside, top + 1, Math.Max(0, wide - (2 * Aside)), looks.Height - 2 - looks.Pixel);

            if (sheet.Picking.Has(row))
            {
                at.DrawRoundedRectangle(looks.Selected, null, ground, looks.Round, looks.Round);
                at.DrawRoundedRectangle(looks.Accent, null, new Rect(ground.X, top + 8, 3, looks.Height - 16), 1.5, 1.5);
            }
            else if (index == over || row.RecentlyChanged)
            {
                at.DrawRoundedRectangle(row.RecentlyChanged ? looks.Fresh : looks.Hover, null, ground, looks.Round, looks.Round);
            }

            at.DrawRectangle(looks.Rule, null, new Rect(0, top + looks.Height - looks.Pixel, wide, looks.Pixel));

            if (index == sheet.Picking.Current && sheet.IsKeyboardFocused)
            {
                at.DrawRoundedRectangle(null, looks.Focus, Rect.Inflate(ground, -1, -1), looks.Round, looks.Round);
            }
        }
    }
}
