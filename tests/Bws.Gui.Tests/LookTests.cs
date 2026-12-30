using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bws.Gui.Tests;

/// <summary>
/// Every style of the new look, put on a real control and shown. A name that exists nowhere is no error in WPF: the
/// control simply has no colour or no height, so what is asked here is what came out and not only whether it was read.
///
/// And every picture, drawn on 20 units and shown in any number of pixels: its straight lines must stand on whole pixels,
/// because a line between two of them is a grey smear two pixels wide.
/// </summary>
[Collection(nameof(Look))]
public sealed class LookTests
{
    public static TheoryData<string> EveryTheme => [.. Look.Themes];

    [Theory]
    [MemberData(nameof(EveryTheme))]
    public void Every_style_gives_a_control_its_look(string theme)
    {
        var (host, all) = LookHost.Of(() => new WrapPanel(), new LookChoice(theme));
        using var _ = host;

        WpfHost.On(() =>
        {
            foreach (var (name, style) in Styles(host))
            {
                all.Children.Add(Wearing(name, style));
            }

            all.UpdateLayout();
            Assert.True(all.Children.Count > 30, $"Only {all.Children.Count} styles were read.");

            foreach (var one in all.Children.OfType<FrameworkElement>())
            {
                Assert.True(one is not Control { Template: null }, $"{one.Tag} has no template.");
                Assert.True(one.ActualHeight > 0 || one is TextBlock or Border, $"{one.Tag} takes no room.");
            }
        });
    }

    /// <summary>Whatever a row of the list stands on, every word in it can be read: 4.5 to 1, as WCAG 2.2 asks of words of this size.</summary>
    [Theory]
    [MemberData(nameof(EveryTheme))]
    public void The_words_of_a_row_can_be_read_on_every_ground_it_has(string theme)
    {
        var (host, _) = LookHost.Of(() => new Border(), new LookChoice(theme));
        using var _1 = host;

        WpfHost.On(() =>
        {
            var looks = new RowLook(1);
            var grounds = new[] { Look.Brush("SurfacePage"), looks.Hover, looks.Fresh, looks.Selected };
            string[] words = ["TextMain", "TextSecondary", "TextMuted", "MeaningRunning", "MeaningWarning", "MeaningProblem", "AccentText"];

            Assert.All(
                from ground in grounds from word in words select (Ground: Of(ground), Word: word),
                pair => Assert.True(
                    ContrastGuards.Contrast(pair.Ground, Of(Look.Brush(pair.Word))) >= 4.5, $"{pair.Word} on {pair.Ground} cannot be read."));
        });

        static Color Of(Brush brush) => ((SolidColorBrush)brush).Color;
    }

    /// <summary>On, off and on for a part are three signs, because a colour alone is none to somebody who does not see it.</summary>
    [Theory]
    [InlineData(true, "IconCheck")]
    [InlineData(null, "IconMinus")]
    [InlineData(false, null)]
    public void A_filter_says_by_a_sign_whether_it_is_on(bool? on, string? sign)
    {
        var (host, chip) = LookHost.Of(() =>
        {
            var made = new ToggleButton { IsThreeState = true, IsChecked = on, Content = "Running" };
            made.SetResourceReference(FrameworkElement.StyleProperty, "Chip");

            return made;
        });
        using var _ = host;

        WpfHost.On(() =>
        {
            var mark = Below(chip).OfType<Icon>().Single();
            Assert.Equal(sign is not null, mark.IsVisible);
            Assert.True(sign is null || ReferenceEquals(chip.FindResource(sign), mark.Picture));
        });
    }

    [Fact]
    public void Every_name_a_style_asks_for_is_in_the_look()
    {
        var root = Path.Combine(SourceTree.Root(), "src", "Bws.Gui", "Look");
        var (host, part) = LookHost.Of(() => new Border());
        using var _ = host;
        var asked = Directory.EnumerateFiles(root, "*.xaml")
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"\{(?:Dynamic|Static)Resource ([A-Za-z]+)\}", RegexOptions.None, TimeSpan.FromSeconds(5)))
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        Assert.True(asked.Count > 40, $"Only {asked.Count} names were read.");
        Assert.Equal([], WpfHost.On(() => asked.Where(name => part.TryFindResource(name) is null).ToList()));
    }

    [Fact]
    public void The_cross_in_a_field_empties_it()
    {
        var (host, field) = LookHost.Of(() =>
        {
            // Without the keyboard: a window that is not on the desktop waits for ever when a field in it is handed one.
            var made = new TextBox { Text = "spool", Focusable = false };
            made.SetResourceReference(FrameworkElement.StyleProperty, "SearchField");

            return made;
        });
        using var _ = host;

        WpfHost.On(() =>
        {
            var cross = Below(field).OfType<Button>().Single(Fields.GetClears);
            Assert.Equal(Visibility.Visible, cross.Visibility);
            cross.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Assert.Equal(string.Empty, field.Text);
            field.UpdateLayout();
            Assert.NotEqual(Visibility.Visible, cross.Visibility);
        });
    }

    [Theory]
    [InlineData(16, 1, 0.5)]
    [InlineData(20, 1, 0.5)]
    [InlineData(24, 2, 0)]
    [InlineData(30, 2, 0)]
    [InlineData(35, 3, 0.5)]
    public void A_straight_line_stands_on_whole_pixels(int pixels, int line, double expected)
    {
        var fitted = (PathGeometry)IconFit.Of(Geometry.Parse("M 3,3.4 H 16.7 V 15.2 H 3 Z"), pixels, line);

        Assert.All(Points(fitted), point => Assert.Equal((expected, expected), (Part(point.X), Part(point.Y))));
    }

    [Fact]
    public void A_slanted_line_and_a_curve_keep_their_shape()
    {
        var fitted = (PathGeometry)IconFit.Of(Geometry.Parse("M 3,3 L 8,14 A 4,4 0 0 1 14,9 C 15,8 16,7 17,5"), 40, 1);

        Assert.Equal([new Point(6, 6), new Point(16, 28), new Point(28, 18)], Points(fitted).Take(3));
        Assert.Equal(new Size(8, 8), fitted.Figures[0].Segments.OfType<ArcSegment>().Single().Size);
        Assert.Equal(new Rect(6, 6, 28, 22), new Rect(Math.Round(fitted.Bounds.X), Math.Round(fitted.Bounds.Y), Math.Round(fitted.Bounds.Width), Math.Round(fitted.Bounds.Height)));
    }

    /// <summary>A round shape closes where it began. That is a line of no length, and it has no side to stand on a pixel.</summary>
    [Fact]
    public void A_shape_that_ends_where_it_began_is_not_straightened_there()
    {
        var fitted = (PathGeometry)IconFit.Of(Geometry.Parse("M 3.3,3.4 C 5,1 9,1 10,4 C 9,9 5,9 3.3,3.4 L 3.3,3.4 Z"), 30, 1);

        Assert.Equal((4.95, 5.1), (Math.Round(fitted.Figures[0].StartPoint.X, 6), Math.Round(fitted.Figures[0].StartPoint.Y, 6)));
    }

    [Fact]
    public void The_same_size_is_worked_out_once_and_many_sizes_are_not_kept_for_ever()
    {
        var picture = Geometry.Parse("M 2,2 H 18");
        var first = IconFit.Of(picture, 20, 1);

        Assert.Same(first, IconFit.Of(picture, 20, 1));
        Assert.True(first.IsFrozen);

        foreach (var pixels in Enumerable.Range(21, 20))
        {
            IconFit.Of(picture, pixels, 1);
        }

        Assert.NotSame(first, IconFit.Of(picture, 20, 1));
    }

    [Fact]
    public void Every_picture_fits_into_its_room_in_every_size()
    {
        // The application of the tests, without which nobody knows what such an address means.
        _ = WpfHost.Resources;
        var pictures = WpfHost.On(() =>
        {
            var icons = new ResourceDictionary { Source = new Uri("pack://application:,,,/BetterWindowsServices;component/Look/Icons.xaml") };

            return icons.Keys.OfType<string>().Order(StringComparer.Ordinal).Where(key => icons[key] is Geometry)
                .Select(key => (Name: key, Picture: (Geometry)((Geometry)icons[key]).GetAsFrozen())).ToList();
        });

        Assert.True(pictures.Count > 30, $"Only {pictures.Count} pictures were read.");

        // From the smallest one on an ordinary screen to the largest on one of 300%, with every line in between.
        foreach (var ((name, picture), pixels, line) in
            from one in pictures from pixels in Enumerable.Range(10, 90) from line in new[] { 1, 2, 3, 4 } select (one, pixels, line))
        {
            var bounds = IconFit.Of(picture, pixels, line).Bounds;

            Assert.True(Rect.Inflate(new Rect(0, 0, pixels, pixels), 1, 1).Contains(bounds), $"{name} in {pixels} pixels takes {bounds}.");
        }
    }

    /// <summary>
    /// A template that fails when it is first laid out fails while nobody waits for it. The tests hear of it, and the thread
    /// they share goes on.
    /// </summary>
    [Fact]
    public void What_the_window_does_by_itself_is_said_when_it_fails()
    {
        WpfHost.On(() => { _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => throw new FormatException("nobody waited")); });

        Assert.Contains("nobody waited", Assert.Throws<InvalidOperationException>(WpfHost.Settled).Message, StringComparison.Ordinal);
        Assert.Equal(3, WpfHost.On(() => 3));

        // What a test asked for itself fails in that test and is left over for no other.
        Assert.Throws<FormatException>(() => WpfHost.On(() => int.Parse("x", CultureInfo.InvariantCulture)));
        Assert.Throws<FormatException>(() => WpfHost.On(() => { _ = int.Parse("x", CultureInfo.InvariantCulture); }));
        WpfHost.Settled();
    }

    private static FrameworkElement Wearing(string name, Style style)
    {
        var type = style.TargetType == typeof(ButtonBase) ? typeof(Button) : style.TargetType;
        var one = (FrameworkElement)Activator.CreateInstance(type)!;
        (one.Tag, one.Style) = (name, style);

        if (one is ContentControl content and not (ScrollViewer or ToolTip))
        {
            content.Content = "Words";
        }
        else if (one is Message message)
        {
            // One that has nothing to say takes no room, and should not.
            message.Text = "Words";
        }

        Nav.SetCount(one, "250");
        Nav.SetOutlined(one, !Nav.GetFilled(one));

        return one;
    }

    /// <summary>What opens in a window of its own is left out, and the line around what holds the keyboard, which is worn by no control.</summary>
    private static IEnumerable<(string Name, Style Style)> Styles(LookHost host) =>
        from file in host.Files
        from System.Collections.DictionaryEntry entry in file
        let style = entry.Value as Style
        where style is not null && typeof(FrameworkElement).IsAssignableFrom(style.TargetType)
        where style.TargetType != typeof(ContextMenu) && style.TargetType != typeof(ToolTip) && style.TargetType != typeof(MenuItem)
        select (entry.Key.ToString()!, style);

    private static IEnumerable<DependencyObject> Below(DependencyObject one) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(one))
            .Select(at => VisualTreeHelper.GetChild(one, at))
            .SelectMany(child => Below(child).Prepend(child));

    private static double Part(double at) => Math.Round(at - Math.Floor(at), 6) % 1;

    private static IEnumerable<Point> Points(PathGeometry picture) => picture.Figures.SelectMany(figure =>
        figure.Segments.SelectMany(segment => segment switch
        {
            LineSegment one => [one.Point],
            PolyLineSegment many => many.Points,
            ArcSegment arc => [arc.Point],
            _ => (IEnumerable<Point>)[],
        }).Prepend(figure.StartPoint));
}
