using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>An empty list, and the ways out of it.</summary>
public partial class NothingHere : UserControl
{
    public NothingHere()
    {
        InitializeComponent();
        Again.Click += async (_, _) =>
        {
            await (Model?.LoadAsync() ?? Task.CompletedTask).ConfigureAwait(true);
            Leave();
        };
        Clear.Click += (_, _) =>
        {
            Model?.ClearQuery();
            Leave();
        };
        Elsewhere.Click += (_, _) =>
        {
            Model?.Scope = EntryScope.Everything;
            Leave();
        };
    }

    /// <summary>There are rows again, and the button that brought them is gone. The keyboard goes to them.</summary>
    internal Action? Found { get; set; }

    /// <summary>Somebody who has gone on to another part of the window meanwhile stays there.</summary>
    private void Leave()
    {
        if (!IsVisible && Keyboard.FocusedElement is (not UIElement { IsVisible: true }) or Window)
        {
            Found?.Invoke();
        }
    }

    private MainViewModel? Model => DataContext as MainViewModel;
}
