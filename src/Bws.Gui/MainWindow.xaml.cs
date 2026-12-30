using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The window itself, which does as little as a window can.
///
/// Everything it shows is decided by <see cref="MainViewModel"/>, so what the list will
/// contain can be checked without opening one. What is left here is what only a window knows:
/// when it is on screen, when somebody is pointing at the list, and what a key press means.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _model;

    /// <summary>
    /// Which columns the list is showing - `A8`, and a view model of its own.
    ///
    /// <b>Not hung off <see cref="MainViewModel"/>, and the reasoning is at
    /// <see cref="ColumnBar"/>.</b> The short of it: that class is about what the list CONTAINS,
    /// and this is about what the rows are shown through. The window is the only thing that needs
    /// both, so the window is where they meet.
    /// </summary>
    private readonly ColumnBar _columns = new();

    /// <summary>When the machine is asked what moved, and when it is left alone.</summary>
    private readonly MachineWatch _watch;

    /// <summary>
    /// The button that opens the list of columns, which belongs to the row of filters.
    ///
    /// <b>A field again since 2026-08-13, and losing this line was what the theme cost.</b> While
    /// the filters row was a style carrying a template, this button had to be found by name at
    /// construction and refused with an exception when the part was missing - because a theme file
    /// has no code-behind class. Backlog 185 chose the UserControl instead, so the button is a
    /// field on the control that owns it and this is one line of forwarding.
    /// </summary>
    internal Button ColumnsButton => Filters.Picker;

    /// <summary>
    /// The button offering the rights this session does not have, which belongs to the status row.
    ///
    /// <b>One line of forwarding since 2026-08-25, when that row moved into its own file</b> - the
    /// same shape as the line above it, and for the same reason: the tests that check whether this
    /// button is on screen and what it says are about the WINDOW rather than about a row, and a name
    /// that moved would make them look like tests of a control they were never about.
    /// </summary>
    internal Button ElevateButton => Status.Elevate;

    /// <summary>Every way a plan gets onto the sheet - the menu, the bar, an offer, a card and a form ask here.</summary>
    internal PlanDoors Plans { get; }

    /// <summary>The way a plan of an AI assistant gets onto the sheet - ProposalDoor.cs.</summary>
    internal ProposalDoor Proposals { get; }

    public MainWindow()
        : this(new PreferencesFile())
    {
    }

    /// <summary>
    /// A window that keeps its layout somewhere else, which is how anything but a person gets one.
    ///
    /// A seam, because every test and every probe here builds this window: without it they would
    /// all read and then overwrite the layout of whoever is logged in. <see cref="KeptColumns"/>
    /// carries the rest of that argument.
    /// </summary>
    internal MainWindow(PreferencesFile preferences)
        : this(preferences, new MainViewModel())
    {
    }

    /// <summary>
    /// A window looking at a machine somebody else chose. The second seam, and the same argument.
    ///
    /// <b>Added 2026-08-18 because a test that replaces DataContext afterwards is a test about
    /// itself.</b> This window kept its model in a field AND as its DataContext, so a test handing it
    /// a different one moved the bindings and left every handler talking to the first - a plan shown
    /// on one model while the panel watched another, with nothing in the build to say so. The panel
    /// stayed empty and read exactly like a feature that had not been wired up.
    ///
    /// One object, two readers, and no way for them to disagree. The public constructor still builds
    /// its own, so nothing about running the program changed.
    /// </summary>
    internal MainWindow(PreferencesFile preferences, MainViewModel model)
    {
        _model = model;
        _run = new RunKeeper(model, reported: () => PlanPanel?.TakeTheKeyboard());

        InitializeComponent();

        DataContext = _model;

        // BEFORE ANYTHING THAT OPENS A SHEET IS WIRED. The rows are read from the grid at the moment somebody
        // asks, so nothing has to be picked yet.
        Plans = new PlanDoors(_model, PickedRows, PlanPanel.TakeTheKeyboard);
        Proposals = new ProposalDoor(_model, Plans, preferences.Assistants);
        _handing = new HandingOver(_model, Plans, Proposals, WhatIsHeld());

        Arrange(preferences);

        HandTheColumnsOver();

        // The filter chips open folded or not, the way this profile left them - MainWindow.Filters.cs.
        KeepTheFiltersAsLeft();

        // WHAT THIS MACHINE LOOKS LIKE BEFORE ANYBODY ASKS IT ANYTHING - `G`. Its own method for the
        // reason Arrange has one: an analyser asked, and the seam is a subject rather than a line
        // count. MainWindow.Overview.cs.
        IntroduceTheOverview();

        // THE WAY OUT OF A SESSION WITHOUT RIGHTS, wired here rather than in the row that holds it -
        // 2026-08-25, when the status row moved into its own file. Pressing it starts a second copy
        // of this program, and Elevation.cs is one of the two files allowed to name a process at
        // all, held by a guard that reads the sources. A handler over there would be another file
        // reaching for that, reporting its failure through a model that row deliberately does not
        // hold.
        Status.Elevate.Click += RestartAsAdministrator;

        // The same way out on the plan sheet, beside the sentence that names it - the one at the
        // foot of the window is under the sheet's dimming while a plan is open. UX-GUI-004 (a).
        PlanPanel.Footer.Elevate.Click += RestartAsAdministrator;

        // And said before any plan, on the buttons that would open one - UX-GUI-004 (b). Once, from
        // the session's rights, which cannot change while the window is open.
        Actions.NeedsRights = _model.Says.NotElevated;

        // THE DONATE BUTTON, 2026-09-23, wired here for the reason the line above gives: pressing
        // it hands an address to the shell, which only ExternalLinks.cs may do, and a failure is a
        // sentence for the model this window holds and the row does not. An async lambda, the shape
        // the bar below uses, because the press waits for the shell off this thread. Through the
        // OpenPage the help menu's two pages take since 2026-10-14 (backlog 568), which a test can follow.
        Scope.Donate.Click += async (_, _) => await OpenPage(ExternalLinks.Destination.Support).ConfigureAwait(true);

        // AND HELP BESIDE IT, 2026-09-24 - UX-GUI-014. MainWindow.Help.cs.
        IntroduceTheHelp();

        // SNAPSHOTS, 2026-10-14 - taking one and comparing one with this machine, and since 2026-10-15
        // two files, the export and the form with a note (W2). SnapshotDoors.cs.
        SnapshotDoors.Open(this, Actions, new SnapshotDoors.Views(Comparison, TakeForm), _model);

        // AND THE CHANGE HISTORY, 2026-10-20 (J2) - from the same menu, into the same middle, the same way.
        HistoryDoors.Open(this, Actions, ChangeHistory, _model);

        // AND THE TAGS AND NOTE OF ONE ENTRY, 2026-12-02 (backlog 556) - from "More" and the row's menu, into the
        // same middle. Handed the window's own way of reading the picked rows, so NotesDoors asks no method of a type
        // that stands on its ceiling of methods, and the status row's way to rights for the form's own button.
        NotesDoors.Open(Actions, NotesPage, _model, (PickedRows, RestartAsAdministrator));

        // AND THE CHECK OF WHAT THE LIST SHOWS, 2026-12-22 (backlog 669) - from "Audit", into the same middle.
        CheckDoors.Open(Actions, CheckPage, _model, (Search, Put));

        // THE TOOLS TAB - what a card opens, and the page with the driver check. ToolDoors.cs.
        ToolDoors.Open(this, Toolbox, _model, Plans);

        // THE BAR OVER THE LIST, 2026-08-25. It asks and the window answers, which is the same
        // arrangement the plan panel uses for its own two buttons - a part of the window that
        // reaches into the model would be a second road to everything the model owns.
        Actions.PreviewRequest += async (_, asked) => await Plans.Preview(asked.Kind).ConfigureAwait(true);
        Actions.RefreshRequest += async (_, _) => await Refreshing().ConfigureAwait(true);
        Actions.ExportRequest += (_, _) => ExportWhatIsShown();

        Actions.StartTypeRequest += async (_, asked) =>
            await Plans.Preview(ActionKind.SetStartType, asked.Setting).ConfigureAwait(true);
        Actions.FormRequest += (_, asked) => Plans.AskForm(asked.Kind);

        // TOLD WHEN A PERSON CHANGES THE SELECTION AND WHEN THE ROWS WERE WORKED OUT AGAIN, rather than binding to
        // either. A binding into a list that reconciles itself once a second is another party in the middle of
        // `A10`, and SelectedItem bound two way is what broke the window journey on 2026-08-18. The second half
        // since 2026-12-23: a button answers to what the picked rows stand for, and that moves by itself.
        Action tellTheBar = () => Actions.Picked(Selection.Of(PickedRows()));

        Entries.SelectionChanged += (_, _) => tellTheBar();
        _model.RowsReworked += (_, _) => tellTheBar();

        // THE MENU ON A ROW, from a list rather than from the markup since 2026-09-15 - the
        // markup was on the size ratchet's ceiling. RowMenu says what is on it and why in that
        // order. The style is the theme's, like every other menu item this window builds in code.
        Entries.ContextMenu = RowMenu.Build(RowMenu.GroupsFor(this), (Style)FindResource("RowMenuItem"));

        // THE EXAMPLES MENU AND ITS BUTTON WENT ON 2026-08-13, owner's decision, and there is
        // nothing to wire in their place: the questions are in the search box's tooltip now, cut
        // to the list on screen and composed as one string in QueryExamples.cs. A tooltip bound on the box needs no handler,
        // no ItemsSource handed over and no Popup to reason about.

        _watch = new MachineWatch(this, _model);

        // ScrollChanged rather than the wheel - MainWindow.Scrolling.cs.
        HoldWhileScrolling();

        // Wired here rather than in the markup, and the reason CHANGED when the field moved out.
        // It used to be the markup ceiling - MainWindow.xaml stood exactly on it, so editing an
        // attribute cost nothing and adding one cost a seam. The seam has since been taken and the
        // ceiling is no longer the argument. What remains is the better one: this handler exists to
        // keep a once-a-second reading of the machine off somebody's keystrokes, which is a fact
        // about the WINDOW, and SearchRow knows nothing about readings. The whole argument,
        // including the bug the first version of this shipped, is at MachineWatch.
        Search.Box.TextChanged += (_, _) => _watch.Typed();

        // The list under the same box, wired from here for the same reason - the keys it answers
        // to are decided beside every other shortcut of this window. MainWindow.Suggesting.cs.
        Typing.Watch();

        // After the window is up, not before. Reading the manager takes 107-113 ms over 797
        // entries on sixteen processors (2026-09-28) and longer on fewer, and doing it in the
        // constructor means the window appears already
        // late - the specification asks for a useful list inside a second, and part of that
        // second is spent showing that something is happening.
        Loaded += async (_, _) => await FirstLook().ConfigureAwait(true);

        ListenToThePlanSheet();

        Closed += (_, _) => Proposals.LetGo();
    }

    /// <summary>
    /// The four things the plan sheet asks this window for.
    ///
    /// <b>A method of its own since 2026-09-07, and the length limit is what asked - MA0051, which
    /// is the size ratchet arriving as a compiler error rather than as a test.</b> The fourth event
    /// took this constructor to 125 lines against 120, and the seam it points at is a real one:
    /// everything above is what the window is MADE of, and these four are what one part of it asks
    /// the window to do on somebody's behalf.
    ///
    /// <b>Wired in one place rather than beside each thing it reaches.</b> Each of the four ends
    /// somewhere different - a run, a token, the clipboard, a new plan - and they are together here
    /// because what they have in common is the panel, not the destination.
    /// </summary>
    private void ListenToThePlanSheet()
    {
        // THE ONLY PLACE IN THIS WINDOW THAT LEADS TO A MACHINE CHANGING. An async lambda on an
        // event, which is the shape the constructor already uses twice - so the run is awaited by
        // something rather than started and dropped.
        PlanPanel.CarryOutRequest += async (_, _) => await CarryOut().ConfigureAwait(true);

        // The two levels of stopping, both answered by the run itself - RunKeeper.
        PlanPanel.InterruptRequest += (_, _) => _run.AskToStop();
        PlanPanel.AbandonRequest += (_, _) => _run.LeaveTheRestUndone();

        // The clipboard rather than the panel, for the reason beside CopyRequest over there: only
        // the window can say a copy was refused, because only the window owns the status line.
        PlanPanel.CopyRequest += (_, asked) => asked.Copied = Put(asked.Command);
        Preferences.Assistants.CopyRequest += (_, asked) => asked.Copied = Put(asked.Command);

        // THE WAY OUT FROM UNDER A FAILURE, AND IT OPENS A PLAN RATHER THAN CARRYING ONE OUT. The
        // same shape as the first - an async lambda awaiting the work - because working a plan out
        // asks the manager and that moved off this thread on 2026-09-03.
        PlanPanel.ForceRequest += async (_, asked) =>
        {
            // Most failures offer nothing, and the template draws no button for them - so a press here
            // without an offer is not something a person can make. Asked rather than assumed anyway.
            if (asked.Failure.Offer is { } offer)
            {
                await Plans.OpenFresh(offer).ConfigureAwait(true);
            }
        };

        // THE OFFERS UNDER A SENTENCE OF THE PLAN - "keeps running" (spec C4, the owner's variant O1
        // of 2026-09-24) and dependants in the way (W-4, 2026-09-30). The same question asked again
        // with one word changed, so the sheet that answers is this one rather than a second sheet
        // somebody has to remember to open.
        PlanPanel.OfferRequest += async (_, asked) => await Plans.TakeTheOffer(asked.Offer).ConfigureAwait(true);
    }

    /// <summary>
    /// Hands the bar above this window over to <see cref="TitleBar"/>, once there is a handle.
    ///
    /// Here rather than in the constructor because the attribute is set against a window HANDLE,
    /// and a WPF window has none until its source is initialised - the same call one step earlier
    /// fails in the quietest way there is, by succeeding.
    /// </summary>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        TitleBar.Darken(this);
    }

    /// <summary>Starts this program again with administrator rights, and closes this one - <see cref="HandingOver.Replaced"/>.</summary>
    private void RestartAsAdministrator(object sender, RoutedEventArgs e)
    {
        if (_handing.Replaced(_kept, new GridColumns(Entries)))
        {
            Close();
        }
    }

    /// <summary>
    /// Somebody is using the list, so it stops rearranging itself underneath them.
    ///
    /// The mouse being over it counts, not just the keyboard focus: reaching for a row is
    /// exactly the moment when a row appearing above it would move the target.
    /// </summary>
    private void ListEngaged(object sender, RoutedEventArgs e) => _model.Interacting = true;

    private void ListReleased(object sender, RoutedEventArgs e) =>
        _model.Interacting = Entries.IsMouseOver || Entries.IsKeyboardFocusWithin;
}
