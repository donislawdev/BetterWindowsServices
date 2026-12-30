using System.Windows;
using System.Windows.Controls;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>An empty list, and the ways out of it.</summary>
public partial class NothingHere : UserControl
{
    public NothingHere()
    {
        InitializeComponent();
        Again.Click += async (_, _) => await (Model?.LoadAsync() ?? Task.CompletedTask).ConfigureAwait(true);
        Clear.Click += (_, _) => Model?.ClearQuery();
        Elsewhere.Click += (_, _) => Model?.Scope = EntryScope.Everything;
    }

    private MainViewModel? Model => DataContext as MainViewModel;
}
