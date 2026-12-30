using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Gui.Tests;

/// <summary>What can be done with what is picked: the buttons beside the title, the menu under "More" and the menu of a row.</summary>
public sealed class PageActionsTests : IDisposable
{
    /// <summary>The most items a menu of a row may show, the same as in the old window. Raising it is the owner's decision.</summary>
    private const int MostInTheMenu = 11;

    private readonly OpenShell _open = new(
        Rows.Entry("Spooler", "Print Spooler"), Rows.Stopped("Fax"), Rows.Entry("KeyIso") with { AcceptsStop = Reading<bool>.Present(false) }, Rows.Driver("disk"));

    private readonly List<string> _asked = [];

    public PageActionsTests() => WpfHost.On(() => _open.Page.Actions.Opens = (action, setting) =>
    {
        _asked.Add(action.Id + (setting is null ? string.Empty : ":" + setting));

        return Task.CompletedTask;
    });

    public void Dispose() => _open.Dispose();

    /// <summary>The buttons stay where they are whatever is picked, and a grey one says why it is grey.</summary>
    [Fact]
    public void The_buttons_stay_in_place_and_say_why_one_is_grey()
    {
        Assert.InRange(Buttons().Length, 1, ActionBudgetGuards.MostOnTheBar);
        Assert.Equal(["actionStart", "actionStop", "actionRestart", "actionStartType", "actionMore"], Buttons());
        Assert.All(Buttons(), id => Assert.Equal((false, Texts.Of("gui.action.needsPick")), Said(id)));

        _open.Pick("Spooler");
        Assert.Equal((false, Texts.Of("gui.action.start.running.one")), Said("actionStart"));
        Assert.True(Said("actionStop").May);

        _open.Pick("KeyIso");
        Assert.Equal((false, Texts.Of("gui.action.stop.refused.one")), Said("actionStop"));
        Assert.Equal(5, Buttons().Length);
    }

    [Fact]
    public void A_button_asks_for_its_action()
    {
        _open.Pick("Spooler");
        _open.Press("actionStop");
        _open.Press("actionRestart");

        // Asked for by a key or by the details as well, where no grey button stands in the way.
        WpfHost.On(() => { _ = _open.Page.Actions.Ask(OfferedActions.Start); });

        Assert.Equal(["actionStop", "actionRestart"], _asked);
    }

    [Fact]
    public void The_start_type_marks_the_one_that_is_set_and_asks_for_the_one_pressed()
    {
        _open.Pick("Spooler");
        _open.Press("actionStartType");

        var menu = Menu();
        Assert.Equal(["settingAutomatic"], WpfHost.On(() => Items(menu).Where(item => item.IsChecked).Select(AutomationProperties.GetAutomationId).ToArray()));
        Assert.Equal(Enum.GetValues<StartSetting>().Select(setting => "setting" + setting), Ids(menu).Where(id => id.StartsWith("setting", StringComparison.Ordinal)));

        Press(Item(menu, "settingDisabled"));
        Assert.Equal(["actionStartType:Disabled"], _asked);
    }

    [Fact]
    public void Under_More_stands_the_rest_in_groups()
    {
        _open.Pick("Spooler");
        _open.Press("actionMore");

        Assert.Equal(
            [
                "actionPause", "actionResume", "-", "actionRecovery", "actionAccount", "actionNotes", "-", "actionForceStop", "actionForceRestart"
            ],
            Ids(Menu()));

        // What can lose somebody's work wears its colour.
        Assert.Equal(["actionForceStop", "actionForceRestart"], WpfHost.On(() => Items(Menu()).Where(item => (string?)item.Tag == "Danger").Select(AutomationProperties.GetAutomationId).ToArray()));

        Press(Item(Menu(), "actionNotes"));
        Assert.Equal(["actionNotes"], _asked);
    }

    [Fact]
    public void The_menu_of_a_row_is_short_and_begins_with_the_details()
    {
        var shown = 0;
        _open.Pick("Spooler");
        var row = WpfHost.On(() => _open.Page.Actions.MenuOfRows(() => shown++));

        Assert.Equal(
            [
                Texts.Of("gui.menu.details"), "-", Texts.Of("gui.action.start"), Texts.Of("gui.action.stop"), Texts.Of("gui.action.restart"),
                Texts.Of("gui.action.startType"), Texts.Of("gui.action.more"), "-", Texts.Of("gui.menu.copyName"), Texts.Of("gui.menu.copyAll")
            ],
            Words(row));
        Assert.InRange(Items(row).Count, 1, MostInTheMenu);

        Press(Items(row)[0]);
        Assert.Equal(1, shown);

        // A driver is looked at and copied, and the way to change one is not offered at all.
        _open.Do(model => model.Scope = EntryScope.Drivers);
        _open.Pick("disk");
        Assert.Equal(
            [Texts.Of("gui.menu.details"), "-", Texts.Of("gui.menu.copyName"), Texts.Of("gui.menu.copyAll")],
            Words(WpfHost.On(() => _open.Page.Actions.MenuOfRows(() => { }))));
    }

    private string[] Buttons() => WpfHost.On(() => _open.Page.Actions.Strip.Children.OfType<ButtonBase>().Select(AutomationProperties.GetAutomationId).ToArray());

    /// <summary>Whether it can be pressed, and what is said over it. A screen reader is told the same words.</summary>
    private (bool May, string Tip) Said(string id) => WpfHost.On(() =>
    {
        var button = _open.Page.Actions.Strip.Children.OfType<ButtonBase>().Single(one => AutomationProperties.GetAutomationId(one) == id);
        Assert.Equal(button.ToolTip, AutomationProperties.GetHelpText(button));

        return (button.IsEnabled, (string)button.ToolTip);
    });

    private static ContextMenu Menu() => WpfHost.On(() => PresentationSource.CurrentSources
        .OfType<PresentationSource>()
        .SelectMany(source => source.RootVisual is { } root ? OpenShell.Under(root) : [])
        .OfType<ContextMenu>()
        .Last(menu => menu.IsOpen));

    private static List<MenuItem> Items(ContextMenu menu) => WpfHost.On(() => menu.Items.OfType<MenuItem>().ToList());

    private static MenuItem Item(ContextMenu menu, string id) =>
        WpfHost.On(() => menu.Items.OfType<MenuItem>().Single(item => AutomationProperties.GetAutomationId(item) == id));

    private static string[] Ids(ContextMenu menu) =>
        WpfHost.On(() => menu.Items.Cast<Control>().Select(item => item is Separator ? "-" : AutomationProperties.GetAutomationId(item)).ToArray());

    private static string[] Words(ContextMenu menu) =>
        WpfHost.On(() => menu.Items.Cast<Control>().Select(item => item is MenuItem one ? (string)one.Header : "-").ToArray());

    /// <summary>As a screen reader presses it: a grey one refuses.</summary>
    private static void Press(MenuItem item)
    {
        WpfHost.On(() =>
        {
            Assert.True(item.IsEnabled);
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        });
        WpfHost.Settled();
    }
}
