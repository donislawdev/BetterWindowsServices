using System.Windows;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>
/// The colours of a button in the two states its own properties have no place for. With them one template serves every
/// kind of button, and a new kind is a few colours.
/// </summary>
public static class Paint
{
    /// <summary>The ground under the pointer.</summary>
    public static readonly DependencyProperty OverProperty = Colour("Over");

    /// <summary>The ground of a button that cannot be pressed now.</summary>
    public static readonly DependencyProperty OffProperty = Colour("Off");

    /// <summary>The line around a button that cannot be pressed now.</summary>
    public static readonly DependencyProperty OffLineProperty = Colour("OffLine");

    public static Brush? GetOver(DependencyObject on) => (Brush?)on.GetValue(OverProperty);

    public static void SetOver(DependencyObject on, Brush? value) => on.SetValue(OverProperty, value);

    public static Brush? GetOff(DependencyObject on) => (Brush?)on.GetValue(OffProperty);

    public static void SetOff(DependencyObject on, Brush? value) => on.SetValue(OffProperty, value);

    public static Brush? GetOffLine(DependencyObject on) => (Brush?)on.GetValue(OffLineProperty);

    public static void SetOffLine(DependencyObject on, Brush? value) => on.SetValue(OffLineProperty, value);

    private static DependencyProperty Colour(string name) =>
        DependencyProperty.RegisterAttached(name, typeof(Brush), typeof(Paint), new PropertyMetadata(Brushes.Transparent));
}
