using System.Windows;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>What a line of the menu on the left can say beside its word and its picture.</summary>
public static class Nav
{
    /// <summary>The colour of the picture, where it is another one than that of the word.</summary>
    public static readonly DependencyProperty PaintProperty = Of<Brush?>("Paint", null);

    /// <summary>The picture is filled and not only drawn in lines.</summary>
    public static readonly DependencyProperty FilledProperty = Of("Filled", false);

    /// <summary>False only for the mark of somebody else, which has no lines of its own.</summary>
    public static readonly DependencyProperty OutlinedProperty = Of("Outlined", true);

    /// <summary>The line opens the browser and no page here.</summary>
    public static readonly DependencyProperty LeavesProperty = Of("Leaves", false);

    /// <summary>This is the page that is open.</summary>
    public static readonly DependencyProperty HereProperty = Of("Here", false);

    /// <summary>What stands on the right, such as how many there are.</summary>
    public static readonly DependencyProperty CountProperty = Of("Count", string.Empty);

    /// <summary>There is no room for words. Said once on the menu, and every line of it hears it.</summary>
    public static readonly DependencyProperty NarrowProperty = DependencyProperty.RegisterAttached(
        "Narrow",
        typeof(bool),
        typeof(Nav),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static Brush? GetPaint(DependencyObject on) => (Brush?)on.GetValue(PaintProperty);

    public static void SetPaint(DependencyObject on, Brush? value) => on.SetValue(PaintProperty, value);

    public static bool GetFilled(DependencyObject on) => (bool)on.GetValue(FilledProperty);

    public static void SetFilled(DependencyObject on, bool value) => on.SetValue(FilledProperty, value);

    public static bool GetOutlined(DependencyObject on) => (bool)on.GetValue(OutlinedProperty);

    public static void SetOutlined(DependencyObject on, bool value) => on.SetValue(OutlinedProperty, value);

    public static bool GetLeaves(DependencyObject on) => (bool)on.GetValue(LeavesProperty);

    public static void SetLeaves(DependencyObject on, bool value) => on.SetValue(LeavesProperty, value);

    public static bool GetHere(DependencyObject on) => (bool)on.GetValue(HereProperty);

    public static void SetHere(DependencyObject on, bool value) => on.SetValue(HereProperty, value);

    public static string GetCount(DependencyObject on) => (string)on.GetValue(CountProperty);

    public static void SetCount(DependencyObject on, string value) => on.SetValue(CountProperty, value);

    public static bool GetNarrow(DependencyObject on) => (bool)on.GetValue(NarrowProperty);

    public static void SetNarrow(DependencyObject on, bool value) => on.SetValue(NarrowProperty, value);

    private static DependencyProperty Of<T>(string name, T at) =>
        DependencyProperty.RegisterAttached(name, typeof(T), typeof(Nav), new PropertyMetadata(at));
}
