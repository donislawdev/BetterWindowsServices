namespace Bws.Screens;

/// <summary>
/// One page of the program. The menu is made from the table of these, so a new page is a new line here and not a new piece
/// of the window - and a program in a terminal will draw the same table its own way.
/// </summary>
/// <param name="Id">What the code and the tests call it. Never shown.</param>
/// <param name="WordKey">Its name, in the menu and over the page.</param>
/// <param name="HintKey">What is on it, for somebody who points at the line.</param>
/// <param name="Picture">The name of its picture, which whoever draws the menu looks up.</param>
public sealed record ScreenPage(string Id, string WordKey, string HintKey, string Picture)
{
    /// <summary>The heading it stands under in the menu.</summary>
    public string GroupKey { get; init; } = string.Empty;

    /// <summary>Which list it is, for a page that is a list.</summary>
    public EntryScope? Scope { get; init; }

    /// <summary>
    /// The page whose line stays marked while this one is open, for a page with no line of its own: a search or a link leads
    /// to it. Empty for a page that has one.
    /// </summary>
    public string Under { get; init; } = string.Empty;

    public string Word => Texts.Of(WordKey);

    public string Hint => Texts.Of(HintKey);

    public string Group => GroupKey.Length == 0 ? string.Empty : Texts.Of(GroupKey);
}

/// <summary>Every page there is, in the order the menu shows them.</summary>
internal static class ScreenPages
{
    private const string OnThisComputer = "gui.nav.group.computer";

    internal static IReadOnlyList<ScreenPage> All { get; } =
    [
        new ScreenPage("services", "gui.scope.services", "gui.scope.services.hint", "IconServices") { GroupKey = OnThisComputer, Scope = EntryScope.Services },
        new ScreenPage("drivers", "gui.scope.drivers", "gui.scope.drivers.hint", "IconDrivers") { GroupKey = OnThisComputer, Scope = EntryScope.Drivers },
        new ScreenPage("all", "gui.nav.all", "gui.scope.all.hint", "IconAll") { GroupKey = OnThisComputer, Scope = EntryScope.Everything, Under = "services" }
    ];

    /// <summary>The page of a list.</summary>
    internal static ScreenPage Of(EntryScope scope) => All.Single(page => page.Scope == scope);
}
