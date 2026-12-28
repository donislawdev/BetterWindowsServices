using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using Path = System.Windows.Shapes.Path;

namespace Bws.Gui.Tests;

/// <summary>
/// That a press which opens a menu says so with a small arrow - UX-GUI-024, in the changelog of 0.7.0.
///
/// <b>Two halves, because either alone passes over a fault.</b> The markup is read for a button that brings a menu and
/// wears a style of its own, which is how a new one arrives. And each style is drawn, because a style that lost its arrow
/// still has the right name.
/// </summary>
public sealed class MenuMarkGuards
{
    private static readonly string[] Marked = ["MenuButton", "WriteMenu", "RecoveryKind"];

    [Fact]
    public void Every_button_that_brings_a_menu_wears_a_style_with_the_arrow()
    {
        var found = System.IO.Directory
            .EnumerateFiles(System.IO.Path.Combine(SourceTree.Root(), "src", "Bws.Gui"), "*.xaml")
            .Append(System.IO.Path.Combine(SourceTree.Root(), "src", "Bws.Gui", "Themes", "SheetForm.xaml"))
            .SelectMany(file => Bringing(XDocument.Load(file)))
            .ToList();

        // NOT VACUOUS, and the canary: a plain button with a menu is seen, and seen as having no arrow.
        Assert.True(found.Count >= 6, $"Only {found.Count} buttons with a menu were found in the markup.");
        Assert.Equal([null], Bringing(XDocument.Parse("<Grid><Button><Button.ContextMenu><ContextMenu /></Button.ContextMenu></Button></Grid>")));

        Assert.All(found, style => Assert.Contains(style, Marked));
    }

    [Theory]
    [InlineData("MenuButton", true)]
    [InlineData("WriteMenu", true)]
    [InlineData("RecoveryKind", true)]
    [InlineData("WriteAction", false)]
    public void The_arrow_is_drawn(string style, bool expected)
    {
        _ = WpfHost.Resources;

        var drawn = WpfHost.On(() =>
        {
            var button = new Button { Content = "Words", Style = (Style)Application.Current.FindResource(style) };

            button.Measure(new Size(400, 100));
            button.Arrange(new Rect(0, 0, 400, 100));
            button.UpdateLayout();

            var arrow = (Style)Application.Current.FindResource("MenuMark");
            var marks = Beneath(button).OfType<Path>().Where(mark => mark.Style == arrow).ToList();
            var drawn = marks.Exists(Drawn);

            // The canary: the same mark with nothing in it keeps its room and is not an arrow any more.
            foreach (var mark in marks)
            {
                mark.Data = null;
            }

            button.UpdateLayout();
            Assert.True(marks.TrueForAll(mark => mark.ActualWidth > 0 && !Drawn(mark)), "A mark with nothing in it was taken for an arrow.");

            return drawn;
        });

        Assert.Equal(expected, drawn);
    }

    /// <summary>Whether anything was painted. The width and the height come from the style, so an empty mark has both.</summary>
    private static bool Drawn(Path mark) => mark.Fill is not null && !VisualTreeHelper.GetContentBounds(mark).IsEmpty;

    /// <summary>The name of the style of every button in a piece of markup that brings a menu, null for one with none.</summary>
    private static List<string?> Bringing(XDocument markup) =>
    [
        .. markup.Descendants()
            .Where(element => element.Name.LocalName == "Button.ContextMenu")
            .Select(menu => ((string?)menu.Parent!.Attribute("Style"))?.Replace("{StaticResource ", string.Empty, StringComparison.Ordinal).TrimEnd('}'))
    ];

    private static IEnumerable<DependencyObject> Beneath(DependencyObject from)
    {
        for (var at = 0; at < VisualTreeHelper.GetChildrenCount(from); at++)
        {
            var child = VisualTreeHelper.GetChild(from, at);

            yield return child;

            foreach (var further in Beneath(child))
            {
                yield return further;
            }
        }
    }
}
