using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The row at the top of the window: the tabs on the left, Donate, Settings and Help on the right, and no room
/// between them to spare at the narrowest window.
///
/// <b>It held the GitHub button's guards until 2026-12-23</b>, when that button went into the help menu and the
/// Overview tab arrived on the left - the owner's decisions D1 and D5. The address stays pinned here, because
/// LinkPressGuards says which page a press asks for and not where that page is.
/// </summary>
public sealed class TopRowGuards
{
    [Fact]
    public void The_repository_address_is_the_one_the_help_menu_promises()
    {
        // Pinned rather than derived, for the reason the support address is: the item is named after the page
        // before anything is pressed, so a typo here is a promise broken on screen.
        Assert.Equal("https://github.com/donislawdev/BetterWindowsServices", ExternalLinks.RepositoryPage);
        Assert.StartsWith("https://", ExternalLinks.RepositoryPage, StringComparison.Ordinal);
    }

    /// <summary>
    /// The two ends of the row stay a gap apart at the narrowest window, in every language built in - the tabs
    /// would otherwise run under the buttons, and nothing in this row wraps (GUI rule 21).
    /// </summary>
    [Theory]
    [MemberData(nameof(BuiltIn))]
    public void The_tabs_and_the_buttons_on_the_right_stand_clear_of_each_other_in_the_narrowest_window(string language)
    {
        var window = WpfHost.Window();
        var words = TranslationGuards.Sentences(language);
        var gap = ((Thickness)WpfHost.Resources["MarginBetweenControls"]).Right;

        var (tabsEnd, buttonsStart) = WpfHost.On(() =>
        {
            foreach (var (key, text) in words)
            {
                window.Resources[key] = text;
            }

            window.WindowStyle = WindowStyle.None;
            window.ShowInTaskbar = false;
            window.Left = -4000;
            window.Width = (double)WpfHost.Resources["WidthWindowLeast"];
            window.Show();
            window.UpdateLayout();

            // THE THREE LISTS SAY THEIR NAMES THROUGH THE MODEL, not through the resources above, and the test host
            // keeps the model's words English - so they are written onto the drawn tabs before anything is measured.
            var lists = (ItemsControl)Identified(window.Scope, "scopeSwitch")!;

            foreach (var position in lists.Items.OfType<ScopeChoice>())
            {
                var tab = (RadioButton)VisualTreeHelper.GetChild(lists.ItemContainerGenerator.ContainerFromItem(position), 0);

                Assert.Equal(position.Label, tab.Content);

                tab.Content = words[position.Scope switch
                {
                    EntryScope.Services => "gui.scope.services",
                    EntryScope.Drivers => "gui.scope.drivers",
                    _ => "gui.scope.all"
                }];
            }

            window.UpdateLayout();

            var last = Identified(window.Scope, "toolsTab")
                ?? throw new InvalidOperationException("the row has no element named toolsTab");

            double Left(FrameworkElement element) => element.TransformToAncestor(window).Transform(new Point(0, 0)).X;

            FrameworkElement[] buttons = [window.Scope.Donate, window.Scope.Settings, window.Scope.Help];

            return (Left(last) + last.ActualWidth, buttons.Min(Left));
        });

        WpfHost.On(window.Close);

        // Drawn, not only declared.
        Assert.True(tabsEnd > 100, $"the tabs end {tabsEnd:0.#} across, which is not a row that was laid out");

        Assert.True(
            buttonsStart - tabsEnd >= gap,
            $"In {language}, at the narrowest window, the buttons start {buttonsStart - tabsEnd:0.#} px after the tabs end, less than one gap");
    }

    /// <summary>The languages built into the window, each one a case of the guard above.</summary>
    public static TheoryData<string> BuiltIn() => [.. TranslationGuards.Built()];

    private static FrameworkElement? Identified(DependencyObject root, string id)
    {
        if (root is FrameworkElement element && AutomationProperties.GetAutomationId(element) == id)
        {
            return element;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (Identified(child, id) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
