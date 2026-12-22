using System.Windows;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The window's half of the machine overview: which control has the middle of the window, and the
/// one fact about a profile that decides whether the screen opens at all - `G`.
///
/// <b>A partial rather than a class of its own, and the boundary is where the state stops.</b>
/// Which numbers there are is <see cref="ViewModels.Overview"/>, whether the screen is showing is
/// <see cref="OverviewScreen.Showing"/>, and whether this profile has seen it is
/// <see cref="KeptColumns.OverviewSeen"/> - three classes that know nothing about each other. What
/// is here is the introduction of the parties, which needs a grid, a bar, a model and a file at
/// once, and is therefore exactly what a window is for. The same argument
/// <see cref="Arrange"/> makes one file over.
///
/// <b>Its own file because an analyser asked</b> - the constructor went past 120 lines with the
/// wiring in it, which is the second time that has happened and the second time it pointed at a
/// real subject. The first was the columns, on 2026-08-19.
/// </summary>
public partial class MainWindow
{
    /// <summary>
    /// Wires the overview to the window and decides whether it opens on it.
    ///
    /// <b>SHOWN WHEN THIS PROFILE HAS NEVER PUT IT AWAY, which is a fact about a file.</b> `G` says
    /// "przy starcie bez zapisanej konfiguracji" and the obvious reading of that - no preferences
    /// file at all - is a signal eleven probes in tools/ already own for a different purpose:
    /// <c>tools/gui-probe/preferences.ps1</c> moves that file aside on every run so a probe measures
    /// the theme rather than somebody's arrangement. Overloading its absence with "and has never
    /// seen this tool" would open every one of them on this screen instead of the list they exist to
    /// measure. Schema 4 separates the two facts - owner's decision, 2026-08-25, and
    /// <see cref="ColumnLayouts.OverviewSeen"/> carries the argument in full.
    ///
    /// <b>The order of the last two lines is load-bearing.</b> Setting the state raises nothing when
    /// the profile HAS seen it - the value is already false - so a window that relied on the change
    /// alone would open with the overview's collapsed markup and a grid nobody had told to be
    /// visible. Arranging once unconditionally is what makes both paths end in a drawn window.
    /// </summary>
    private void IntroduceTheOverview()
    {
        Action arrange = () =>
        {
            ArrangeTheMiddle();
            ArrangeTheChrome();

            // The list is back, so the keyboard goes where somebody searching it types -
            // quietly and after layout, GiveTheBoxTheKeyboard says why. It does nothing while the
            // overview is what is showing.
            GiveTheBoxTheKeyboard();
        };

        // ONE PLACE OWNS THE CELL THE VIEWS COMPETE FOR, so they are all arranged by the same lines: a view
        // comes or goes (Middle), or a page of the bar takes the window (Tabs).
        _model.Middle.PropertyChanged += (_, _) => arrange();

        _model.Tabs.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName is nameof(Tabs.ShowingTools) or nameof(Tabs.ShowingSettings))
            {
                arrange();
            }
        };

        // THE OVERVIEW IS SEEN THE MOMENT IT GOES, BY WHATEVER ROAD, since 2026-10-20. Its own two
        // buttons say so through Finished below, and a view or a page that arrives over it puts it away as
        // well (T-e). Written once: KeepTheProfile writes nothing when the fact is already written.
        _model.OverviewScreen.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(OverviewScreen.Showing) && !_model.OverviewScreen.Showing)
            {
                _kept?.TheOverviewWasSeen(_model.Says);
            }
        };

        // WRITTEN THE MOMENT IT IS PUT AWAY rather than when the window closes, which is the case
        // this exists for: a first run ended by a machine going down would otherwise show the screen
        // again to somebody who had already read it. KeptColumns carries the rest of that argument.
        Overview.Finished += (_, _) => _kept?.TheOverviewWasSeen(_model.Says);

        // AND THE WAY BACK TO IT, which `G` does not ask for and which the screen needs - the
        // argument is beside the button, in ActionBar.xaml. It asks and the window answers, the
        // same arrangement every other button on that bar uses.
        Actions.OverviewRequest += (_, _) => _model.OverviewScreen.Showing = true;

        _model.OverviewScreen.Showing = _kept is { OverviewSeen: false };

        ArrangeTheMiddle();
        ArrangeTheChrome();
    }

    /// <summary>
    /// Puts the one view that has the middle of the window on screen, or the list when none has it.
    ///
    /// <b>And the empty state, which is the one that is easy to forget.</b>
    /// It sits OVER the grid rather than instead of it, so collapsing the grid alone would leave a
    /// sentence about a list nobody can see floating across the overview - and on a first run the
    /// sentence it would be saying is "reading the service control manager".
    ///
    /// <b>Arranged by the window rather than by any of the views</b>, because none of them has any business
    /// knowing the others exist. Which of them it is, is <see cref="Middle"/>'s answer and not worked out here.
    /// </summary>
    private void ArrangeTheMiddle()
    {
        var stands = _model.Middle.Stands;
        var elsewhere = !_model.ListOnScreen;

        foreach (var (control, up) in new (UIElement Control, bool Up)[]
        {
            (Toolbox, _model.Tabs.ShowingTools),
            (Preferences, _model.Tabs.ShowingSettings),
            (Overview, stands == MiddleView.Overview),
            (Comparison, stands == MiddleView.Comparison),
            (TakeForm, stands == MiddleView.SnapshotForm),
            (ChangeHistory, stands == MiddleView.History),
            (NotesPage, stands == MiddleView.Notes),
            (CheckPage, stands == MiddleView.Check),
            (Entries, !elsewhere)
        })
        {
            control.Visibility = up ? Visibility.Visible : Visibility.Collapsed;
        }

        // THE EMPTY STATE IS PUT BACK BY CLEARING RATHER THAN BY SETTING, AND THE DIFFERENCE IS A
        // FAULT THIS METHOD SHIPPED FOR ONE BUILD. That control decides its own visibility from a
        // style trigger - it is on screen only while there is a sentence to say - and a local value
        // beats a style setter in WPF's precedence. So writing Visible here did not "put it back",
        // it took the decision away, and the panel then sat over a list full of rows saying nothing.
        //
        // Clearing hands the property back to the style, which is the only thing that knows whether
        // there is anything to say. Setting Collapsed is still a local value and that is correct:
        // while the overview has the middle of the window, nothing about a list is worth saying.
        if (elsewhere)
        {
            ListEmptyState.Visibility = Visibility.Collapsed;

            // AND THE PANEL ABOUT ONE ROW GOES AWAY WITH THE LIST - fixed 2026-09-24, found by
            // reading the code: the overview spans both columns and the panel is declared after it
            // in MainWindow.xaml, so an open panel was drawn over the overview. Closed rather than
            // hidden, the way opening the plan sheet closes it - Enter on the row brings it back.
            _model.Chosen.Hide();
        }
        else
        {
            ListEmptyState.ClearValue(VisibilityProperty);
        }
    }

    /// <summary>
    /// Takes the list's own controls off the screen while the list is not on it - backlog 263.
    ///
    /// <b>Four rows that all act on a list that is not there.</b> The scope switch, the search box
    /// and its count, four rows of filter chips, and an action bar whose four verbs are greyed
    /// because there is nothing to pick. The screen under them opens with "This machine, before you
    /// ask it anything" and every one of them is a way of asking.
    ///
    /// <b>Its own method rather than a few lines inside <see cref="ArrangeTheMiddle"/>, because
    /// that name would stop being true.</b> That one owns the cell three controls compete for, this
    /// one owns everything outside it, and a method whose name covers half of what it does is the
    /// kind of prose this project has no guard for.
    ///
    /// <b>SET RATHER THAN CLEARED, and that is the opposite of what the empty state needs one
    /// method up.</b> None of these four decides its own visibility - measured 2026-09-01, the two
    /// Visibility setters in SearchRow and FilterRow are on CHILDREN, the placeholder hint and the
    /// chip list behind its toggle. So there is no style to hand the decision back to, and a local
    /// value is the only value there is.
    ///
    /// <b>The rows are Height="Auto", so a collapsed control gives its row back rather than leaving
    /// a gap.</b> That is what makes this four bindings rather than a layout.
    ///
    /// <b>THE STATUS ROW IS NOT HERE AND MUST NOT BE.</b> It carries the sentence about running
    /// without administrator rights, which backlog 16 put first because it is a fact about the
    /// whole list - and before anybody has asked for anything is exactly when it matters most.
    ///
    /// <b>NOR IS THE BAR OF TABS, SINCE 2026-10-20 - owner's decision T-e.</b> It went with the other three
    /// from 2026-09-01, and by October it held Help, GitHub and Donate as well, so the first-run screen
    /// had no Help. With the Tools tab in it, hiding it would hide the one thing the tab exists for from
    /// the screen every new person sees first. It stays on every page, and the marked list tab over the
    /// overview or a view of the audit is the way back to the list.
    /// </summary>
    private void ArrangeTheChrome()
    {
        var chrome = _model.ListOnScreen ? Visibility.Visible : Visibility.Collapsed;

        Search.Visibility = chrome;
        Filters.Visibility = chrome;
        Actions.Visibility = chrome;
    }
}
