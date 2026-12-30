using System.Windows;
using System.Windows.Controls;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The columns of the list and what is kept of them: which are shown, how wide, in what order and by which the list is
/// sorted. Each of the lists - services, drivers, both - has its own, and moving to another list changes all of it at once.
/// </summary>
internal sealed class PageColumns
{
    private readonly MainViewModel _model;
    private readonly KeptColumns _kept;
    private readonly EntryTable _table;

    internal PageColumns(MainViewModel model, KeptColumns kept, EntryTable table)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(table);

        (_model, _kept, _table) = (model, kept, table);

        model.ColumnsNeed = () => Bar.Needs;
        Take(kept.Plan);
        model.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(MainViewModel.Scope))
            {
                kept.While(() => Take(kept.MoveTo(model.Scope, table)), table, model.Says);
            }
        };
    }

    internal ColumnBar Bar { get; } = new();

    /// <summary>The chosen columns the list has no room for now, by name.</summary>
    internal IReadOnlyList<string> NoRoom { get; private set; } = [];

    /// <summary>Tells which chosen columns are not there and why, because a column that goes without a word looks like a broken setting.</summary>
    /// <param name="beside">Whether the details are open. What they say anyway is not missed while they are.</param>
    /// <param name="told">What to do when those are others than before.</param>
    internal void Miss(Func<bool> beside, Action told) => _table.Fitted += (_, _) =>
    {
        var none = _table.Rows.ActualWidth > 0
            ? _table.Room.Columns.Where(column => column is { Chosen: true, Shown: 0 }).Select(column => column.Column.Id).ToHashSet(StringComparer.Ordinal)
            : [];

        foreach (var choice in Bar.Choices)
        {
            choice.Yielding = none.Contains(choice.Id) && choice.Column.YieldsToPanel && beside();
            choice.NoRoom = none.Contains(choice.Id) && !choice.Yielding;
        }

        var missed = Bar.Choices.Where(choice => choice.NoRoom).Select(choice => choice.Name).ToList();

        if (!missed.SequenceEqual(NoRoom, StringComparer.Ordinal))
        {
            NoRoom = missed;
            told();
        }
    };

    /// <summary>
    /// From here on what somebody does to the columns is written down. The list hears of a choice first and the file after
    /// it, because what is written is read from the list.
    /// </summary>
    internal void Watch(Window window)
    {
        Bar.Changed += (_, _) =>
        {
            foreach (var choice in Bar.Choices)
            {
                _table.Choose(choice.Id, choice.IsShown);
            }
        };
        _kept.Watch(window, _table, Bar, _model.Says);
        _table.Arranged += (_, _) => _kept.KeepNow(_table, _model.Says);
    }

    internal void Restore() => _kept.Defaults(_table, Bar, _model.Says);

    /// <summary>The menu of a heading: what the column can hold, as filters, then what can be done with the column.</summary>
    internal ContextMenu MenuOf(ListedColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);

        var id = column.Column.Id;
        var said = new ColumnMenu(id, Bar.Choices.FirstOrDefault(choice => choice.Id == id), _model.AsTyped, text => _model.QueryText = text);
        var menu = new ContextMenu();

        foreach (var value in said.Values)
        {
            var item = Add(menu, value.Label, () => value.IsOn = !value.IsOn);
            (item.IsCheckable, item.IsChecked) = (true, value.IsOn);
        }

        if (said.Values.Count > 0)
        {
            menu.Items.Add(new Separator());
        }

        Add(menu, Texts.Of("gui.columns.moveLeft"), () => _table.Step(column, right: false), _table.MayStep(column, right: false));
        Add(menu, Texts.Of("gui.columns.moveRight"), () => _table.Step(column, right: true), _table.MayStep(column, right: true));
        Add(menu, said.HideLabel, said.Hide, said.MayHide).ToolTip = said.MayHide ? null : said.HideRefused;

        return menu;
    }

    private static MenuItem Add(ContextMenu menu, string word, Action pressed, bool may = true)
    {
        var item = new MenuItem { Header = word, IsEnabled = may };
        item.Click += (_, _) => pressed();
        menu.Items.Add(item);

        return item;
    }

    private void Take(ColumnPlan plan)
    {
        Bar.Follow(plan);

        if (_kept.Trouble(_table.Reapply(plan)) is { } trouble)
        {
            _model.Says.AboutTheLayout(trouble);
        }
    }
}
