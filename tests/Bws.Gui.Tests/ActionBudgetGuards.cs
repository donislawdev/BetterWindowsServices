using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Bws.Core;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// How many things the bar over the list and the menu on a row may offer at once - the owner's rule of
/// 2026-12-23 (UX-GUI-021 and 022).
///
/// <b>What it is for.</b> The bar had nine buttons in September and thirteen by the end of November, and the menu
/// fourteen items over any row. Nobody decided either number: every feature brought its own button and nothing said
/// where else it could go. A new action goes under "More", and whoever wants it on the bar has to raise a number here,
/// which is the owner's to raise.
///
/// <b>The menu is asked over every state a service can be in</b>, because what it shows depends on it
/// (<see cref="RowMenu.Fit"/>) - and each of the two counts is asked to find one too many, so a walk that stopped
/// seeing the items cannot pass for a short menu.
/// </summary>
public sealed class ActionBudgetGuards
{
    internal const int MostOnTheBar = 8;

    private const int MostInTheMenu = 11;

    [Fact]
    public void The_bar_offers_eight_buttons_over_services_and_four_over_drivers()
    {
        _ = WpfHost.Resources;

        var (services, drivers, planted) = WpfHost.On(() =>
        {
            var ofServices = Buttons(new ActionBar { Scope = EntryScope.Services });
            var ofDrivers = Buttons(new ActionBar { Scope = EntryScope.Drivers });

            // THE CANARY: a ninth button put on the bar the way a feature would put it there.
            var fuller = new ActionBar { Scope = EntryScope.Services };

            ((Panel)fuller.Stop.Parent).Children.Add(new Button { Content = "One more" });

            return (ofServices, ofDrivers, Buttons(fuller));
        });

        Assert.Equal(MostOnTheBar, services);
        Assert.Equal(4, drivers);
        Assert.Equal(MostOnTheBar + 1, planted);
    }

    /// <summary>
    /// At most eleven over anything picked, and exactly eleven over the fullest - a running service that takes a
    /// pause - so the number cannot be left standing above what the menu really needs.
    /// </summary>
    [Fact]
    public void The_menu_on_a_row_never_shows_more_than_eleven_items()
    {
        var window = WpfHost.Window();

        var (most, planted) = WpfHost.On(() =>
        {
            var menu = window.Entries.ContextMenu!;
            var asItIs = Selections().Max(picked => Items(menu, picked));

            // THE CANARY: one more item that fits everything, and the count sees it.
            menu.Items.Add(new MenuItem { DataContext = new RowMenuEntry("gui.menu.details", null, () => Task.CompletedTask) });

            return (asItIs, Selections().Max(picked => Items(menu, picked)));
        });

        Assert.Equal(MostInTheMenu, most);
        Assert.Equal(MostInTheMenu + 1, planted);

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// Only what the state calls for, in groups, and never two rules in a row - UX-GUI-022.
    /// </summary>
    [Fact]
    public void The_menu_on_a_row_leaves_out_what_the_state_of_the_service_rules_out()
    {
        var window = WpfHost.Window();
        var menu = WpfHost.On(() => window.Entries.ContextMenu!);

        string[] Over(params ScmEntry[] entries) => WpfHost.On(() => Shown(menu, new Selection(entries)));

        string[] settings = ["-", "gui.menu.startType", "gui.action.recovery", "gui.action.account", "gui.action.notes"];
        string[] copies = ["-", "gui.menu.copyName", "gui.menu.copyAll"];

        Assert.Equal(
            ["gui.menu.details", "-", "gui.action.start", .. settings, .. copies],
            Over(Rows.Stopped("Spooler")));

        Assert.Equal(
            ["gui.menu.details", "-", "gui.action.stop", "gui.action.restart", "gui.menu.force", .. settings, .. copies],
            Over(Pausing(false)));

        Assert.Equal(
            ["gui.menu.details", "-", "gui.action.stop", "gui.action.restart", "gui.action.resume", "gui.menu.force", .. settings, .. copies],
            Over(Pausing(true) with { Status = EntryStatus.Paused }));

        // A driver is looked at and written about, never changed - and the group that is gone takes its rule with it.
        Assert.Equal(["gui.menu.details", "-", "gui.action.notes", .. copies], Over(Rows.Driver("disk")));

        // Several: what fits at least one of them, and nothing that takes one entry at a time.
        Assert.Equal(
            [
                "gui.menu.details", "-", "gui.action.start", "gui.action.stop", "gui.action.restart",
                "-", "gui.menu.startType", "gui.action.recovery", .. copies
            ],
            Over(Pausing(false), Rows.Stopped("W32Time")));

        // Nothing picked, which the menu key can ask for: nothing fits, so nothing opens.
        Assert.False(WpfHost.On(() => RowMenu.Fit(menu, Selection.Nothing)));

        WpfHost.On(window.Close);
    }

    private static ScmEntry Pausing(bool takesIt) =>
        Rows.Entry("Spooler") with { Status = EntryStatus.Running, AcceptsPause = Reading<bool>.Present(takesIt) };

    /// <summary>Every state on its own, with a pause taken, refused and not known, a driver, and pairs of all of them.</summary>
    private static List<Selection> Selections()
    {
        List<ScmEntry> single =
        [
            Rows.Driver("disk"),
            .. Enum.GetValues<EntryStatus>().SelectMany(status => new[]
            {
                Pausing(true) with { Status = status }, Pausing(false) with { Status = status }, Rows.Entry("Spooler") with { Status = status }
            })
        ];

        return
        [
            .. single.Select(one => new Selection([one])),
            .. single.SelectMany(one => single.Select(other => new Selection([one, other])))
        ];
    }

    private static int Items(ContextMenu menu, Selection picked) => Shown(menu, picked).Count(key => key != "-");

    /// <summary>What the menu shows over these entries, key by key, with "-" for a rule.</summary>
    private static string[] Shown(ContextMenu menu, Selection picked)
    {
        RowMenu.Fit(menu, picked);

        return
        [
            .. menu.Items.OfType<FrameworkElement>()
                .Where(item => item.Visibility == Visibility.Visible)
                .Select(item => item is MenuItem { DataContext: RowMenuEntry entry } ? entry.LabelKey : "-")
        ];
    }

    /// <summary>The buttons of a bar that are on screen once it is laid out - a half put away takes its buttons with it.</summary>
    private static int Buttons(ActionBar bar)
    {
        bar.Measure(new Size(2000, 200));
        bar.Arrange(new Rect(0, 0, 2000, 200));
        bar.UpdateLayout();

        return Beneath(bar).OfType<Button>().Count(button => button.ActualWidth > 0);
    }

    private static IEnumerable<DependencyObject> Beneath(DependencyObject from)
    {
        if (from is UIElement { Visibility: not Visibility.Visible })
        {
            yield break;
        }

        for (var at = 0; at < VisualTreeHelper.GetChildrenCount(from); at++)
        {
            var child = VisualTreeHelper.GetChild(from, at);

            if (child is UIElement { Visibility: Visibility.Visible })
            {
                yield return child;
            }

            foreach (var below in Beneath(child))
            {
                yield return below;
            }
        }
    }
}
