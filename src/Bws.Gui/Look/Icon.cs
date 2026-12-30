using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>
/// One picture of the window: a line drawing on a 20 by 20 grid in the colour of the words beside it. One element and
/// no font, where the icon control of the library brings two fonts of 2.5 MB.
///
/// A line that lies between two pixels of the screen is drawn as two grey ones, and at 100 % that is most lines. So the
/// straight ones are moved onto whole pixels for the scale of the monitor the window stands on, as a font does with its
/// letters, and once more when the window is dragged to a monitor with another scale (<see cref="IconFit"/>).
/// </summary>
public sealed class Icon : FrameworkElement
{
    public static readonly DependencyProperty PictureProperty =
        DependencyProperty.Register(nameof(Picture), typeof(Geometry), typeof(Icon), Redrawn(null));

    public static readonly DependencyProperty FilledProperty =
        DependencyProperty.Register(nameof(Filled), typeof(bool), typeof(Icon), Redrawn(false));

    public static readonly DependencyProperty OutlinedProperty =
        DependencyProperty.Register(nameof(Outlined), typeof(bool), typeof(Icon), Redrawn(true));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(double),
        typeof(Icon),
        new FrameworkPropertyMetadata(16.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(Icon),
        new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    static Icon()
    {
        IsHitTestVisibleProperty.OverrideMetadata(typeof(Icon), new UIPropertyMetadata(false));
        VerticalAlignmentProperty.OverrideMetadata(typeof(Icon), new FrameworkPropertyMetadata(VerticalAlignment.Center));
    }

    public Icon()
    {
        SetResourceReference(SizeProperty, "IconNormal");
        Look.Follow(this, InvalidateVisual);
    }

    public Geometry? Picture
    {
        get => (Geometry?)GetValue(PictureProperty);
        set => SetValue(PictureProperty, value);
    }

    public bool Filled
    {
        get => (bool)GetValue(FilledProperty);
        set => SetValue(FilledProperty, value);
    }

    /// <summary>False only for the mark of somebody else, which is filled and may not be drawn thicker than it is.</summary>
    public bool Outlined
    {
        get => (bool)GetValue(OutlinedProperty);
        set => SetValue(OutlinedProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    protected override Size ArrangeOverride(Size finalSize) => new(Size, Size);

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Picture is not { } picture)
        {
            return;
        }

        var screen = VisualTreeHelper.GetDpi(this).PixelsPerDip * Look.Now.Whole;
        var pixels = Math.Max(1, (int)Math.Round(Size * screen));
        // The same line at every size of the picture, or a large icon looks bolder than the words beside it.
        // One pixel up to 125 %, two from 150 % on: rounded the usual way 125 % got two, and looked bold.
        var line = Math.Max(1, (int)((1.25 * screen) + 0.3));
        var pen = new Pen(Foreground, line) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };

        drawingContext.PushTransform(new ScaleTransform(1 / screen, 1 / screen));
        drawingContext.DrawGeometry(Filled ? Foreground : null, Outlined ? pen : null, IconFit.Of(picture, pixels, line));
        drawingContext.Pop();
    }

    private static FrameworkPropertyMetadata Redrawn(object? at) => new(at, FrameworkPropertyMetadataOptions.AffectsRender);
}
