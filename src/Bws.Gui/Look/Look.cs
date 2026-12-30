using System.IO.Packaging;
using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Appearance;
using Wpf.Ui.Markup;

namespace Bws.Gui;

/// <summary>What a person chose about how the window looks.</summary>
/// <param name="Theme">One of <see cref="Look.Themes"/>.</param>
/// <param name="Text">1 is the size Windows gives words. Rows and buttons grow with it, margins do not.</param>
/// <param name="Whole">1 is everything as designed. This one enlarges the whole content.</param>
/// <param name="Compact">Lower rows, more of them. For somebody who lives in the list.</param>
internal sealed record LookChoice(string Theme = "Dark", double Text = 1, double Whole = 1, bool Compact = false);

/// <summary>
/// How the whole window looks, in one place: which theme, how large the words are, how large everything is. A view
/// names a colour or a size and never says it, so changing any of them is exchanging a dictionary, and an open window
/// follows without a restart.
///
/// <b>Of the control library it takes the few files a window uses.</b> The library's own dictionary merges about eighty,
/// and every one is read when the program starts and stays in memory.
/// </summary>
internal static class Look
{
    private static readonly string[] FromLibrary =
    [
        "Resources/Fonts", "Resources/Variables", "Resources/StaticColors", "Resources/Typography",
        "Resources/DefaultFocusVisualStyle", "Resources/DefaultTextBoxScrollViewerStyle",
        "Controls/TextBlock/TextBlock", "Controls/Button/Button", "Controls/TextBox/TextBox",
        "Controls/TitleBar/TitleBar", "Controls/FluentWindow/FluentWindow", "Controls/Window/Window",
    ];

    /// <summary>In this order: a file may name what stands in one before it.</summary>
    private static readonly string[] Ours =
        ["Values", "Icons", "Words", "Buttons", "Chips", "Nav", "Cards", "Headings", "Fields", "Scroll", "Menus", "Message", "Suggestions", "Search", "Copy", "Pane", "PaneLists"];

    /// <summary>
    /// The library's names for colours, answered with ours. A control of the library then follows our theme, and a new
    /// theme does not have to know that the library exists.
    /// </summary>
    private static readonly (string Theirs, string Ours)[] Bridge =
    [
        ("TextFillColorPrimaryBrush", "TextMain"), ("TextFillColorSecondaryBrush", "TextSecondary"),
        ("TextFillColorTertiaryBrush", "TextMuted"), ("TextFillColorDisabledBrush", "TextDisabled"),
        ("TextOnAccentFillColorPrimaryBrush", "TextOnFill"),
        ("AccentFillColorDefaultBrush", "AccentFill"), ("AccentFillColorSecondaryBrush", "AccentFillHover"),
        ("AccentTextFillColorPrimaryBrush", "AccentText"),
        ("SystemAccentColorPrimaryBrush", "AccentFill"), ("SystemAccentColorSecondaryBrush", "AccentFillHover"),
        ("TitleBarForeground", "TextMain"), ("TitleBarButtonForeground", "TextMain"),
        ("TitleBarButtonForegroundFilled", "TextMain"),
    ];

    private static ResourceDictionary _into = [];
    private static ResourceDictionary _library = [];
    private static ResourceDictionary _colours = [];
    private static ResourceDictionary _sizes = [];

    /// <summary>
    /// Every theme, by the name of its file. A new one is a new file, written by tools/new-window/palettes.py, and a
    /// word here.
    /// </summary>
    internal static IReadOnlyList<string> Themes { get; } =
        ["Dark", "Light", "Graphite", "Midnight", "Paper", "Terminal", "Contrast"];

    /// <summary>After the colours or the sizes were exchanged, for what draws itself and is not told by a resource.</summary>
    internal static event EventHandler? Changed;

    internal static LookChoice Now { get; private set; } = new();

    /// <summary>
    /// How much more room the letters of the theme need. In a face where every letter is as wide as an "m" it is a sixth.
    /// </summary>
    internal static double Wide => WideIn(Now.Theme);

    /// <summary>
    /// How letters are placed. Where a pixel is as large as at 100 %, letters set between pixels look soft, so there
    /// each stands on whole ones, as in the rest of Windows. From 125 % on the finer placing is the better one.
    /// </summary>
    internal static TextFormattingMode Letters(double screen) =>
        screen < 1.2 ? TextFormattingMode.Display : TextFormattingMode.Ideal;

    /// <summary>Puts the whole look into the resources of an application, or of a part of a window in a test.</summary>
    internal static void Begin(ResourceDictionary into, LookChoice choice)
    {
        ArgumentNullException.ThrowIfNull(into);
        ArgumentNullException.ThrowIfNull(choice);

        _into = into;
        Now = choice;
        (_library, _colours, _sizes) = (Library(choice.Theme), Colours(choice.Theme), LookSizes.Of(choice));
        var merged = into.MergedDictionaries;
        merged.Add(_library);

        foreach (var name in FromLibrary)
        {
            merged.Add(File(typeof(ThemesDictionary), name));
        }

        merged.Add(_colours);
        merged.Add(_sizes);

        foreach (var name in Ours)
        {
            merged.Add(File(name));
        }
    }

    /// <summary>Exchanges what is different, and an open window shows it at once.</summary>
    internal static void Use(LookChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        if (choice == Now)
        {
            return;
        }

        if (choice.Theme != Now.Theme)
        {
            _library = Instead(_library, Library(choice.Theme));
            _colours = Instead(_colours, Colours(choice.Theme));
        }

        _sizes = Instead(_sizes, LookSizes.Of(choice));
        Now = choice;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Calls this after every change of the look, for as long as the element is on the screen. An element that was closed
    /// is not held by it, so a page that was left can be forgotten.
    /// </summary>
    internal static void Follow(FrameworkElement element, Action then)
    {
        ArgumentNullException.ThrowIfNull(element);

        var seen = Now;

        void Heard(object? sender, EventArgs e)
        {
            seen = Now;
            then();
        }

        element.Loaded += (_, _) =>
        {
            // Windows can say twice that an element was loaded, and it still listens once.
            Changed -= Heard;
            Changed += Heard;

            // Another look was chosen while its page was closed.
            if (!ReferenceEquals(seen, Now))
            {
                Heard(null, EventArgs.Empty);
            }
        };
        element.Unloaded += (_, _) => Changed -= Heard;
    }

    internal static Brush Brush(string name) => (Brush)_into[name];

    internal static double Size(string name) => (double)_into[name];

    internal static FontFamily Face(string name) => (FontFamily)_into[name];

    internal static double Round(string name) => ((CornerRadius)_into[name]).TopLeft;

    internal static double WideIn(string theme) => theme == "Terminal" ? 1.16 : 1;

    private static ThemesDictionary Library(string theme) =>
        new() { Theme = theme is "Light" or "Paper" ? ApplicationTheme.Light : ApplicationTheme.Dark };

    private static ResourceDictionary Colours(string theme)
    {
        var colours = File("Themes/" + theme);
        var both = new ResourceDictionary();
        both.MergedDictionaries.Add(colours);

        foreach (var (theirs, ours) in Bridge)
        {
            both[theirs] = colours[ours];
        }

        return both;
    }

    /// <summary>Puts a file where another one stood. The order says which of two equal names counts.</summary>
    private static ResourceDictionary Instead(ResourceDictionary old, ResourceDictionary file)
    {
        var merged = _into.MergedDictionaries;
        merged[merged.IndexOf(old)] = file;

        return file;
    }

    private static ResourceDictionary File(string name) => File(typeof(Look), "Look/" + name);

    /// <summary>
    /// A file of markup out of the program one of whose types is given. The name of that program is said, because a test
    /// reads these files from another one.
    /// </summary>
    private static ResourceDictionary File(Type from, string name) => new()
    {
        Source = new Uri($"{PackUriHelper.UriSchemePack}://application:,,,/{from.Assembly.GetName().Name};component/{name}.xaml"),
    };
}
