using System.Windows;
using System.Windows.Controls;

namespace Bws.Gui;

/// <summary>A button inside a field that empties the field, wherever such a field stands.</summary>
public static class Fields
{
    public static readonly DependencyProperty ClearsProperty = DependencyProperty.RegisterAttached(
        "Clears",
        typeof(bool),
        typeof(Fields),
        new PropertyMetadata(false, Turned));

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
