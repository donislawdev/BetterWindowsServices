using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The bar of things somebody can do to the rows they picked, which does as little as a part of a
/// window can.
///
/// <b>It asks and it does not answer.</b> What a plan would be is worked out in the core, what it
/// says is decided in the view models, and which rows are picked is read from the grid at the
/// moment somebody presses - so what is left here is that a button was pressed and how many rows
/// there were when it was.
///
/// <b>One event carrying which action rather than an event per verb</b>, because the verbs - three buttons and
/// four items under "More" - differ in exactly one thing and the window answers them all the same way. One each
/// would be seven subscriptions in the window that could drift apart.
///
/// <b>The kind travels in an EventArgs of its own rather than as the event's type argument</b>, and
/// an analyser is what decided that: a handler whose second parameter is not an EventArgs is
/// refused across this whole product. The type below is four lines and says what it carries.
/// </summary>
public partial class ActionBar : UserControl
{
    public ActionBar()
    {
        InitializeComponent();

        // The items first: Picked below turns them on and off with the buttons.
        _rest = OfferTheRest();

        // NOTHING IS PICKED WHEN A WINDOW OPENS, so the bar starts in the state it will be in for
        // as long as somebody is reading the list rather than acting on it. Without this line the
        // buttons are live over an empty selection until the first click anywhere.
        Picked(Selection.Nothing);

        OfferTheSettings();
        OfferTheAudit();
    }

    /// <summary>The items under "More", by what each one asks for - the tags and note item is <see cref="Notes"/>.</summary>
    private readonly IReadOnlyDictionary<ActionKind, MenuItem> _rest;

    /// <summary>
    /// Everything under "More", in three groups: moving a service, setting one, and the two verbs that can end a
    /// process - last and behind a rule since 2026-12-23 (UX-GUI-021, the owner's decision D1). Until that day
    /// they were buttons beside Stop.
    ///
    /// <b>A new action for a service goes into this list</b>, not onto the bar - ActionBudgetGuards holds the number of
    /// buttons and ActionBar.xaml says why.
    ///
    /// <b>Real MenuItems added one by one</b>, so a guard and a screen reader meet them before the menu has ever
    /// opened (`docs/10` traps 7 and 19). They keep the automation ids they had as buttons. ShowOnDisabled, because
    /// an item that is off says why - `docs/10` trap 14.
    /// </summary>
    private Dictionary<ActionKind, MenuItem> OfferTheRest()
    {
        var style = (Style)FindResource("RowMenuItem");

        MenuItem Item(string words, string id, Action asked)
        {
            var item = new MenuItem { Header = words, Style = style };

            AutomationProperties.SetAutomationId(item, id);
            ToolTipService.SetShowOnDisabled(item, true);
            item.Click += (_, _) => asked();
            MoreMenu.Items.Add(item);

            return item;
        }

        void Plan(ActionKind kind) => PreviewRequest?.Invoke(this, new PreviewAsked(kind));
        void Form(ActionKind kind) => FormRequest?.Invoke(this, new PreviewAsked(kind));

        var rest = new Dictionary<ActionKind, MenuItem>
        {
            [ActionKind.Pause] = Item(Texts.Of("gui.action.pause"), "actionPause", () => Plan(ActionKind.Pause)),
            [ActionKind.Resume] = Item(Texts.Of("gui.action.resume"), "actionResume", () => Plan(ActionKind.Resume))
        };

        MoreMenu.Items.Add(new Separator());

        rest[ActionKind.SetRecovery] = Item(Texts.Of("gui.action.recovery"), "actionRecovery", () => Form(ActionKind.SetRecovery));
        rest[ActionKind.SetAccount] = Item(Texts.Of("gui.action.account"), "actionAccount", () => Form(ActionKind.SetAccount));

        // It opens no plan, so it is its own event rather than a kind of FormRequest (backlog 556).
        Notes = Item(Texts.Of("gui.action.notes"), "actionNotes", AskNotes);

        MoreMenu.Items.Add(new Separator());

        rest[ActionKind.ForceStop] = Item(Texts.Of("gui.action.forceStop"), "actionForceStop", () => Plan(ActionKind.ForceStop));
        rest[ActionKind.ForceRestart] = Item(Texts.Of("gui.action.forceRestart"), "actionForceRestart", () => Plan(ActionKind.ForceRestart));

        return rest;
    }

    /// <summary>
    /// Asks for the tags and note form over the picked entry - what its item does, what the button on the Drivers
    /// tab does and what the row's menu does, so all of them arrive through one event (NotesDoors).
    /// </summary>
    internal void AskNotes() => NotesRequest?.Invoke(this, EventArgs.Empty);

    /// <summary>Somebody asked for the tags and note form over the picked entry.</summary>
    internal event EventHandler? NotesRequest;

    /// <summary>
    /// The five things under "Audit", one item each, built from a list the way the startup settings
    /// are - GUI rule 8, and the same reason: each item a real MenuItem with its own automation peer,
    /// present before the menu has ever opened (`docs/10` traps 7 and 19). "Compare two snapshots" joined
    /// this list on 2026-10-15 (W2), "Change history" on 2026-10-20 (J2-a) - after the three, because they
    /// are one family and it is another - and "Check this list..." on 2026-12-22 (backlog 669), the one that
    /// asks about what the list shows.
    /// </summary>
    private void OfferTheAudit()
    {
        var style = (Style)FindResource("RowMenuItem");

        (string Words, string Id, Action Asked)[] items =
        [
            (Texts.Of("gui.snapshot.take"), "snapshotTake", () => TakeSnapshotRequest?.Invoke(this, EventArgs.Empty)),
            (Texts.Of("gui.snapshot.compare"), "snapshotCompare", () => CompareRequest?.Invoke(this, EventArgs.Empty)),
            (Texts.Of("gui.snapshot.compareTwo"), "snapshotCompareTwo", () => CompareTwoRequest?.Invoke(this, EventArgs.Empty)),
            (Texts.Of("gui.history.open"), "historyOpen", () => HistoryRequest?.Invoke(this, EventArgs.Empty)),
            (Texts.Of("gui.check.open"), "checkOpen", () => CheckRequest?.Invoke(this, EventArgs.Empty))
        ];

        foreach (var (words, id, asked) in items)
        {
            var item = new MenuItem { Header = words, Style = style };

            AutomationProperties.SetAutomationId(item, id);
            item.Click += (_, _) => asked();

            AuditMenu.Items.Add(item);
        }
    }

    /// <summary>
    /// Whether the machine is being read for a snapshot - the button is off while it is, and says
    /// why on itself, so a second press cannot ask for a second reading of the same thing. The change
    /// history waits that second out with the rest of the menu: one button, one state.
    /// </summary>
    internal void ReadingForASnapshot(bool busy)
    {
        AuditButton.IsEnabled = !busy;
        AuditButton.ToolTip = busy ? Texts.Of("gui.action.audit.busy") : Texts.Of("gui.action.audit.hint");
    }

    /// <summary>Somebody asked for a snapshot of this machine, written to a file.</summary>
    internal event EventHandler? TakeSnapshotRequest;

    /// <summary>Somebody asked to compare a snapshot with this machine.</summary>
    internal event EventHandler? CompareRequest;

    /// <summary>Somebody asked to compare two snapshots with each other.</summary>
    internal event EventHandler? CompareTwoRequest;

    /// <summary>Somebody asked who changed what on this machine.</summary>
    internal event EventHandler? HistoryRequest;

    /// <summary>Somebody asked whether every entry on the list is as it should be.</summary>
    internal event EventHandler? CheckRequest;

    /// <summary>Opens the five items under the button, the way the startup settings open - ButtonMenu says why a left click.</summary>
    private void AuditAsked(object sender, RoutedEventArgs e) => ButtonMenu.OpenUnder(AuditButton);

    /// <summary>
    /// The startup settings under the button, one item per setting, in the order the command line
    /// offers the words.
    ///
    /// <b>A LIST SINCE 2026-09-24, WHEN THE FOURTH ARRIVED - "Automatic (delayed)", backlog 231.</b>
    /// Three items and three handlers were written out in the markup until then, which is GUI rule
    /// 8 of the project notes at its threshold: a set differing only by value is data rendered in a
    /// loop, already at three. The shape is RowMenu's - items added one by one, so a guard reading
    /// <c>Items.OfType&lt;MenuItem&gt;()</c> gets the real items before the menu has ever opened
    /// (`docs/10` trap 19), and each item a real MenuItem with its own automation peer rather than
    /// a container a grouped menu hides (trap 7). The handler is wired here because a style in a
    /// resource dictionary has nowhere to put one.
    ///
    /// <b>The words come from CellFaces.SettingLabel</b>, the one place the cell, this menu, the
    /// step and the button name a setting - so "Automatic (delayed)" here is the letters a delayed
    /// entry wears in the list.
    ///
    /// <b>Filled by <see cref="StartSettingChoice.Offer"/> since 2026-09-24</b>, which fills the
    /// same four under "Set startup type" on a row - UX-GUI-018.
    /// </summary>
    private void OfferTheSettings() =>
        StartSettingChoice.Offer(StartTypeMenu, (Style)FindResource("RowMenuItem"), setting =>
        {
            StartTypeRequest?.Invoke(this, new StartTypeAsked(setting));

            return Task.CompletedTask;
        });

    /// <summary>
    /// Whether carrying out what these buttons ask for needs administrator rights this session does
    /// not have - UX-GUI-004 (b). The window says so once, from the session's rights, and the
    /// write buttons then wear a shield (RightsMark in Actions.xaml) and say it in their tooltips.
    ///
    /// <b>Before the plan rather than only under it.</b> A window without rights looked ready to
    /// act: every button live, every plan built in full, and the one sentence about rights waiting
    /// under the plan beside a grey button. A dependency property because the shield is decided by
    /// a trigger in the theme, and a trigger can only watch what tells it when it changes.
    /// </summary>
    public bool NeedsRights
    {
        get => (bool)GetValue(NeedsRightsProperty);
        set => SetValue(NeedsRightsProperty, value);
    }

    /// <summary>The property behind <see cref="NeedsRights"/>.</summary>
    public static readonly DependencyProperty NeedsRightsProperty =
        DependencyProperty.Register(nameof(NeedsRights), typeof(bool), typeof(ActionBar), new PropertyMetadata(false));

    /// <summary>
    /// Which list the bar stands over. On the drivers' list it holds the one thing that can be done to a driver
    /// here instead of a row of buttons that could only be grey - UX-GUI-025. A dependency property for the reason
    /// <see cref="NeedsRights"/> is one: the markup watches it.
    /// </summary>
    public EntryScope Scope
    {
        get => (EntryScope)GetValue(ScopeProperty);
        set => SetValue(ScopeProperty, value);
    }

    /// <summary>The property behind <see cref="Scope"/>.</summary>
    public static readonly DependencyProperty ScopeProperty =
        DependencyProperty.Register(nameof(Scope), typeof(EntryScope), typeof(ActionBar), new PropertyMetadata(EntryScope.Services));

    /// <summary>Somebody asked to see what an action would do to the rows they picked.</summary>
    internal event EventHandler<PreviewAsked>? PreviewRequest;

    /// <summary>Somebody asked for the machine to be read again.</summary>
    internal event EventHandler? RefreshRequest;

    /// <summary>Somebody asked for what the list shows to be written to a file.</summary>
    internal event EventHandler? ExportRequest;

    /// <summary>Somebody asked to see what setting a start type would do.</summary>
    internal event EventHandler<StartTypeAsked>? StartTypeRequest;

    /// <summary>
    /// Somebody asked for a form on the sheet - what Windows does when the picked entries fail, or the account the
    /// picked entry runs as. One event with the kind in it, as <see cref="PreviewRequest"/> carries its verb.
    /// </summary>
    internal event EventHandler<PreviewAsked>? FormRequest;

    /// <summary>
    /// What is picked, which decides which buttons mean anything and what each one says about itself.
    ///
    /// <b>Told rather than bound, and that is a repair this window has already paid for.</b>
    /// Nothing here binds to the grid's selection: a binding into a list that reconciles itself
    /// once a second is another party in the middle of `A10`, and SelectedItem bound two way is
    /// exactly what broke the window journey on 2026-08-18. The window says it when a person changes
    /// the selection and after every reading of the machine.
    ///
    /// <b>After every reading since 2026-12-23, because a button now answers to the state as well</b> -
    /// UX-GUI-023. Start over a running service opened a whole plan with a live red button that would
    /// have changed nothing. A service stops without anybody touching the selection, so a bar told only
    /// about the selection would go on offering the wrong one.
    ///
    /// <b>The reason a button is off is put ON the button</b>, because a control that refuses
    /// without saying why is the fault the plan panel had. <see cref="WhyNot"/> words it.
    /// </summary>
    internal void Picked(Selection picked)
    {
        // THE KEYS ARE WRITTEN OUT HERE RATHER THAN PASSED AS ONE, and a guard is what decided
        // that: TextKeyGuards checks that every declared sentence reaches a screen by looking for
        // its key in the source, so a key travelling as a variable is invisible to it.
        Set(StartButton, WhyNot.Of(ActionKind.Start, picked), Texts.Of("gui.action.start.hint"));
        Set(StopButton, WhyNot.Of(ActionKind.Stop, picked), Texts.Of("gui.action.stop.hint"));
        Set(RestartButton, WhyNot.Of(ActionKind.Restart, picked), Texts.Of("gui.action.restart.hint"));
        Set(StartTypeButton, WhyNot.Of(ActionKind.SetStartType, picked), Texts.Of("gui.action.startType.hint"));

        Rest(ActionKind.Pause, Texts.Of("gui.action.pause.hint"));
        Rest(ActionKind.Resume, Texts.Of("gui.action.resume.hint"));
        Rest(ActionKind.SetRecovery, Texts.Of("gui.action.recovery.hint"));
        Rest(ActionKind.SetAccount, Texts.Of("gui.action.account.hint"));
        Rest(ActionKind.ForceStop, Texts.Of("gui.action.forceStop.hint"));
        Rest(ActionKind.ForceRestart, Texts.Of("gui.action.forceRestart.hint"));

        // ONE ENTRY OF ANY KIND, a driver as well: writing something down about it changes nothing on the machine.
        var notes = picked.Count switch
        {
            0 => Texts.Of("gui.action.needsPick"),
            1 => string.Empty,
            _ => Texts.Of("gui.notes.onlyOne")
        };

        Set(Notes, notes, Texts.Of("gui.action.notes.hint"));
        Set(DriverNotesButton, notes, Texts.Of("gui.action.notes.hint"));

        // Live while anything under it is, so over one driver it opens for the tags and note.
        Set(
            MoreButton,
            picked.AnyService || picked.Count == 1 ? string.Empty : WhyNot.Of(ActionKind.SetRecovery, picked),
            Texts.Of("gui.action.more.hint"));

        void Rest(ActionKind kind, string hint) => Set(_rest[kind], WhyNot.Of(kind, picked), hint);
    }

    /// <summary>Whether the buttons are live, for a test that would otherwise have to guess.</summary>
    internal bool Offering => StopButton.IsEnabled;

    /// <summary>
    /// The buttons themselves, so that a guard can press one rather than call what it would call.
    ///
    /// <b>The press is the part worth holding.</b> What happens afterwards is checked elsewhere at
    /// length, and none of it means anything if the click never arrives - which is the failure this
    /// window has met most often, a mechanism that works in every part and is wired to nothing.
    /// </summary>
    internal Button Stop => StopButton;

    /// <inheritdoc cref="Stop"/>
    internal Button Start => StartButton;

    /// <inheritdoc cref="Stop"/>
    internal Button Restart => RestartButton;

    /// <inheritdoc cref="Stop"/>
    internal Button Refresh => RefreshButton;

    /// <inheritdoc cref="Stop"/>
    internal Button StartType => StartTypeButton;

    /// <inheritdoc cref="Stop"/>
    internal Button More => MoreButton;

    /// <summary>An item under "More", by what it asks for - pressed by a guard the way a button is.</summary>
    internal MenuItem Under(ActionKind kind) => _rest[kind];

    /// <summary>The tags and note form's item under "More".</summary>
    internal MenuItem Notes { get; private set; } = null!;

    /// <summary>
    /// Turns a button or an item on or off and puts on it what it would do, or why it will not.
    /// </summary>
    /// <param name="button">The button, or an item of the menu under one.</param>
    /// <param name="whyNot">Why it is off, or nothing when it is on.</param>
    /// <param name="hint">What it does.</param>
    private void Set(Control button, string whyNot, string hint)
    {
        var on = whyNot.Length == 0;

        button.IsEnabled = on;

        // The shield in words, on a button that would open a plan this session cannot carry out -
        // a screen reader gets no node for the shield, and the plan can still be shown. Never on
        // an off button: its sentence is why it is off, and rights are not that reason.
        button.ToolTip = !on ? whyNot : NeedsRights ? hint + " " + Texts.Of("gui.action.needsRights") : hint;
    }

    private void StopAsked(object sender, RoutedEventArgs e) =>
        PreviewRequest?.Invoke(this, new PreviewAsked(ActionKind.Stop));

    private void StartAsked(object sender, RoutedEventArgs e) =>
        PreviewRequest?.Invoke(this, new PreviewAsked(ActionKind.Start));

    private void RestartAsked(object sender, RoutedEventArgs e) =>
        PreviewRequest?.Invoke(this, new PreviewAsked(ActionKind.Restart));

    private void NotesAsked(object sender, RoutedEventArgs e) => AskNotes();

    private void RefreshAsked(object sender, RoutedEventArgs e) =>
        RefreshRequest?.Invoke(this, EventArgs.Empty);

    private void ExportAsked(object sender, RoutedEventArgs e) =>
        ExportRequest?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Opens the four settings under the button, the same way the column picker opens its list.
    ///
    /// <b>A left click on a context menu, which is unusual and is the point</b> - the menu is the
    /// surface the theme already dresses, and the button is the discoverability. ButtonMenu carries
    /// the whole argument.
    /// </summary>
    private void StartTypeAsked(object sender, RoutedEventArgs e) => ButtonMenu.OpenUnder(StartTypeButton);

    /// <summary>Opens the rest of the actions under the button, the same way.</summary>
    private void MoreAsked(object sender, RoutedEventArgs e) => ButtonMenu.OpenUnder(MoreButton);
}

/// <summary>Which action somebody asked to see the effects of.</summary>
internal sealed class PreviewAsked(ActionKind kind) : EventArgs
{
    /// <summary>The action, in the words a person used rather than the steps it becomes.</summary>
    internal ActionKind Kind { get; } = kind;
}

/// <summary>Which startup setting somebody asked to see the effects of writing.</summary>
internal sealed class StartTypeAsked(StartSetting setting) : EventArgs
{
    /// <summary>The setting a plan would write.</summary>
    internal StartSetting Setting { get; } = setting;
}
