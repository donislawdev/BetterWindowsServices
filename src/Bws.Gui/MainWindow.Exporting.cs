using System.Windows;
using System.Windows.Data;

namespace Bws.Gui;

/// <summary>
/// Writing what the list shows to a file - the half of it that only a window can answer.
///
/// <b>Which rows and which columns are questions about a grid</b>, and both have an answer that is
/// easy to get almost right: the rows in the order somebody sorted them into rather than the order
/// the model holds, and the columns in the order they dragged them into rather than the order the
/// catalogue lists. Asking where and writing is <see cref="ListExport"/>, which the new window shares.
///
/// <b>Its own file, the shape this window uses five times now</b> - the constructor is at the length
/// an analyser allows and this is one subject.
/// </summary>
public partial class MainWindow
{
    private void ExportWhatIsShown()
    {
        if (ListExport.Where(this, _model.Scope) is { } path)
        {
            _ = WriteShownTo(path);
        }
    }

    /// <summary>Writes what the list shows to a named file and says what happened - <see cref="ListExport.Write"/>.</summary>
    internal string? WriteShownTo(string path) => ListExport.Write(path, ShownColumns(), InTheOrderOnScreen(), _model.Says);

    /// <summary>
    /// The columns that are on, in the order they are on screen.
    ///
    /// <b>Through <c>ColumnFromDisplayIndex</c> rather than through the collection</b>, which is the
    /// same distinction the kept layout is measured on: the collection is the order columns were
    /// added in and never moves, and the display order is what a person sees.
    /// </summary>
    internal IReadOnlyList<string> ShownColumns() =>
    [
        .. Enumerable
            .Range(0, Entries.Columns.Count)
            .Select(Entries.ColumnFromDisplayIndex)
            .Where(column => column.Visibility == Visibility.Visible)
            .Select(column => column.SortMemberPath ?? string.Empty)
            .Where(id => Columns.Of(id) is not null)
    ];

    /// <summary>
    /// The rows as the list has them, sorted the way somebody sorted them.
    ///
    /// <b>The view rather than the model, and that is the whole point of asking a window.</b> The
    /// model holds the entries the query left - the order they are read in is a comparer on the view
    /// over them, so a file built from the model would be the right rows in the wrong order.
    /// </summary>
    internal IReadOnlyList<EntryRow> InTheOrderOnScreen() =>
        CollectionViewSource.GetDefaultView(Entries.ItemsSource) is { } view
            ? [.. view.Cast<EntryRow>()]
            : [.. _model.Rows];
}
