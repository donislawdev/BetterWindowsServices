using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Bws.Gui;

/// <summary>
/// The menu on the left. It shows only its pictures when the window is narrow or somebody folded it, and a word is then in
/// the tip.
/// </summary>
public partial class ShellMenu : UserControl
{
    /// <summary>Under this width the words of the menu take more than they give, and larger letters need it sooner.</summary>
    private const double Enough = 1060;

    private bool? _folded;

    public ShellMenu()
    {
        InitializeComponent();
        SetResourceReference(WidthProperty, "WidthNav");

        Pages.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, e) =>
        {
            if (e.OriginalSource is FrameworkElement { DataContext: MenuLine line })
            {
                Goes?.Invoke(line.Page);
            }
        }));

        // A screen reader marks a line without a click. One that is marked before it is open was marked by a person.
        Pages.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler((_, e) =>
        {
            if (e.OriginalSource is FrameworkElement { DataContext: MenuLine { IsHere: false } line })
            {
                Goes?.Invoke(line.Page);
            }
        }));
        GitHub.Click += async (_, _) => await Leaves(ExternalLinks.Destination.Repository).ConfigureAwait(true);
        Donate.Click += async (_, _) => await Leaves(ExternalLinks.Destination.Support).ConfigureAwait(true);
        Fold.Click += (_, _) =>
        {
            _folded = !Nav.GetNarrow(this);
            Narrow(_folded.Value);
        };
    }

    internal Action<ScreenPage>? Goes { get; set; }

    /// <summary>Opens a page of the browser.</summary>
    internal Func<ExternalLinks.Destination, Task> Leaves { get; set; } = static _ => Task.CompletedTask;

    /// <summary>What somebody chose with the button stays while the window has the room for it.</summary>
    internal void Fit(double width)
    {
        var tight = width < Enough * Math.Max(1, Look.Now.Text * 0.9);

        if (tight)
        {
            _folded = null;
        }

        Narrow(tight || _folded == true);
    }

    private void Narrow(bool narrow)
    {
        if (narrow != Nav.GetNarrow(this))
        {
            Nav.SetNarrow(this, narrow);
            SetResourceReference(WidthProperty, narrow ? "WidthNavNarrow" : "WidthNav");
        }
    }
}
