using System.Globalization;
using System.Windows.Data;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// A list cell's words on one line - <see cref="Columns.OneLine"/> says what that means and why a row needs it.
///
/// <b>On the list's binding and not in the row's indexer, because the indexer feeds more than the list.</b> The
/// export to a file reads the same indexer, and a file keeps a line break inside a quoted field, which is what
/// the format allows and what ExportingGuards holds - written once in the indexer, the break would have gone from
/// the file too. A converter on the binding changes what the list draws and nothing else.
/// </summary>
public sealed class OneLineCell : IValueConverter
{
    /// <summary>The one the list's columns share - it holds nothing, so one is enough.</summary>
    internal static readonly OneLineCell Shared = new();

    /// <summary>The words on one line, and anything that is not words as it came.</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string text ? Columns.OneLine(text) : value;

    /// <summary>Never - a list cell is not edited, and one line does not say where the breaks were.</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("A cell written on one line does not convert back.");
}
