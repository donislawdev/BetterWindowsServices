using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Bws.Gui;

/// <summary>
/// The picture a table names, as in the menu. A table lives where nothing is known of pictures, so it names one, and a name
/// that is nowhere in the look is a fault and not an empty place.
/// </summary>
public sealed class PictureNamed : IValueConverter
{
    public static PictureNamed Here { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Application.Current.FindResource(value ?? throw new ArgumentNullException(nameof(value)));

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
