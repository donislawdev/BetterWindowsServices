using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The check of the list on a built window (backlog 669): the item under "Audit" puts it where the list was, the
/// button answers under the question, and the two presses under the answer do what they say.
/// </summary>
public sealed class CheckWindowGuards
{
    [Fact]
    public async Task The_item_under_audit_puts_the_check_in_the_middle_and_the_way_back_gives_the_list_back()
    {
        var (window, model) = await Opened();

        Assert.Equal(Visibility.Visible, WpfHost.On(() => window.CheckPage.Visibility));
        Assert.Equal(Visibility.Collapsed, WpfHost.On(() => window.Entries.Visibility));
        Assert.Equal(Visibility.Collapsed, WpfHost.On(() => window.Search.Visibility));
        Assert.Same(model.Checking.Form, WpfHost.On(() => window.CheckPage.DataContext));

        Press(window, "checkBack");

        Assert.Null(model.Checking.Form);
        Assert.Equal(Visibility.Collapsed, WpfHost.On(() => window.CheckPage.Visibility));
        Assert.Equal(Visibility.Visible, WpfHost.On(() => window.Entries.Visibility));
    }

    [Fact]
    public async Task What_is_typed_over_the_list_a_moment_ago_is_part_of_the_question()
    {
        // The search box holds its last keys back for 400 ms. Opened inside them, the check would be about the search
        // before the last keys - and would say so in words that look right.
        var (window, model) = await Ready();

        WpfHost.On(() => window.Search.Box.Text = "name:Fax");
        Open(window);

        Assert.Equal("Services matching name:Fax", model.Checking.Form!.Which);
    }

    [Fact]
    public async Task The_button_answers_under_the_question_and_the_answer_leads_back_to_the_list()
    {
        var (window, model) = await Opened();

        Assert.False(WpfHost.On(() => Find<Button>(window, "checkRun").IsEnabled));
        Assert.Equal(Visibility.Collapsed, WpfHost.On(() => ((Grid)window.CheckPage.Answer.Content).Visibility));

        WpfHost.On(() => Find<TextBox>(window, "checkExpected").Text = "status:running");

        Assert.True(WpfHost.On(() => Find<Button>(window, "checkRun").IsEnabled));

        Press(window, "checkRun");
        WpfHost.Until(() => model.Checking.Form!.Answer is not null, "the check to be answered");
        LaidOut(window, 1650, 1050);

        Assert.Equal(Texts.Of("gui.check.no.many", 1, 2), WpfHost.On(() => Find<TextBlock>(window, "checkVerdict").Text));
        Assert.Equal(1, WpfHost.On(() => Find<DataGrid>(window, "checkLines").Items.Count));

        Press(window, "checkShowThese");

        Assert.Equal(Visibility.Visible, WpfHost.On(() => window.Entries.Visibility));
        Assert.Equal(["Fax"], WpfHost.On(() => model.Rows.Select(row => row.ServiceName).ToList()));
    }

    /// <summary>
    /// The three things a person needs at every size of the window: the button, the verdict and the way back are inside
    /// the view, whatever the answer is. Measured on the laid out window rather than read from the markup - GUI rule 10.
    /// </summary>
    [Theory]
    [InlineData(1000, 640)]
    [InlineData(1000, 800)]
    [InlineData(1650, 1050)]
    public async Task At_every_size_the_question_the_answer_and_the_command_are_inside_the_window(double width, double height)
    {
        var entries = Enumerable.Range(1, 40).Select(number => Rows.Stopped("Service" + number)).Append(Rows.Entry("Spooler")).ToArray();
        var (window, model) = await Opened(entries);

        // With a quote mark that has to stay, so the line under the answer wears the longer of its two captions.
        WpfHost.On(() => model.Checking.Form!.Expected = "status:running !tag:\"none\"");
        await WpfHost.On(() => model.Checking.RunAsync());
        LaidOut(window, width, height);

        foreach (var id in new[] { "checkBack", "checkRun", "checkVerdict", "checkShowThese", "checkCommand" })
        {
            var (place, page) = WpfHost.On(() =>
            {
                var element = Find<FrameworkElement>(window, id);

                return (
                    element.TransformToAncestor(window.CheckPage).TransformBounds(new Rect(element.RenderSize)),
                    new Rect(window.CheckPage.RenderSize));
            });

            Assert.True(place.Width > 0 && place.Height > 0 && page.Contains(place), $"{id} stands at {place} in a view of {page}");
        }

        // What is asked and what it is asked about start on one line - a box with only a widest width stands centred.
        var starts = new[] { "checkWhich", "checkExpected", "checkReady" }
            .Select(id => WpfHost.On(() => Find<FrameworkElement>(window, id).TransformToAncestor(window.CheckPage).Transform(default).X))
            .ToList();

        Assert.True(starts.Max() - starts.Min() <= 1, "the question, the box and the ready answers start at " + string.Join(", ", starts));

        // The caption is as tall as its words need in the place it was given - its own width says nothing, because words
        // that do not wrap are as wide as they like and are cut at the edge.
        var (tall, needed) = WpfHost.On(() =>
        {
            var caption = Beneath(window.CheckPage).OfType<TextBlock>().Single(text => text.Text == Texts.Of("gui.check.command.powershell7"));
            var onOneLine = new TextBlock { Text = caption.Text, Style = caption.Style, TextWrapping = TextWrapping.NoWrap };

            onOneLine.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

            var given = ((FrameworkElement)VisualTreeHelper.GetParent(caption)).ActualWidth;

            return (caption.ActualHeight, onOneLine.DesiredSize.Height * Math.Ceiling(onOneLine.DesiredSize.Width / given));
        });

        Assert.True(tall + 1 >= needed, $"the caption over the command is {tall:0} tall at {width} by {height} and needs {needed:0}");

        var rows = WpfHost.On(() => Find<DataGrid>(window, "checkLines").ActualHeight);

        Assert.True(rows >= 90, $"the table is {rows:0} tall at {width} by {height}, which is not three lines of it");
    }

    /// <summary>
    /// The button says what became of the copy, because an open plan covers the line that would say it - and "Copied"
    /// over a clipboard that still holds something else is how the wrong command gets pasted.
    /// </summary>
    [Theory]
    [InlineData(true, "gui.plan.copied")]
    [InlineData(false, "gui.plan.notCopied")]
    public void A_copy_button_says_whether_the_command_was_copied(bool reached, string word)
    {
        // The words live in the application's resources, which the host puts there on its first use.
        _ = WpfHost.Resources;

        var said = WpfHost.On(() =>
        {
            var button = new Button { Tag = "bws check", Content = "before" };
            string? handed = null;

            CopiedWord.Ask(this, new RoutedEventArgs(ButtonBase.ClickEvent, button), (_, asked) =>
            {
                handed = asked.Command;
                asked.Copied = reached;
            });

            return (handed, button.Content as string);
        });

        Assert.Equal(("bws check", Texts.Of(word)), said);
    }

    /// <summary>
    /// A press on the heels of another. The button used to take the first answer for its own word and keep it, so a copy
    /// that failed ended with a button saying "Copied" for as long as the window was open.
    /// </summary>
    [Fact]
    public void A_second_copy_right_after_the_first_ends_with_the_buttons_own_word()
    {
        _ = WpfHost.Resources;

        var button = WpfHost.On(() => new Button { Tag = "bws check", Content = "before" });

        foreach (var reached in (bool[])[true, false])
        {
            WpfHost.On(() => CopiedWord.Ask(this, new RoutedEventArgs(ButtonBase.ClickEvent, button), (_, asked) => asked.Copied = reached));
        }

        Assert.Equal(Texts.Of("gui.plan.notCopied"), WpfHost.On(() => button.Content as string));
        WpfHost.Until(() => button.Content as string == "before", "the button got its own word back");
    }

    private static T Find<T>(MainWindow window, string id) where T : FrameworkElement =>
        Beneath(window.CheckPage).OfType<T>().First(element => AutomationProperties.GetAutomationId(element) == id);

    private static IEnumerable<DependencyObject> Beneath(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);

            yield return child;

            foreach (var below in Beneath(child))
            {
                yield return below;
            }
        }
    }

    private static void Press(MainWindow window, string id) =>
        WpfHost.On(() => Find<Button>(window, id).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));

    private static void Open(MainWindow window) =>
        WpfHost.On(() => window.Actions.AuditMenu.Items.OfType<MenuItem>()
            .Single(item => AutomationProperties.GetAutomationId(item) == "checkOpen")
            .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)));

    private static async Task<(MainWindow Window, MainViewModel Model)> Ready(params Bws.Core.ScmEntry[] entries)
    {
        var model = new MainViewModel(
            new LiveMachine(entries.Length > 0 ? entries : [Rows.Entry("Spooler"), Rows.Stopped("Fax"), Rows.Driver("disk")]),
            new SteppedClock());

        await model.LoadAsync();

        return (WpfHost.Window(model), model);
    }

    private static async Task<(MainWindow Window, MainViewModel Model)> Opened(params Bws.Core.ScmEntry[] entries)
    {
        var (window, model) = await Ready(entries);

        Open(window);
        LaidOut(window, 1650, 1050);

        return (window, model);
    }

    /// <summary>
    /// The inside of the window at a size, laid out - the window itself is never shown here, and a part that has not
    /// been measured has no controls in it yet. Twice, because the first pass is what attaches the bindings.
    /// </summary>
    private static void LaidOut(MainWindow window, double width, double height)
    {
        for (var pass = 0; pass < 2; pass++)
        {
            WpfHost.Settled();
            WpfHost.On(() =>
            {
                var inside = (FrameworkElement)window.Content;

                inside.Measure(new Size(width, height));
                inside.Arrange(new Rect(0, 0, width, height));
                inside.UpdateLayout();
            });
        }
    }
}
