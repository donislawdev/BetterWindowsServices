namespace Bws.Gui.ViewModels;

/// <summary>
/// The bar of tabs across the top of the window: which page is up - one of the three lists, or the Tools
/// page - and what moving between them does. `docs/PROJEKT-TOOLS-20261020.md`, owner's decisions T-a and
/// T-e of 2026-10-20.
///
/// <b>ITS OWN CLASS BECAUSE "WHICH PAGE" IS NOT "WHICH ROWS".</b> MainViewModel is the list's model: what the
/// window shows and how it got there. Until the Tools tab, the bar only ever chose a list, so its positions
/// lived there as a property. A tab that is not a list is a second subject, and the size ratchet said so the
/// same day - the list's model stood at the edge of the band for state and for members, and the tab would
/// have taken it over both.
///
/// <b>It owns the marks and the Tools page, and the list's model owns what happens to the list.</b> What leaving
/// a page does to the overview, the views of the audit and the panel is handed in as one action, and moving
/// the scope as another, so this class never reaches into the list - and a test can build it without one.
///
/// <b>A TAB, NOT A VIEW IN THE MIDDLE.</b> The views of the audit stand where the list was and belong to it, so
/// the list's tab stays marked over them. The Tools tab is a page of its own: the search,
/// the filters and the actions go (the window arranges that), the query and the scope wait untouched, and no
/// list tab is marked while it is up.
///
/// <b>THE OVERVIEW IS A VIEW IN THE MIDDLE WITH A TAB OF ITS OWN</b>, since 2026-12-23 (UX-GUI-026): it is about the
/// machine and not about any one list, so "Services" underlined over it was untrue. It stays a view, because it
/// comes and goes the way the others do (<see cref="Middle"/>) - only its mark is here.
/// </summary>
public sealed class Tabs : Observable
{
    private readonly Action _clearTheMiddle;
    private readonly Action<EntryScope> _scope;
    private readonly Action _moved;
    private readonly OverviewScreen _overview;

    /// <summary>
    /// Which page is up. ONE VALUE RATHER THAN A FLAG PER PAGE since the settings page arrived on
    /// 2026-11-17 - two flags could both be true, and nothing would say which page the window shows.
    /// </summary>
    private Page _page;

    private enum Page
    {
        List,
        Tools,
        Settings
    }

    /// <param name="tools">What the Tools page holds.</param>
    /// <param name="overview">The summary of the machine, whose tab this marks and presses.</param>
    /// <param name="current">The scope the list is on.</param>
    /// <param name="count">How many entries a scope's list holds, for the number beside its tab.</param>
    /// <param name="scope">Moves the list to a scope, through the list's own setter.</param>
    /// <param name="clearTheMiddle">
    /// Puts away whatever stands where the list was - the overview, a comparison, the form before a
    /// snapshot, the change history - and the panel about one entry. Asked when a page arrives, because the
    /// newer thing somebody asked for wins, the rule <see cref="Middle"/> holds.
    /// </param>
    /// <param name="moved">
    /// Tells the list's model the page moved, so the line under the window says again whether it may speak
    /// about a list.
    /// </param>
    internal Tabs(
        ToolsPage tools,
        OverviewScreen overview,
        Func<EntryScope> current,
        Func<EntryScope, int> count,
        Action<EntryScope> scope,
        Action clearTheMiddle,
        Action moved)
    {
        Tools = tools;
        _overview = overview;
        _scope = scope;
        _clearTheMiddle = clearTheMiddle;
        _moved = moved;

        // No position is the page while the Tools page is, or while the overview stands where the list was -
        // which is what the null says. A press on a position goes through ShowTheList.
        Positions = Scopes.Positions(
            () => _page != Page.List || _overview.Showing ? null : current(), ShowTheList, count);

        // The overview comes and goes by more roads than its tab - a first run opens on it, its own buttons and
        // a view of the audit put it away - so the marks follow it rather than the press.
        _overview.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(OverviewScreen.Showing))
            {
                MarkAgain();
            }
        };
    }

    /// <summary>Asks every tab again whether it is the one on screen.</summary>
    private void MarkAgain()
    {
        foreach (var position in Positions)
        {
            position.Rethink();
        }

        Raise(nameof(OverviewTabOn));
        Raise(nameof(ToolsTabOn));
    }

    /// <summary>
    /// The overview tab's mark, which is what the tab binds. Its setter ignores false for the reason
    /// <see cref="ToolsTabOn"/> gives.
    /// </summary>
    public bool OverviewTabOn
    {
        get => _page == Page.List && _overview.Showing;

        set
        {
            if (value)
            {
                Show(Page.List);
                _overview.Showing = true;
            }

            Raise(nameof(OverviewTabOn));
        }
    }

    /// <summary>The list tabs, in the order they are shown.</summary>
    public IReadOnlyList<ScopeChoice> Positions { get; }

    /// <summary>What the Tools page holds.</summary>
    public ToolsPage Tools { get; }

    /// <summary>Whether the page is one of the lists rather than the Tools page or the settings.</summary>
    internal bool OnAList => _page == Page.List;

    /// <summary>
    /// Whether the Tools page is up. Arriving puts away whatever stands where the list was, so leaving lands
    /// on the list itself rather than on a screen nobody asked to come back to.
    /// </summary>
    public bool ShowingTools
    {
        get => _page == Page.Tools;

        set => Show(value ? Page.Tools : _page == Page.Tools ? Page.List : _page);
    }

    /// <summary>
    /// Whether the settings page is up - `docs/PROJEKT-USTAWIENIA-20261117.md`. A page of its own the way the
    /// Tools page is one: no list tab is marked, and a list tab or Escape is the way back.
    /// </summary>
    public bool ShowingSettings
    {
        get => _page == Page.Settings;

        set => Show(value ? Page.Settings : _page == Page.Settings ? Page.List : _page);
    }

    private void Show(Page page)
    {
        if (_page == page)
        {
            return;
        }

        // THE PAGE FIRST, THEN THE MIDDLE CLEARED - a review of #83. Putting the overview or a view of
        // the audit away raises notifications, and the window arranges itself and the line under it
        // speaks on each of them. With the page still the list at that moment the list was "on screen"
        // for the length of the clearing - its controls drawn and its sentence said on the way to a
        // page that has neither.
        _page = page;

        if (page != Page.List)
        {
            _clearTheMiddle();
        }

        if (page == Page.Tools)
        {
            Tools.Rethink();
        }

        // The other tabs read this to know they are not the page any more.
        MarkAgain();

        Raise(nameof(ShowingTools));
        Raise(nameof(ShowingSettings));
        _moved();
    }

    /// <summary>
    /// The Tools tab's mark, which is what the tab binds.
    ///
    /// <b>The setter ignores false, for the reason ScopeChoice.IsOn ignores it</b>: the tabs are one group of
    /// radio buttons, and the group tells the tab being left that it is off BEFORE it tells the new one it is
    /// on. Acting on that false would leave the Tools page for a moment on the way to a list tab whose own
    /// press then leaves it again - two moves for one click. The list tab's arrival does the leaving.
    /// </summary>
    public bool ToolsTabOn
    {
        get => _page == Page.Tools;

        set
        {
            if (value)
            {
                ShowingTools = true;
            }

            Raise(nameof(ToolsTabOn));
        }
    }

    /// <summary>
    /// Escape's step on the Tools page, and Ctrl+F's first move there: back to the list - true when the page
    /// was up. MainViewModel.PutAwayAView holds it among the other steps that put a page away.
    /// </summary>
    internal bool LeaveThePage()
    {
        if (_page == Page.List)
        {
            return false;
        }

        Show(Page.List);

        return true;
    }

    /// <summary>
    /// Escape's step on a page of the bar: the answer of a tool first, which gives the tools back, then the page
    /// itself - true when either went. An answer under a page nobody is on stays for when they come back.
    /// </summary>
    internal bool StepBack() => (ShowingTools && Tools.MemoryIntegrity.PutAway()) || LeaveThePage();

    /// <summary>The choices over the table a tool shows on this page, or nothing when none does.</summary>
    internal IRowChoices? Choices => ShowingTools ? Tools.MemoryIntegrity.Shown?.Filter : null;

    /// <summary>What F5 asks of the page: a tool's answer worked out again, when that is what somebody is looking at.</summary>
    internal Task Fresh() => ShowingTools ? Tools.MemoryIntegrity.Again() : Task.CompletedTask;

    /// <summary>
    /// Asks the Tools page's cards again whether they can be pressed - after a reading starts, ends or fails -
    /// and only while the page is up, because the page asks them itself when it comes.
    /// </summary>
    internal void Rethink()
    {
        if (_page == Page.Tools)
        {
            Tools.Rethink();
        }
    }

    /// <summary>
    /// What pressing a list tab does since the tabs stopped hiding (T-e): that list, with the Tools page, the
    /// overview and any view of the audit put away. A press on a tab that is already marked is the only way
    /// to ask for that from a view of the audit, so the bar hears it (ScopeBar.PositionPressed).
    /// </summary>
    private void ShowTheList(EntryScope scope)
    {
        Show(Page.List);
        _clearTheMiddle();
        _scope(scope);
    }
}
