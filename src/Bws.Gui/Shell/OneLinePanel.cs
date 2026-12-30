using System.Windows;
using System.Windows.Controls;

namespace Bws.Gui;

/// <summary>
/// One line of things of which only as many are shown as fit, and always the last one, which leads to the rest. Nothing
/// is cut in half and nothing goes to a second line, so what stands under it does not move when the window is resized.
/// </summary>
public sealed class OneLinePanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var free = new Size(double.PositiveInfinity, availableSize.Height);

        foreach (UIElement child in InternalChildren)
        {
            child.Measure(free);
        }

        var shown = Fitting(availableSize.Width);
        return new Size(shown.Sum(child => child.DesiredSize.Width), shown.Select(child => child.DesiredSize.Height).DefaultIfEmpty().Max());
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var shown = Fitting(finalSize.Width);
        var left = 0.0;

        foreach (UIElement child in InternalChildren)
        {
            var fits = shown.Contains(child);
            child.Arrange(fits ? new Rect(left, 0, child.DesiredSize.Width, finalSize.Height) : default);
            left += fits ? child.DesiredSize.Width : 0;
            // What is not on the screen is not reached by Tab either.
            child.IsEnabled = fits;
        }

        return finalSize;
    }

    private HashSet<UIElement> Fitting(double room)
    {
        var all = InternalChildren.Cast<UIElement>().ToList();

        if (all.Count == 0)
        {
            return [];
        }

        // Half a pixel of grace, because the widths are sums of rounded numbers.
        var left = room - all[^1].DesiredSize.Width + 0.5;
        return [.. all.Take(all.Count - 1).TakeWhile(child => (left -= child.DesiredSize.Width) >= 0), all[^1]];
    }
}
