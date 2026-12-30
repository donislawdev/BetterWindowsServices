using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Bws.Core;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The details beside a list: whether they are there, how wide they are, what they follow, and where their links lead.
/// </summary>
internal sealed class PagePane
{
    /// <summary>
    /// Somebody who walks down the list with the arrows looks at the names. The details follow when the walking stops, so
    /// not every service on the way is read and laid out.
    /// </summary>
    private static readonly TimeSpan Walking = TimeSpan.FromMilliseconds(250);

    /// <summary>Over this width of the page both the list and the details have room.</summary>
    private const double RoomForBoth = 980;

    /// <summary>What a drag of the edge leaves to the list.</summary>
    private const double RoomForTheList = 460;

    private readonly MainViewModel _model;
    private readonly EntryTable _table;
    private readonly PageActions _actions;
    private readonly ToggleButton _button;
    private readonly Thumb _edge;
    private readonly Pane _pane;
    private readonly DispatcherTimer _walking = new() { Interval = Walking };
    private IReadOnlyList<EntryRow> _rows = [];
    private bool _owed;
    private bool? _wished;
    private double? _dragged;

    internal PagePane(MainViewModel model, EntryTable table, PageActions actions, ToggleButton button, Thumb edge)
    {
        (_model, _table, _actions, _button, _edge) = (model, table, actions, button, edge);
        _pane = new Pane(model.Chosen.Another());
        Panel = new DetailsPanel(_pane);

        _walking.Tick += (_, _) => Rested();
        actions.Changed += (_, _) => Follow();
        table.Rows.Opens = _ => Wish(open: true);

        // Not the click: a screen reader turns the button over without one.
        button.Checked += (_, _) => Turned();
        button.Unchecked += (_, _) => Turned();
        edge.DragDelta += (_, e) => Drag(e.HorizontalChange);
        Look.Follow(Panel, () => Drag(0));
        FollowTheLinks();
        Show(open: false);
    }

    internal DetailsPanel Panel { get; }

    internal bool Here => Panel.Visibility == Visibility.Visible;

    /// <summary>The details as somebody asked for them, or by themselves while nobody did and there is room.</summary>
    internal void Fit(double page)
    {
        var open = _wished ?? page > RoomForBoth * Look.Now.Text;

        if (open != Here)
        {
            Show(open);
        }

        Drag(0);
    }

    internal void Wish(bool open)
    {
        _wished = open;
        Show(open);
    }

    /// <summary>Picks one service and shows it, wherever it stands. A search that leaves it out is cleared, because somebody asked for it by name.</summary>
    internal bool GoTo(string serviceName)
    {
        if (_model.RowOf(serviceName) is not { } row)
        {
            return false;
        }

        var picking = _table.Rows.Picking;

        if (picking.IndexOf(row) < 0)
        {
            Rearrange(() =>
            {
                _model.Scope = Holding(row.Entry.IsDriver);
                _model.QueryText = string.Empty;
                _model.ShowingEveryInstance |= row.Entry.PerUserRole == PerUserRole.Instance;
            });
        }

        _table.Rows.Place.Show(row);
        _table.Rows.Focus();
        return picking.CurrentRow == row;
    }

    /// <summary>
    /// Other rows, because somebody asked for them. Under the pointer the list keeps its rows where they are, and here that
    /// would leave the person looking at the old ones. The button that asked goes with them, so the keyboard goes to the list.
    /// </summary>
    private void Rearrange(Action change)
    {
        _model.Interacting = false;
        change();
        _table.Rows.Focus();
        _model.Interacting = _table.Held;
    }

    /// <summary>The button shows whether the details are there, so it differs from them only when a person has just turned it.</summary>
    private void Turned()
    {
        if (_button.IsChecked != Here)
        {
            Wish(open: !Here);
        }
    }

    private EntryScope Holding(bool driver) =>
        _model.Scope is var scope && (scope == EntryScope.Everything || scope == (driver ? EntryScope.Drivers : EntryScope.Services)) ? scope
        : driver ? EntryScope.Drivers
        : EntryScope.Services;

    private void FollowTheLinks()
    {
        var one = Panel.Single;

        Panel.Clears = () => Rearrange(() => _table.Rows.Picking.Only([]));
        Panel.Finds = query => Rearrange(() => _model.QueryText = query);
        one.Closes = () =>
        {
            Wish(open: false);
            _button.Focus();
        };
        one.Asked = (action, button) =>
        {
            // The list can be a step ahead of the details, and then the button speaks of a service nobody is on any more.
            if (_owed)
            {
                Rested();
                return;
            }

            _ = _actions.AskAt(action, button);
        };
        one.Goes = name => _ = GoTo(name);
        one.Lists = tie => Rearrange(() =>
        {
            _model.Scope = _model.Scope == EntryScope.Everything ? EntryScope.Everything : tie.Scope;
            _model.QueryText = tie.Query;
            _model.ShowingEveryInstance |= tie.HasCopies;
        });
        one.Folder = path => _ = OpenFolderOf(path);
    }

    private async Task OpenFolderOf(string path)
    {
        if (await ExternalLinks.OpenFolderOfAsync(path).ConfigureAwait(true) is { } trouble)
        {
            _model.Says.CouldNotDo(trouble);
        }
    }

    private void Show(bool open)
    {
        Panel.Visibility = _edge.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        _button.IsChecked = open;
        _button.ToolTip = open ? Texts.Of("gui.pane.toggle.hide") : Texts.Of("gui.pane.toggle.show");

        if (open)
        {
            Refresh();
        }
        else
        {
            _pane.Leave();
        }
    }

    /// <summary>The first step is followed at once, and the ones that come close after it when they stop.</summary>
    private void Follow()
    {
        if (!_actions.Picked.Rows.SequenceEqual(_rows))
        {
            // The first pick after nothing is not a walk: a chosen row beside a panel that says nothing is chosen reads as a fault.
            _owed = _walking.IsEnabled && _rows.Count > 0;
            _rows = _actions.Picked.Rows;
            _walking.Stop();
            _walking.Start();
        }

        Refresh();
    }

    private void Rested()
    {
        _walking.Stop();
        if (_owed)
        {
            _owed = false;
            Refresh();
        }
    }

    private void Refresh()
    {
        if (Here && !_owed)
        {
            _pane.Show(_actions.Picked);
        }
    }

    private void Drag(double by)
    {
        var least = Look.Size("WidthDetailsLeast");

        if (by != 0)
        {
            _dragged = Panel.ActualWidth - by;
        }

        var page = ((FrameworkElement)_edge.Parent).ActualWidth;
        Panel.Width = Math.Clamp(_dragged ?? Look.Size("WidthDetails"), least, Math.Max(least, page - RoomForTheList));
    }
}
