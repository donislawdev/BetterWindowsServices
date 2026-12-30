using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Bws.Core;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The new window, open where nobody sees it, over a machine of the test's own. It writes its settings into a folder of its
/// own as well, and that folder goes with it.
/// </summary>
internal sealed class OpenShell : IDisposable
{
    private readonly LookHost _look;
    private readonly string _settings = Path.Combine(Path.GetTempPath(), "bws-shell-tests", Guid.NewGuid().ToString("N"));

    internal OpenShell(params ScmEntry[] machine)
        : this(elevated: true, machine)
    {
    }

    internal OpenShell(bool elevated, params ScmEntry[] machine)
    {
        Machine = new LiveMachine(machine);
        // The look has to be there before a view of the window is read.
        (_look, _) = LookHost.Of(() => new Border(), wide: 10);
        (Window, Model) = WpfHost.On(() =>
        {
            var model = new MainViewModel(Machine, new SteppedClock()) { Says = new Says { Elevated = elevated } };
            var shell = new Shell(new PreferencesFile(Path.Combine(_settings, "bws-preferences.json")), model)
            {
                Left = -20000,
                Top = 0,
                Width = 1440,
                Height = 860,
                WindowStartupLocation = WindowStartupLocation.Manual,
                ShowActivated = false,
                ShowInTaskbar = false,
                PagesOpenedBy = page =>
                {
                    Opened.Add(page);

                    return Task.FromResult(PageTrouble);
                },
            };
            shell.Show();

            return (shell, model);
        });
        WpfHost.Until(() => Model.Says.Page.Head.Count.Length > 0, "the first reading is on the screen");
    }

    internal Shell Window { get; }

    internal MainViewModel Model { get; }

    internal LiveMachine Machine { get; }

    internal ServicesPage Page => Window.List;

    /// <summary>The pages of the web the window asked for. None of them is opened.</summary>
    internal List<ExternalLinks.Destination> Opened { get; } = [];

    internal string? PageTrouble { get; set; }

    internal T Find<T>(string id)
        where T : FrameworkElement => WpfHost.On(() => Under(Window).OfType<T>().First(one => AutomationProperties.GetAutomationId(one) == id));

    internal string Text(string id) => WpfHost.On(() => Find<TextBlock>(id).Text);

    /// <summary>Whether it takes any room, wherever above it something was closed.</summary>
    internal bool Seen(string id) => WpfHost.On(() => Find<FrameworkElement>(id).IsVisible);

    /// <summary>What it starts is over when this comes back, unless it reads the machine.</summary>
    internal void Press(string id)
    {
        WpfHost.On(() => Press(Find<ButtonBase>(id)));
        WpfHost.Settled();
    }

    /// <summary>
    /// Presses it as a screen reader does. Of the two ways this is the one that forgets: a button with a pressed state is turned
    /// over and a line of a menu is marked, and neither tells of a click.
    /// </summary>
    internal static void Press(ButtonBase button)
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(button);

        switch (button)
        {
            case RadioButton:
                ((ISelectionItemProvider)peer.GetPattern(PatternInterface.SelectionItem)).Select();
                break;

            case ToggleButton:
                ((IToggleProvider)peer.GetPattern(PatternInterface.Toggle)).Toggle();
                break;

            default:
                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                break;
        }
    }

    internal void Pick(params string[] names)
    {
        WpfHost.On(() => Page.PickAgain([.. names]));
        WpfHost.Settled();
    }

    internal void Do(Action<MainViewModel> what)
    {
        WpfHost.On(() => what(Model));
        WpfHost.Settled();
    }

    internal static IEnumerable<DependencyObject> Under(DependencyObject one) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(one))
            .Select(at => VisualTreeHelper.GetChild(one, at))
            .SelectMany(child => Under(child).Prepend(child));

    public void Dispose()
    {
        WpfHost.On(Window.Close);
        _look.Dispose();

        if (Directory.Exists(_settings))
        {
            Directory.Delete(_settings, recursive: true);
        }
    }
}
