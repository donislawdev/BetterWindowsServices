using System.Windows.Controls;

namespace Bws.Gui;

/// <summary>Which columns the list shows, opened under "Columns".</summary>
public partial class ColumnsPanel : UserControl
{
    public ColumnsPanel() => InitializeComponent();

    internal ColumnsPanel(ColumnBar bar, Action restore)
        : this()
    {
        ArgumentNullException.ThrowIfNull(bar);

        Groups.ItemsSource = bar.Entries.OfType<ColumnGroup>();
        Restore.Click += (_, _) => restore();
    }
}
