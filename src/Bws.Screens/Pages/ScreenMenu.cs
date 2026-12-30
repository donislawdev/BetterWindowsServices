using System.Globalization;

namespace Bws.Screens;

/// <summary>One line of the menu: the page it leads to, how much there is on it, and whether somebody is there.</summary>
public sealed class MenuLine : Observable
{
    private string _count = string.Empty;
    private bool _isHere;

    internal MenuLine(ScreenPage page) => Page = page;

    public ScreenPage Page { get; }

    /// <summary>Empty until something was counted, because a nought would be an answer.</summary>
    public string Count
    {
        get => _count;
        internal set => Set(ref _count, value);
    }

    public bool IsHere
    {
        get => _isHere;
        internal set
        {
            // Said also when it did not change: the button that was pressed has marked itself already.
            _isHere = value;
            Raise(nameof(IsHere));
        }
    }
}

/// <summary>Lines of the menu that belong together, under one heading.</summary>
public sealed record MenuGroup(string Title, IReadOnlyList<MenuLine> Lines);

/// <summary>
/// The menu of the program, out of the table of pages. A page that stands under another one has no line of its own, and the
/// line of the other one is marked while somebody is on it.
/// </summary>
public sealed class ScreenMenu
{
    private readonly IReadOnlyList<MenuLine> _lines;

    internal ScreenMenu(IReadOnlyList<ScreenPage> pages)
    {
        Groups =
        [
            .. pages
                .Where(page => page.Under.Length == 0)
                .GroupBy(page => page.GroupKey, StringComparer.Ordinal)
                .Select(group => new MenuGroup(group.First().Group, [.. group.Select(page => new MenuLine(page))])),
        ];
        _lines = [.. Groups.SelectMany(group => group.Lines)];
    }

    public IReadOnlyList<MenuGroup> Groups { get; }

    internal void Here(ScreenPage page)
    {
        ArgumentNullException.ThrowIfNull(page);

        foreach (var line in _lines)
        {
            line.IsHere = line.Page.Id == (page.Under.Length > 0 ? page.Under : page.Id);
        }
    }

    internal void Counted(ListPage said)
    {
        ArgumentNullException.ThrowIfNull(said);

        foreach (var line in _lines)
        {
            line.Count = line.Page.Scope switch
            {
                EntryScope.Services => Said(said.Services),
                EntryScope.Drivers => Said(said.Drivers),
                _ => string.Empty,
            };
        }
    }

    private static string Said(int? count) => count?.ToString(CultureInfo.CurrentCulture) ?? string.Empty;
}
