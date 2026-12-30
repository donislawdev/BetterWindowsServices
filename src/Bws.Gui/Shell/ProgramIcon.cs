using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bws.Gui;

/// <summary>
/// The program's own icon beside its name. The file holds it drawn in ten sizes, and this shows the one drawn for the
/// pixels it stands on, because a larger one squeezed into sixteen units is a smudge.
/// </summary>
public sealed class ProgramIcon : Image
{
    /// <summary>The name of the assembly is said, because a test shows the window from another program.</summary>
    private static readonly Uri File = new($"pack://application:,,,/{typeof(ProgramIcon).Assembly.GetName().Name};component/bws.ico");

    public ProgramIcon()
    {
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        Loaded += (_, _) => Take(VisualTreeHelper.GetDpi(this));
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Take(newDpi);
    }

    private void Take(DpiScale screen)
    {
        var pixels = (int)Math.Round(Width * screen.PixelsPerDip);

        if (Source is BitmapFrame now && now.PixelWidth == pixels)
        {
            return;
        }

        var drawn = BitmapDecoder.Create(File, BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand).Frames;
        Source = drawn.Where(frame => frame.PixelWidth >= pixels).MinBy(frame => frame.PixelWidth) ?? drawn.MaxBy(frame => frame.PixelWidth);
    }
}
