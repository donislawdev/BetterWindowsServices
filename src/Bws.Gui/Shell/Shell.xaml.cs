using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The new window: the menu, the page somebody is on, and what the program says about the whole of it.
///
/// It stands beside the old one until every page is here, and opens when the program is started with
/// <see cref="Asked"/>. Both run on the same models and the same mechanisms.
/// </summary>
public partial class Shell
{
    internal const string Asked = "--new-window";

    private readonly MainViewModel _model;
    private readonly KeptColumns _kept;
    private readonly ScreenMenu _pages = new(ScreenPages.All);
    private readonly ServicesPage _list;
    private readonly MachineWatch _watch;
    private readonly HandingOver _handing;

    public Shell()
        : this(new PreferencesFile(), new MainViewModel())
    {
    }

    internal Shell(PreferencesFile preferences, MainViewModel model)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        ArgumentNullException.ThrowIfNull(model);

        _model = model;
        _kept = new KeptColumns(preferences);
        DataContext = model;
        InitializeComponent();

        _list = new ServicesPage(this, model, _kept);
        Place.Content = _list;
        Plans = new PlanDoors(model, () => _list.Table.Rows.Picking.Picked, keyboard: () => { });
        Proposals = new ProposalDoor(model, Plans, preferences.Assistants);
        _handing = new HandingOver(model, Plans, Proposals, new HeldOnScreen(
            () => _list.Table.Rows.Picking.Picked, _list.PickAgain, () => _list.Held, _list.Search.Commit));
        _watch = new MachineWatch(this, model);
        // The plan, its forms and carrying it out come with the next part of this window. A press says so rather than nothing.
        _list.Actions.Opens = (_, _) =>
        {
            _model.Says.CouldNotDo(Texts.Of("gui.shell.notYet"));

            return Task.CompletedTask;
        };

        LeadThroughThePages();
        SayWhatHappens();
        ListenToTheWindow();
    }

    internal PlanDoors Plans { get; }

    internal ProposalDoor Proposals { get; }

    /// <summary>How a page of the browser is opened, so a test can answer in place of the browser.</summary>
    internal Func<ExternalLinks.Destination, Task<string?>> PagesOpenedBy { get; init; } = ExternalLinks.OpenAsync;

    internal ServicesPage List => _list;

    internal HandingOver Handing => _handing;

    private void LeadThroughThePages()
    {
        Menu.DataContext = _pages;
        Menu.Goes = page =>
        {
            _model.Scope = page.Scope ?? _model.Scope;
            _pages.Here(ScreenPages.Of(_model.Scope));
        };
        Menu.Leaves = OpenPage;
        _model.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(MainViewModel.Scope))
            {
                _pages.Here(ScreenPages.Of(_model.Scope));
            }
        };
        _pages.Here(ScreenPages.Of(_model.Scope));
    }

    private async Task OpenPage(ExternalLinks.Destination destination)
    {
        if (await PagesOpenedBy(destination).ConfigureAwait(true) is { } trouble)
        {
            _model.Says.CouldNotDo(trouble);
        }
    }

    /// <summary>Two places for what is said about the whole window. What went wrong stands until it is closed, what went well goes by itself.</summary>
    private void SayWhatHappens()
    {
        Rights.Asked = RestartAsAdministrator;
        Said.Gone = _model.Says.Moved;
        AddHandler(CopyButton.AskedEvent, new EventHandler<CopyAsked>((_, asked) => asked.Worked = Clipped.Put(asked.Text, _model.Says)));
        _model.Says.PropertyChanged += Heard;
        Heard(null, new PropertyChangedEventArgs(nameof(Says.Problem)));
    }

    private void Heard(object? sender, PropertyChangedEventArgs changed)
    {
        var says = _model.Says;

        if (changed.PropertyName is nameof(Says.Problem) or nameof(Says.Done))
        {
            Said.Level = says.Problem.Length > 0 ? MessageLevel.Problem : MessageLevel.Done;
            Said.Text = says.Problem.Length > 0 ? says.Problem : says.Done;
        }
        else if (changed.PropertyName == nameof(Says.Page))
        {
            _pages.Counted(says.Page);
        }
    }

    private void ListenToTheWindow()
    {
        ((ISearchField)_list.Search).Box.TextChanged += (_, _) => _watch.Typed();
        var scroll = _list.Table.Rows.Scroll;
        var (across, down) = (scroll.Across, scroll.Down);
        scroll.Moved += (_, _) =>
        {
            // The list says so too when it was only given another number of rows.
            _watch.Moved(scroll.Down - down, scroll.Across - across);
            (across, down) = (scroll.Across, scroll.Down);
        };
        Loaded += async (_, _) => await FirstLook().ConfigureAwait(true);
        Closed += (_, _) => Proposals.LetGo();
        SizeChanged += (_, _) => Fit();
        SourceInitialized += (_, _) => TakeTheLook();
        DpiChanged += (_, _) => TakeTheLook();
        Look.Follow(this, TakeTheLook);
    }

    private async Task FirstLook()
    {
        await _model.LoadAsync().ConfigureAwait(true);
        await _handing.TakeWhatArrived().ConfigureAwait(true);
        _watch.Looked();
    }

    private void RestartAsAdministrator()
    {
        if (_handing.Replaced(_kept, _list.Table, Asked))
        {
            Close();
        }
    }

    /// <summary>
    /// Sizes and letters that depend on the screen and on what somebody chose. The window is never larger than the screen
    /// has, because 1920 by 1080 at 150 % is 1280 by 720.
    /// </summary>
    private void TakeTheLook()
    {
        var room = SystemParameters.WorkArea;
        var whole = Look.Now.Whole;

        TextOptions.SetTextFormattingMode(this, Look.Letters(VisualTreeHelper.GetDpi(this).PixelsPerDip * whole));
        MinWidth = Math.Min((double)FindResource("WidthWindowLeast") * whole, room.Width);
        MinHeight = Math.Min((double)FindResource("HeightWindowLeast") * whole, room.Height);

        if (WindowState == WindowState.Normal)
        {
            Width = Math.Min(Width, room.Width);
            Height = Math.Min(Height, room.Height);
        }

        Fit();
    }

    private void Fit() => Menu.Fit(ActualWidth / Look.Now.Whole);

    protected override async void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        // A panel or a menu over the window has its own keys: Escape in it closes it, and must not also empty the search.
        if (e.Handled || (e.OriginalSource is Visual pressed && PresentationSource.FromVisual(pressed) != PresentationSource.FromVisual(this)))
        {
            return;
        }

        var box = ((ISearchField)_list.Search).Box;
        e.Handled = Act(
            Shortcuts.Wanted(e.Key, e.KeyboardDevice.Modifiers, _model.Suggesting, box.IsKeyboardFocused, _list.Table.Rows.IsKeyboardFocused),
            out var work);

        await work.ConfigureAwait(true);
    }

    internal bool Act(Shortcut shortcut, out Task work)
    {
        work = Task.CompletedTask;

        switch (shortcut)
        {
            case Shortcut.Refresh:
                work = _model.LoadAsync();

                return true;

            case Shortcut.FocusQuery:
                _list.Search.Begin();

                return true;

            case Shortcut.CopyRow:
                return Copying.Everything(_list.Table.Rows.Picking.Picked) is { Length: > 0 } text && Clipped.Put(text, _model.Says);

            case Shortcut.Guide:
                return _list.Search.OpenGuide();

            case Shortcut.Back:
                _list.Search.Commit();

                return _model.Suggesting.Close()
                    || _model.Saving.Close()
                    || _model.Planned.Busy
                    || _model.Planned.Hide()
                    || _model.PutAwayAView()
                    || _model.ClearQuery();

            default:
                return _list.Suggest(shortcut);
        }
    }
}
