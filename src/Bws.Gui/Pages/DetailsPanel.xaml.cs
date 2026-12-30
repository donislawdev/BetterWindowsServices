using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace Bws.Gui;

/// <summary>The details beside the list, of whatever is picked in it.</summary>
public partial class DetailsPanel : UserControl
{
    private readonly Pane _pane;

    internal DetailsPanel(Pane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);

        _pane = pane;
        DataContext = pane;
        InitializeComponent();

        ClearButton.Click += (_, _) => Clears?.Invoke();
        OnlyButton.Click += (_, _) => Finds?.Invoke(_pane.Several.Query);
        pane.PropertyChanged += (_, changed) => Heard(changed);
        Heard(new PropertyChangedEventArgs(nameof(Pane.Shows)));
    }

    internal PaneOneView Single => One;

    /// <summary>Somebody wants nothing to be picked.</summary>
    internal Action? Clears { get; set; }

    /// <summary>Somebody wants to see only the picked ones in the list.</summary>
    internal Action<string>? Finds { get; set; }

    private void Heard(PropertyChangedEventArgs changed)
    {
        if (changed.PropertyName != nameof(Pane.Shows))
        {
            return;
        }

        Nothing.Visibility = Seen(PaneShows.Nothing);
        One.Visibility = Seen(PaneShows.One);
        Several.Visibility = Seen(PaneShows.Several);
    }

    private Visibility Seen(PaneShows what) => _pane.Shows == what ? Visibility.Visible : Visibility.Collapsed;
}
