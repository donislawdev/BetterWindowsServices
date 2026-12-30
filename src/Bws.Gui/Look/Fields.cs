using System.Windows;
using System.Windows.Controls;

namespace Bws.Gui;

/// <summary>What a field has beside its words: a button that empties it, and room for a picture or for buttons.</summary>
public static class Fields
{
    public static readonly DependencyProperty ClearsProperty = DependencyProperty.RegisterAttached(
        "Clears",
        typeof(bool),
        typeof(Fields),
        new PropertyMetadata(false, Turned));

    /// <summary>
    /// The room around everything inside a field. Not the padding: a text box hands its padding on to the part that holds
    /// the words, so a template that uses it for the pictures as well takes the room twice.
    /// </summary>
    public static readonly DependencyProperty InsideProperty = DependencyProperty.RegisterAttached(
        "Inside",
        typeof(Thickness),
        typeof(Fields),
        new PropertyMetadata(default(Thickness)));

    public static Thickness GetInside(DependencyObject on) => (Thickness)on.GetValue(InsideProperty);

    public static void SetInside(DependencyObject on, Thickness value) => on.SetValue(InsideProperty, value);

    public static bool GetClears(DependencyObject on) => (bool)on.GetValue(ClearsProperty);

    public static void SetClears(DependencyObject on, bool value) => on.SetValue(ClearsProperty, value);

    private static void Turned(DependencyObject on, DependencyPropertyChangedEventArgs e)
    {
        if (on is not Button button)
        {
            return;
        }

        button.Click -= Clear;

        if ((bool)e.NewValue)
        {
            button.Click += Clear;
        }
    }

    private static void Clear(object sender, RoutedEventArgs e)
    {
        if (sender is Button { TemplatedParent: TextBox field })
        {
            field.Clear();
            field.Focus();
        }
    }
}
