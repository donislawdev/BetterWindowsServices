using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The list with everything around it. One page for services, drivers and both: which of them is a value of the model, and
/// changing it changes the rows, the columns and the words, and builds nothing.
/// </summary>
public partial class ServicesPage : UserControl
{
    /// <summary>From this width on the two buttons on the right have room for their words.</summary>
    private const double RoomForWords = 1040;

    private readonly MainViewModel _model;
    private readonly SearchTyping _typing;

    internal ServicesPage(Window window, MainViewModel model, KeptColumns kept)
    {
        ArgumentNullException.ThrowIfNull(model);

        _model = model;
        DataContext = model;
        InitializeComponent();
        ListPlace.Children.Insert(0, Table);

        Columns = new PageColumns(model, kept, Table);
        Columns.Watch(window);
        FollowTheList();
        Actions = new PageActions(model, Table);
        Pane = new PagePane(model, Table, Actions, PaneButton, PaneEdge);
        DockPanel.SetDock(Actions.Strip, Dock.Right);
        Head.Children.Insert(0, Actions.Strip);
        PanePlace.Content = Pane.Panel;
        Nothing.Found = () => Table.Rows.Focus();
        Actions.Changed += (_, _) => PickedCount.Text = Actions.Picked.Rows.Count > 1 ? Texts.Of("gui.count.picked", Actions.Picked.Rows.Count) : string.Empty;
        OfferTheFilters();
        ListenToTheButtons(window);

        _typing = new SearchTyping(window, Search, model);
        _typing.Watch();
        RecentSearches.Watch(window, ((ISearchField)Search).Box, model, kept);
        SavedSearches.Watch(window, Search, model, kept);

        SizeChanged += (_, _) => Fit();
        Look.Follow(this, Fit);
    }

    internal EntryTable Table { get; } = new();

    internal PageColumns Columns { get; }

    internal PageActions Actions { get; }

    internal PagePane Pane { get; }

    /// <summary>Whether somebody works on the list right now, so its rows keep their places.</summary>
    internal bool Held => Table.Held;

    internal bool Suggest(Shortcut shortcut) => _typing.Suggest(shortcut);

    /// <summary>Puts the list in the order somebody left it in.</summary>
    internal int PickAgain(HashSet<string> wanted)
    {
        Table.Rows.Picking.Only(_model.Rows.Where(row => wanted.Contains(row.ServiceName)));

        return Table.Rows.Picking.Count;
    }

    private void FollowTheList()
    {
        Table.Watch(_model.Rows, _model.Says.Page.Head.Title);
        var another = false;
        _model.RowsReworked += (_, _) =>
        {
            Table.Follow();

            if (another)
            {
                another = false;
                Table.Rows.Place.FromTheTop();
            }
        };
        _model.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(MainViewModel.Scope))
            {
                Table.Watch(_model.Rows, _model.Says.Page.Head.Title);
                Table.Rows.Place.FromTheTop();
            }

            // Told before the answer is worked out.
            another |= changed.PropertyName == nameof(MainViewModel.QueryText);
        };

        // A search that cannot be read leaves the rows of the one before it, and they must not look like its answer.
        _model.Says.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(Says.Page))
            {
                Table.Rows.Opacity = _model.Says.Page.Mistake is null ? 1 : (double)FindResource("OpacityPast");
            }
        };

        Table.MouseEnter += (_, _) => Hold();
        Table.MouseLeave += (_, _) => Hold();
        Table.IsKeyboardFocusWithinChanged += (_, _) => Hold();

        Table.ContextMenuOpening += (_, e) =>
        {
            if (e.OriginalSource is FrameworkElement { DataContext: ListedColumn column } heading)
            {
                Open(Columns.MenuOf(column), heading);
                e.Handled = true;
            }
            else if (Table.Rows.Picking.Count > 0 && (e.CursorLeft < 0 || OverARow()))
            {
                // From the keyboard there is no pointer to open it at, so it opens at the row.
                Open(Actions.MenuOfRows(() => Pane.Wish(open: true)), Table.Rows, atTheRow: e.CursorLeft < 0);
                e.Handled = true;
            }
        };
    }

    /// <summary>Under the last row, or over a scroll bar, the menu would speak of rows somebody may not even see.</summary>
    private bool OverARow() => Table.Rows.IsMouseOver && Table.Rows.At(Mouse.GetPosition(Table.Rows)) >= 0;

    private void Open(ContextMenu menu, UIElement at, bool atTheRow = false)
    {
        menu.PlacementTarget = at;
        if (atTheRow)
        {
            menu.Placement = PlacementMode.Bottom;
            menu.PlacementRectangle = Table.Rows.Place.OfCurrent;
        }

        menu.IsOpen = true;
    }

    private void Hold() => _model.Interacting = Held;

    /// <summary>The filters over the list. A click writes the filter into the search box, so the box always says all of what is asked.</summary>
    private void OfferTheFilters()
    {
        _model.FilterBar.Expanded = true;

        foreach (var filter in _model.FilterBar.Quick)
        {
            var chip = new ToggleButton { DataContext = filter };
            chip.SetResourceReference(StyleProperty, "Chip");
            chip.SetBinding(ContentProperty, nameof(FilterChip.Label));
            chip.SetBinding(AutomationProperties.NameProperty, nameof(FilterChip.Label));
            chip.SetBinding(ToggleButton.IsCheckedProperty, nameof(FilterChip.IsOn));
            AutomationProperties.SetAutomationId(chip, filter.Member);
            Chips.Children.Insert(Chips.Children.Count - 1, chip);
        }

        _ = new Below(MoreFilters, () => new FiltersPanel { DataContext = _model });
        _ = new Below(ColumnsButton, () => new ColumnsPanel(Columns.Bar, Columns.Restore));
    }

    private void ListenToTheButtons(Window window)
    {
        Columns.Miss(() => Pane.Here, () =>
        {
            var none = Columns.NoRoom;
            ColumnsButton.Content = none.Count == 0 ? Texts.Of("gui.columns.button") : Texts.Of("gui.columns.button.noRoom", none.Count);
            ColumnsButton.ToolTip = none.Count == 0 ? Texts.Of("gui.columns.hint") : Texts.Of("gui.columns.noRoom.hint", string.Join(", ", none));
            AutomationProperties.SetHelpText(ColumnsButton, (string)ColumnsButton.ToolTip);
        });
        RefreshButton.Click += async (_, _) => await _model.LoadAsync().ConfigureAwait(true);
        ShowLeftOut.Click += (_, _) => _model.ShowingEveryInstance = true;
        ExportButton.Click += (_, _) =>
        {
            if (ListExport.Where(window, _model.Scope) is { } path)
            {
                Export(path);
            }
        };
        Mistake.Asked = () =>
        {
            if (_model.Says.Page.Mistake is { Mended.Length: > 0 } mistake)
            {
                _model.QueryText = mistake.Mended;
                Search.ToTheEnd();
            }
        };
    }

    internal string? Export(string path) =>
        ListExport.Write(path, [.. Table.Rows.Shown.Select(column => column.Column.Id)], Table.Rows.Picking.Rows, _model.Says);

    private void Fit()
    {
        var words = ActualWidth > RoomForWords * Look.Now.Text * Look.Wide ? "PictureAndWord" : "PictureOnly";

        ColumnsButton.SetResourceReference(ContentTemplateProperty, words);
        ExportButton.SetResourceReference(ContentTemplateProperty, words);
        Pane.Fit(ActualWidth);
    }
}
