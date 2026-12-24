using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Bws.Core.Assistants;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The settings card that says how far an AI assistant may go. It writes a permission, so what these hold is that the
/// mark, the file and <c>bws mcp</c> never say different things. What the file itself may look like is
/// AssistantReadingTests' and AssistantAccess's.
/// </summary>
public sealed class AssistantSettingsGuards
{
    /// <summary>Through the real buttons and the real file: the press is kept, marked, and the part about an app comes up with it.</summary>
    [Fact]
    public void A_press_is_written_to_the_file_the_command_line_reads()
    {
        var file = WpfHost.Nowhere();
        var folder = Path.GetDirectoryName(file.Where)!;
        var page = new AssistantSettings(Asking(file.Assistants, file.AllowAssistants));
        var view = Drawn(page);

        Assert.Equal([true, false, false, false], Marks(view));
        Assert.False(page.CanConnect);

        foreach (var (line, reach) in ((int, AssistantReach)[])[(3, AssistantReach.Risky), (1, AssistantReach.Read), (2, AssistantReach.Change), (0, AssistantReach.Off)])
        {
            Press(view, line);

            Assert.Equal(new AssistantAccessReading(reach, null), AssistantAccess.Read(folder));
            Assert.Equal(line, Marks(view).IndexOf(true));
            Assert.Single(Marks(view), marked => marked);
            Assert.Equal(reach != AssistantReach.Off, page.CanConnect);
            Assert.False(page.SaysTrouble);
        }
    }

    /// <summary>
    /// The sheet of samples draws this card several times in one window. WPF keeps one mark to a group in the whole
    /// window, so with a shared name a press in one card would take the mark out of every other.
    /// </summary>
    [Fact]
    public void A_press_in_one_card_leaves_the_marks_of_another()
    {
        var kept = AssistantReach.Read;
        var pressed = Drawn(new AssistantSettings(Asking(() => new AssistantAccessReading(kept, null), reach =>
        {
            kept = reach;

            return null;
        })));
        var other = Drawn(new AssistantSettings(Asking(() => new AssistantAccessReading(AssistantReach.Risky, null), _ => null)));

        Press(pressed, 2);

        Assert.Equal([false, false, true, false], Marks(pressed));
        Assert.Equal([false, false, false, true], Marks(other));
    }

    /// <summary>A write that Windows refused leaves the mark where the file is, and says so.</summary>
    [Fact]
    public void A_press_that_was_not_kept_does_not_stay_marked()
    {
        var page = new AssistantSettings(Asking(() => new AssistantAccessReading(AssistantReach.Read, null), _ => "No."));
        var view = Drawn(page);

        Press(view, 3);

        Assert.Equal([false, true, false, false], Marks(view));
        Assert.Equal("No.", page.Trouble);

        // The sentence was about that press, so it goes with the next look at the file.
        WpfHost.On(() => page.Rethink());
        Assert.False(page.SaysTrouble);
    }

    /// <summary>
    /// A file nobody can use allows nothing, marks nothing, and every line of it can be pressed - "nothing" too, which
    /// a mark there would have made a press that changes nothing.
    /// </summary>
    [Fact]
    public void A_file_that_cannot_be_used_marks_no_line_and_is_written_again_by_any_of_them()
    {
        var file = WpfHost.Nowhere();
        var folder = Path.GetDirectoryName(file.Where)!;

        File.WriteAllText(AssistantAccess.PathIn(folder), """{ "schemaVersion": 1, "allow": "everything" }""");

        var page = new AssistantSettings(Asking(file.Assistants, file.AllowAssistants));
        var view = Drawn(page);

        WpfHost.On(() => page.Rethink());

        Assert.DoesNotContain(true, Marks(view));
        Assert.True(page.SaysTrouble);
        Assert.False(page.CanConnect);

        Press(view, 0);

        Assert.Equal(new AssistantAccessReading(AssistantReach.Off, null), AssistantAccess.Read(folder));
        Assert.Equal([true, false, false, false], Marks(view));
        Assert.False(page.SaysTrouble);
    }

    /// <summary>A damaged file is said when the page is built, before anybody presses anything.</summary>
    [Fact]
    public void A_file_that_cannot_be_used_is_said_from_the_start() =>
        Assert.True(new AssistantSettings(Asking(() => new AssistantAccessReading(AssistantReach.Off, "Why."), _ => null)).SaysTrouble);

    /// <summary>What a terminal wrote meanwhile is what the card shows when the page looks again.</summary>
    [Fact]
    public void What_was_changed_from_a_terminal_is_seen_when_the_page_looks_again()
    {
        var file = WpfHost.Nowhere();
        var page = new AssistantSettings(Asking(file.Assistants, file.AllowAssistants));
        var view = Drawn(page);

        AssistantAccess.Write(Path.GetDirectoryName(file.Where)!, AssistantReach.Change);
        WpfHost.On(() => page.Rethink());

        Assert.Equal([false, false, true, false], Marks(view));
        Assert.True(page.CanConnect);
    }

    /// <summary>Every app has steps of its own, and the text to copy is the one the command line gives, over the whole path.</summary>
    [Fact]
    public void Every_app_says_where_its_text_goes()
    {
        var page = new AssistantSettings(Asking(() => new AssistantAccessReading(AssistantReach.Read, null), _ => null));
        var steps = new List<string>();

        foreach (var app in page.Apps)
        {
            WpfHost.On(() => app.IsOn = true);

            Assert.Equal(AssistantApps.Snippet(app.Value, Program), page.Snippet);
            steps.Add(page.Steps);
        }

        Assert.Equal(AssistantApps.All.Count, steps.Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>A window copied by itself has nothing for an app to start, and says that instead of a path that is not there.</summary>
    [Fact]
    public void Without_the_command_line_beside_it_there_is_nothing_to_copy()
    {
        var page = new AssistantSettings(
            Asking(() => new AssistantAccessReading(AssistantReach.Read, null), _ => null) with { Program = () => null });

        Assert.True(page.SaysNoProgram);
        Assert.False(page.HasProgram);
        Assert.Empty(page.Snippet);
        Assert.Contains(Folder, page.NoProgram, StringComparison.Ordinal);
    }

    /// <summary>The copy button hands over what the field shows, and the window is asked to put it on the clipboard.</summary>
    [Fact]
    public void Copy_hands_over_the_text_that_is_shown()
    {
        var page = new AssistantSettings(Asking(() => new AssistantAccessReading(AssistantReach.Read, null), _ => null));
        var view = Drawn(page);
        var copied = new List<string>();

        WpfHost.On(() =>
        {
            view.CopyRequest += (_, asked) => copied.Add(asked.Command);
            view.Copy.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });

        Assert.Equal([WpfHost.On(() => view.Snippet.Text)], copied);
        Assert.Contains("mcpServers", copied[0], StringComparison.Ordinal);
    }

    private const string Folder = @"D:\Tools\Better Windows Services";
    private const string Program = Folder + @"\bws.exe";

    private static AssistantHands Asking(Func<AssistantAccessReading> read, Func<AssistantReach, string?> allow) =>
        new(read, allow, () => Program, Folder, Account: null);

    private static AssistantsView Drawn(AssistantSettings page)
    {
        _ = WpfHost.Resources;

        return WpfHost.On(() =>
        {
            var view = new AssistantsView { DataContext = page };

            view.Measure(new Size(700, 1200));
            view.Arrange(new Rect(0, 0, 700, 1200));
            view.UpdateLayout();

            return view;
        });
    }

    /// <summary>The four lines as they are drawn, top to bottom.</summary>
    private static List<RadioButton> Lines(AssistantsView view) =>
        [.. In(view).OfType<RadioButton>().Where(line => line.DataContext is SettingOption<AssistantReach>)];

    private static List<bool> Marks(AssistantsView view) =>
        WpfHost.On(() => Lines(view).Select(line => line.IsChecked == true).ToList());

    /// <summary>The press of a person: the button marks itself and the rest follows.</summary>
    private static void Press(AssistantsView view, int line)
    {
        WpfHost.On(() => Lines(view)[line].IsChecked = true);
        WpfHost.Settled();
    }

    private static IEnumerable<DependencyObject> In(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);

            yield return child;

            foreach (var inner in In(child))
            {
                yield return inner;
            }
        }
    }
}
