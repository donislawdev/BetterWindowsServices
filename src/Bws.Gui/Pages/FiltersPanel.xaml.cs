using System.Windows.Controls;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>Every filter, opened under "More filters". What is on is written in the search box, like everything asked here.</summary>
public partial class FiltersPanel : UserControl
{
    public FiltersPanel()
    {
        InitializeComponent();
        Clear.Click += (_, _) => (DataContext as MainViewModel)?.ClearQuery();
    }
}
