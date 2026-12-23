using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>The table under the driver check, or the sentence in its place - the markup says the rest.</summary>
public partial class MemoryIntegrityTable : UserControl
{
    public MemoryIntegrityTable()
    {
        InitializeComponent();

        // Worst first, and by name among equals - with the mark on the heading saying so.
        FirstSort.Keep(Lines, nameof(CheckedDriverRow.Finding), ListSortDirection.Ascending, nameof(CheckedDriverRow.Driver));
    }

    /// <summary>Somebody asked for the list of what is picked.</summary>
    internal event EventHandler? ShowRequest;

    /// <summary>The lines as the table shows them, in the order somebody sorted them into - for the export.</summary>
    internal IReadOnlyList<CheckedDriverRow> InTheOrderOnScreen() =>
        CollectionViewSource.GetDefaultView(Lines.ItemsSource) is { } view ? [.. view.Cast<CheckedDriverRow>()] : [];

    /// <summary>What is picked, told to the page, which knows whether any of it is on the list.</summary>
    private void Picked(object sender, SelectionChangedEventArgs e) =>
        (DataContext as MemoryIntegritySheet)?.Pick([.. Lines.SelectedItems.OfType<CheckedDriverRow>()]);

    /// <summary>
    /// A double click on a line - and on nothing else in the grid: a heading, a grip and the scroll bar resolve to
    /// no row (MainWindow.RowUnder says why it is asked this way).
    /// </summary>
    private void DoubleClicked(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left
            && e.OriginalSource is DependencyObject element
            && ItemsControl.ContainerFromElement(Lines, element) is DataGridRow)
        {
            e.Handled = Asked();
        }
    }

    /// <summary>Enter, which the grid would otherwise spend on moving a line down.</summary>
    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = Asked();
        }
    }

    private bool Asked()
    {
        if (DataContext is not MemoryIntegritySheet { CanShow: true })
        {
            return false;
        }

        ShowRequest?.Invoke(this, EventArgs.Empty);

        return true;
    }
}
