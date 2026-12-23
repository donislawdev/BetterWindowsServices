using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Bws.Core.Tools;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The driver check on a built window: a card that opens a page in place of the tools, the keys over that page, and
/// what happens when a check is still out - 2026-12-23. What the page says is MemoryIntegrityPageTests.
/// </summary>
public sealed class MemoryIntegrityWindowTests
{
    [Fact]
    public async Task Pressing_the_card_puts_the_answer_where_the_tools_were_and_the_way_back_gives_them_back()
    {
        var (window, model) = await Opened(DriverChecks.Machine());
        var checking = model.Tabs.Tools.MemoryIntegrity;

        Assert.Equal(4, checking.Shown!.Filter.Rows.Count);
        Assert.Equal((false, true), OnScreen(window));

        Click(window, "driversBack");

        Assert.Null(checking.Shown);
        Assert.Equal((true, false), OnScreen(window));

        // Still the Tools tab: going back from an answer is not leaving the page.
        Assert.True(WpfHost.On(() => model.Tabs.ShowingTools));
    }

    [Fact]
    public async Task Escape_empties_the_search_then_puts_the_answer_away_and_then_leaves_the_tab()
    {
        var (window, model) = await Opened(DriverChecks.Machine());
        var checking = model.Tabs.Tools.MemoryIntegrity;

        // Typed, and Escape pressed inside the 400 ms the box waits.
        WpfHost.On(() => window.Toolbox.Report.Choices.Box.Text = "old");

        Back(window);
        Assert.Equal(string.Empty, checking.Shown!.Filter.SearchText);

        Back(window);
        Assert.Null(checking.Shown);
        Assert.True(WpfHost.On(() => model.Tabs.ShowingTools));

        Back(window);
        Assert.False(WpfHost.On(() => model.Tabs.ShowingTools));
    }

    [Fact]
    public async Task Control_F_over_the_answer_takes_its_own_search_and_stays_on_the_page()
    {
        var (window, model) = await Opened(DriverChecks.Machine());
        var box = WpfHost.On(() => window.Toolbox.Report.Choices.Box);

        WpfHost.On(() => box.Text = "old");
        WpfHost.On(() => window.Act(Shortcut.FocusQuery, out _));

        Assert.True(WpfHost.On(() => model.Tabs.ShowingTools));
        Assert.Equal("old", WpfHost.On(() => box.SelectedText));
        Assert.Equal("driversSearch", WpfHost.On(() => AutomationProperties.GetAutomationId(box)));
    }

    [Fact]
    public async Task F5_checks_again_and_keeps_the_page_and_its_search()
    {
        var machine = DriverChecks.Machine();
        var (window, model) = await Opened(machine);
        var sheet = model.Tabs.Tools.MemoryIntegrity.Shown!;

        WpfHost.On(() => sheet.Filter.SearchText = "display");
        machine.Remove("old");

        await WpfHost.On(model.LoadAsync).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        WpfHost.Settled();

        Assert.Same(sheet, model.Tabs.Tools.MemoryIntegrity.Shown);
        Assert.Equal(["quiet", "good"], sheet.Filter.Rows.Select(row => row.Entry));
        Assert.Equal((false, true), OnScreen(window));
    }

    /// <summary>A check nobody is looking at must not cost two seconds of every F5 over the list.</summary>
    [Fact]
    public async Task F5_away_from_the_page_does_not_check_again()
    {
        var (_, model) = await Opened(DriverChecks.Machine());
        var before = model.Tabs.Tools.MemoryIntegrity.Out;

        WpfHost.On(model.Tabs.LeaveThePage);
        await WpfHost.On(model.LoadAsync).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Same(before, model.Tabs.Tools.MemoryIntegrity.Out);
    }

    [Fact]
    public async Task While_a_check_is_out_the_page_says_so_and_a_second_ask_waits_for_the_first()
    {
        var machine = DriverChecks.Machine();
        var (window, model) = await Ready(machine);
        var checking = model.Tabs.Tools.MemoryIntegrity;
        var before = machine.FullReads;

        machine.HoldReadings();
        PressTheCard(window);

        var sheet = checking.Shown!;

        Assert.Equal((Texts.Of("gui.memoryIntegrity.checking"), false, false), (sheet.Said, sheet.Idle, sheet.Exportable));

        // Ctrl+F with nothing to search yet leaves somebody where they are.
        WpfHost.On(() => window.Act(Shortcut.FocusQuery, out _));
        Assert.True(WpfHost.On(() => model.Tabs.ShowingTools));

        var first = checking.Out;

        Assert.Same(first, WpfHost.On(checking.Again));

        await Released(machine, checking);

        Assert.Equal((string.Empty, true, true), (sheet.Said, sheet.Idle, sheet.Exportable));
        Assert.Equal(before + 1, machine.FullReads);
    }

    [Fact]
    public async Task An_answer_that_arrives_after_the_page_was_put_away_does_not_bring_it_back()
    {
        var machine = DriverChecks.Machine();
        var (window, model) = await Ready(machine);
        var checking = model.Tabs.Tools.MemoryIntegrity;
        var ended = 0;

        checking.Ended += (_, _) => ended++;
        machine.HoldReadings();
        PressTheCard(window);
        Back(window);

        await Released(machine, checking);

        Assert.Null(checking.Shown);
        Assert.Equal(0, ended);
        Assert.Equal((true, false), OnScreen(window));
    }

    [Fact]
    public async Task A_check_that_fails_says_why_and_leaves_no_line_of_the_one_before()
    {
        var machine = DriverChecks.Machine();
        var (window, model) = await Opened(machine);
        var checking = model.Tabs.Tools.MemoryIntegrity;
        var said = string.Empty;

        checking.Ended += (_, end) => said = end.Said;
        machine.FailNext = new Win32Exception(5);

        Click(window, "driversAgain");
        await checking.Out.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Contains(new Win32Exception(5).Message, checking.Shown!.Said, StringComparison.Ordinal);
        Assert.Equal(checking.Shown.Said, said);
        Assert.Null(checking.Shown.Answer);
        Assert.Empty(checking.Shown.Filter.Rows);

        // And once more is offered, which is the way out the sentence names.
        Click(window, "driversAgain");
        await checking.Out.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(4, checking.Shown.Filter.Rows.Count);
    }

    [Fact]
    public async Task What_is_picked_leads_to_the_list_of_drivers_and_the_answer_waits_on_the_tab()
    {
        var (window, model) = await Opened(DriverChecks.Machine());
        var checking = model.Tabs.Tools.MemoryIntegrity;

        LayOut(window);
        WpfHost.On(() => window.Toolbox.Report.Table.Lines.SelectedItem = checking.Shown!.Filter.Rows[0]);
        Click(window, "driversShowInList");

        Assert.False(WpfHost.On(() => model.Tabs.ShowingTools));
        Assert.Equal((EntryScope.Drivers, "name:=old"), WpfHost.On(() => (model.Scope, model.QueryText)));
        Assert.Equal(["old"], WpfHost.On(() => model.Rows.Select(row => row.ServiceName).ToList()));

        WpfHost.On(() => model.Tabs.ToolsTabOn = true);

        Assert.Equal((false, true), OnScreen(window));
    }

    [Fact]
    public async Task The_table_opens_worst_first_with_the_mark_on_the_result()
    {
        var (window, _) = await Opened(DriverChecks.Machine());

        LayOut(window);

        var (mark, first) = WpfHost.On(() =>
        {
            var lines = window.Toolbox.Report.Table.Lines;

            return (lines.Columns[0].SortDirection, ((CheckedDriverRow)lines.Items[0]).Finding);
        });

        Assert.Equal((ListSortDirection.Ascending, DriverFinding.WouldBeBlocked), (mark, first));
    }

    /// <summary>Whether the cards and the answer are drawn - never both, and never neither.</summary>
    private static (bool Tools, bool Answer) OnScreen(MainWindow window)
    {
        LayOut(window);

        return WpfHost.On(() => (Drawn(window, "toolsTitle"), Drawn(window, "driversTitle")));
    }

    private static bool Drawn(MainWindow window, string id) => Beneath(window.Toolbox).OfType<FrameworkElement>()
        .Any(part => AutomationProperties.GetAutomationId(part) == id && part.ActualHeight > 0 && Reached(part, window.Toolbox));

    /// <summary>Whether nothing over it is put away - an element keeps the size it had when its parent goes.</summary>
    private static bool Reached(DependencyObject? part, DependencyObject top)
    {
        for (; part is not null && !ReferenceEquals(part, top); part = VisualTreeHelper.GetParent(part))
        {
            if (part is UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    private static void LayOut(MainWindow window) => WpfHost.On(() =>
    {
        window.Toolbox.Measure(new Size(1200, 800));
        window.Toolbox.Arrange(new Rect(0, 0, 1200, 800));
        window.Toolbox.UpdateLayout();
    });

    private static void Back(MainWindow window) => Assert.True(WpfHost.On(() => window.Act(Shortcut.Back, out _)));

    private static void Click(MainWindow window, string id) =>
        Press(window, button => AutomationProperties.GetAutomationId(button) == id);

    private static void PressTheCard(MainWindow window) => Press(window, button => button.DataContext is DriverCheckCard);

    private static void Press(MainWindow window, Func<Button, bool> which)
    {
        LayOut(window);
        WpfHost.On(() => Beneath(window.Toolbox).OfType<Button>().Single(which).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));
        WpfHost.Settled();
    }

    private static async Task Released(LiveMachine machine, MemoryIntegrityChecking checking)
    {
        machine.ReleaseReadings();
        await checking.Out.WaitAsync(TimeSpan.FromSeconds(10));
        WpfHost.Settled();
    }

    /// <summary>The Tools tab of a window whose list has been read.</summary>
    private static async Task<(MainWindow Window, MainViewModel Model)> Ready(LiveMachine machine)
    {
        var model = DriverChecks.Model(machine, DriverChecks.Facts());

        await model.LoadAsync();

        var window = WpfHost.Window(model);

        WpfHost.On(() => model.Tabs.ToolsTabOn = true);

        return (window, model);
    }

    /// <summary>The page with its first answer on it.</summary>
    private static async Task<(MainWindow Window, MainViewModel Model)> Opened(LiveMachine machine)
    {
        var (window, model) = await Ready(machine);

        PressTheCard(window);
        await model.Tabs.Tools.MemoryIntegrity.Out.WaitAsync(TimeSpan.FromSeconds(10));
        WpfHost.Settled();

        return (window, model);
    }

    private static IEnumerable<DependencyObject> Beneath(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);

            yield return child;

            foreach (var below in Beneath(child))
            {
                yield return below;
            }
        }
    }
}
