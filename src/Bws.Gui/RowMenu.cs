using System.Windows;
using System.Windows.Controls;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// One item of the menu on a row: what it is called, which key does the same thing, and what it
/// does.
///
/// <b>Public because the menu item binds to it</b>, like <see cref="DetailLine"/> and for the same
/// reason - a binding cannot see a property on an internal type from outside this assembly, and
/// finding that out costs a menu of blank lines with nothing in the build to say so. The
/// constructor is internal: only the window composes these.
///
/// <b>The key is a translation key of its own rather than a literal "Enter"</b>, because it is a
/// word a person reads - and rule 1 of the GUI rules in the project notes allows no string written
/// into a view. It travels as text rather than as a KeyGesture on purpose: the press itself is
/// decided in <see cref="Shortcuts"/>, and a gesture declared here as well would be the same key
/// written in two places, free to disagree.
/// </summary>
public sealed class RowMenuEntry
{
    private readonly string _gestureKey;

    // A LABEL WITH A VALUE IN IT (the help menu's version number) had a second parameter here for
    // one day, 2026-09-24, and went with the version item.
    internal RowMenuEntry(string labelKey, string? gestureKey, Func<Task> act)
    {
        LabelKey = labelKey;
        _gestureKey = gestureKey ?? string.Empty;
        Act = act;
    }

    /// <summary>The key of its label, which is how a test tells the items apart without reading words.</summary>
    internal string LabelKey { get; }

    /// <summary>What the item says, in the language of whoever is reading it.</summary>
    public string Label => Texts.Of(LabelKey);

    /// <summary>The key that does the same thing, written beside the label - or nothing.</summary>
    public string Gesture => _gestureKey.Length == 0 ? string.Empty : Texts.Of(_gestureKey);

    /// <summary>What pressing it does. Already finished for the items that do their work on the spot.</summary>
    internal Func<Task> Act { get; }

    /// <summary>
    /// An item that holds the four startup settings under it rather than doing anything itself -
    /// UX-GUI-018, 2026-09-24. The menu on a row had five of the action bar's six verbs, and the
    /// missing one is the one that asks WHICH setting before it can open a plan, so on a row it is
    /// a submenu, as the bar's is a menu under its button.
    ///
    /// <b>A constructor rather than a named factory, and TextKeyGuards is what decided that</b> -
    /// it counts a key as used where it follows <c>new RowMenuEntry(</c>, and the factory this was
    /// first written as left the key looking unused. The lesson package 6 paid for with the links
    /// file, met again the next evening.
    /// </summary>
    internal RowMenuEntry(string labelKey, Func<StartSetting, Task> chosen)
        : this(labelKey, null, () => Task.CompletedTask) => Settings = chosen;

    /// <summary>
    /// An item that holds other items under it - "Force", since 2026-12-23. A constructor for the reason the one
    /// above is.
    /// </summary>
    internal RowMenuEntry(string labelKey, IReadOnlyList<RowMenuEntry> under)
        : this(labelKey, null, () => Task.CompletedTask) => Under = under;

    /// <summary>The items under this one, or none for an item that does its own work.</summary>
    internal IReadOnlyList<RowMenuEntry> Under { get; } = [];

    /// <summary>
    /// Whether the item belongs in the menu over these entries, asked every time the menu opens
    /// (<see cref="RowMenu.Fit"/>). Over anything picked, unless the item says otherwise.
    /// </summary>
    internal Func<Selection, bool> Fits { get; init; } = static picked => picked.Count > 0;

    /// <summary>
    /// What choosing one of the four startup settings under this item does - or nothing, for every
    /// item that does its work itself.
    /// </summary>
    internal Func<StartSetting, Task>? Settings { get; }
}

/// <summary>
/// The menu on a row, built from a list rather than written out.
///
/// <b>IT LEFT MainWindow.xaml ON 2026-09-15, AND THE REASON WAS A CEILING RATHER THAN A PRINCIPLE -
/// though the principle was already written.</b> The markup stood at the size ratchet's 376 lines
/// with three files on it, and "Show details" needed two more. GUI rule 8 in the project notes had
/// said since before that day that repeated things are rendered from a collection - "a set of
/// buttons, fields or tabs differing only by value is a list of data rendered in a loop, already at
/// three" - and the heading menu had been built this way since 2026-09-05. This is the same shape:
/// the items are data, the loop below draws them, and a ninth item is one line in a list.
///
/// <b>Groups rather than a flat list with separator markers</b>, because the separator is what a
/// group IS on screen, and a marker object in the list would be a thing that is not an item
/// pretending to be one - every loop over the entries would have to know to skip it.
///
/// <b>Items added to the menu one by one rather than handed over as ItemsSource</b>, which is the
/// heading menu's arrangement and the one the guards can see: <c>Items.OfType&lt;MenuItem&gt;()</c>
/// answers with the real items whether or not the menu has ever opened, where containers generated
/// from an ItemsSource exist only after a layout that a window nobody has shown never runs -
/// `docs/10` trap 19.
///
/// <b>The handlers are wired here in code rather than in a style</b>, for the reason the heading
/// menu gives: a resource dictionary with no code behind has nowhere to put an EventSetter's
/// handler.
/// </summary>
internal static class RowMenu
{
    /// <summary>
    /// What the menu offers, in the order it is offered: the details, what moves the service, what sets it, and
    /// the two copies.
    ///
    /// <b>ONLY WHAT FITS IS SHOWN, since 2026-12-23</b> - UX-GUI-022, the owner's decision D2. The menu had 14 items
    /// over any row, among them Start over a running service and every verb over a driver, eleven of them in one
    /// unbroken block. Windows says the same about a menu on a thing: leave out what cannot be done, where a bar
    /// keeps its buttons in place and greys them. The most any state shows is held by ActionBudgetGuards at 11, and
    /// raising it is the owner's decision.
    ///
    /// <b>"Show details" first, because it is the item the default gesture stands for.</b> Windows
    /// puts the action a double click performs at the top of a list's menu, and this menu's double
    /// click and Enter both open the panel - so the item that names them is where a person looks
    /// for it first.
    ///
    /// <b>The verbs open a plan and nothing else, and say it the way the action bar does</b> - UX-GUI-018, the
    /// owner's decision of 2026-09-24: three dots, the mark Windows uses for "this asks before it acts", from the
    /// same keys as the bar. The order is the bar's too.
    /// </summary>
    internal static IReadOnlyList<IReadOnlyList<RowMenuEntry>> GroupsFor(MainWindow window) =>
    [
        [
            new RowMenuEntry("gui.menu.details", "gui.menu.details.gesture", () =>
                Task.FromResult(window.OpenDetailsOfPointed()))
        ],
        [
            new RowMenuEntry("gui.action.start", null, () => window.Plans.Preview(ActionKind.Start)) { Fits = For(ActionKind.Start) },
            new RowMenuEntry("gui.action.stop", null, () => window.Plans.Preview(ActionKind.Stop)) { Fits = For(ActionKind.Stop) },
            new RowMenuEntry("gui.action.restart", null, () => window.Plans.Preview(ActionKind.Restart)) { Fits = For(ActionKind.Restart) },
            new RowMenuEntry("gui.action.pause", null, () => window.Plans.Preview(ActionKind.Pause)) { Fits = For(ActionKind.Pause) },
            new RowMenuEntry("gui.action.resume", null, () => window.Plans.Preview(ActionKind.Resume)) { Fits = For(ActionKind.Resume) },

            // THE TWO VERBS THAT CAN END A PROCESS, one step further away since 2026-12-23. Both are for a
            // service that ignored the ordinary ones, and they stood one missed press from Restart.
            new RowMenuEntry("gui.menu.force",
            [
                new RowMenuEntry("gui.action.forceStop", null, () => window.Plans.Preview(ActionKind.ForceStop)),
                new RowMenuEntry("gui.action.forceRestart", null, () => window.Plans.Preview(ActionKind.ForceRestart))
            ]) { Fits = For(ActionKind.ForceStop) }
        ],
        [
            // The same four settings as the bar's menu, put there by the same method (StartSettingChoice).
            new RowMenuEntry("gui.menu.startType", setting =>
                window.Plans.Preview(ActionKind.SetStartType, setting)) { Fits = For(ActionKind.SetStartType) },

            new RowMenuEntry("gui.action.recovery", null, () => Task.FromResult(window.Plans.AskForm(ActionKind.SetRecovery))) { Fits = For(ActionKind.SetRecovery) },
            new RowMenuEntry("gui.action.account", null, () => Task.FromResult(window.Plans.AskForm(ActionKind.SetAccount))) { Fits = For(ActionKind.SetAccount) },

            // Over a driver too: writing something down about it changes nothing on the machine. Through the bar's
            // own event, so every door to the form arrives at NotesDoors the same way.
            new RowMenuEntry("gui.action.notes", null, () =>
            {
                window.Actions.AskNotes();

                return Task.FromResult(true);
            }) { Fits = static picked => picked.Count == 1 }
        ],
        [
            // TWO COPIES SINCE 2026-09-24, not four - owner's decision. The display name and the description are
            // in "Copy everything" below, and the name stays on its own because a script takes it alone.
            new RowMenuEntry("gui.menu.copyName", null, () => Task.FromResult(window.Copy(Copying.Name))),

            // THE WHOLE ENTRY, AND IT IS WHAT Ctrl+C DOES TOO - owner's request, 2026-08-13.
            // Everything the catalogue knows rather than the columns that happen to be on, because
            // somebody copying an entry into a ticket wants what there is to know, and the columns
            // that are off by default are exactly the ones too long to have kept on screen.
            //
            // AND ITS KEY IS WRITTEN BESIDE IT SINCE 2026-09-24 - UX-GUI-010 found Ctrl+C named in no
            // text of the window. The press is still decided in Shortcuts.cs, this is only its name.
            new RowMenuEntry("gui.menu.copyAll", "gui.menu.copyAll.gesture", () => Task.FromResult(window.Copy(Copying.Everything)))
        ]
    ];

    private static Func<Selection, bool> For(ActionKind kind) => picked => picked.Fits(kind);

    /// <summary>
    /// Leaves in the menu what fits these entries as they are now, and answers whether anything does.
    ///
    /// <b>The items stay in the menu and only their visibility moves</b>, so nothing is built while somebody waits
    /// for a menu to open, and an item found by a guard or a probe is the same item every time.
    ///
    /// <b>A rule stands only between two groups that both show something</b> - a stopped service has one verb and
    /// a driver none, and a menu with two lines in a row reads as something that failed to appear.
    /// </summary>
    internal static bool Fit(ContextMenu menu, Selection picked)
    {
        ArgumentNullException.ThrowIfNull(menu);

        var any = false;
        FrameworkElement? owed = null;

        foreach (var item in menu.Items.OfType<FrameworkElement>())
        {
            var fits = item is MenuItem { DataContext: RowMenuEntry entry } && entry.Fits(picked);

            item.Visibility = fits ? Visibility.Visible : Visibility.Collapsed;

            if (item is Separator)
            {
                owed = any ? item : null;
            }
            else if (fits)
            {
                any = true;
                owed?.Visibility = Visibility.Visible;
                owed = null;
            }
        }

        return any;
    }

    /// <summary>
    /// The menu itself: one item per entry, a rule between groups, each item wearing the style
    /// handed in and carrying its entry as its data context so the style can read the words.
    /// </summary>
    internal static ContextMenu Build(IReadOnlyList<IReadOnlyList<RowMenuEntry>> groups, Style item)
    {
        ArgumentNullException.ThrowIfNull(groups);

        var menu = new ContextMenu();

        foreach (var group in groups)
        {
            // Between groups only. A rule at the top of a menu is a line that means nothing,
            // which is what the heading menu says about its own.
            if (menu.Items.Count > 0)
            {
                menu.Items.Add(new Separator());
            }

            foreach (var entry in group)
            {
                menu.Items.Add(Made(entry, item));
            }
        }

        return menu;
    }

    /// <summary>
    /// One item, carrying its entry as its data context - an action, or a header holding the four
    /// startup settings or the items under it.
    ///
    /// <b>Its own method since 2026-09-24</b>, when the header arrived and put a third level of
    /// nesting into the loop above - the depth ratchet asked, and the seam is real: the loop is
    /// about the shape of the menu, this is about one item.
    /// </summary>
    private static MenuItem Made(RowMenuEntry entry, Style item)
    {
        var made = new MenuItem { DataContext = entry, Style = item };

        if (entry.Settings is { } chosen)
        {
            // A HEADER AND NOT AN ACTION, SO IT GETS NO Click - and that is WPF rather than
            // tidiness: Click bubbles, so the click on a setting under this item reaches this item
            // too, and a handler here would run beside the setting's own.
            StartSettingChoice.Offer(made, item, chosen);
        }
        else if (entry.Under.Count > 0)
        {
            foreach (var under in entry.Under)
            {
                made.Items.Add(Made(under, item));
            }
        }
        else
        {
            // The result is not read: what an item did is on the screen or on the clipboard, and a
            // menu item has nowhere to say that it did nothing. The window says it through its own
            // status line, as it does for a key press.
            made.Click += async (_, _) => await entry.Act().ConfigureAwait(true);
        }

        return made;
    }
}
