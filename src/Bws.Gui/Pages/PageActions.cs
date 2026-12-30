using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// What can be done to the rows picked in a list, and the ways to ask for it: the buttons over the list, the menu of a row
/// and the details. All of them lead to the same doors, so none of them can do more than another.
/// </summary>
internal sealed class PageActions
{
    private readonly MainViewModel _model;
    private readonly EntryTable _table;
    private readonly ActionMenus _menus;
    private Ties? _ties;

    internal PageActions(MainViewModel model, EntryTable table)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(table);

        (_model, _table) = (model, table);
        _menus = new ActionMenus(() => Picked, () => MayCarryOut, Ask);
        Strip = new ActionStrip(_menus, action => Ask(action, null));
        Repick();

        table.Rows.Picking.Changed += (_, _) => Repick();
        model.RowsReworked += (_, _) =>
        {
            _ties = null;
            Repick();
        };
    }

    /// <summary>What is picked changed, or what can be done to it did.</summary>
    internal event EventHandler? Changed;

    internal ActionStrip Strip { get; }

    internal PickedServices Picked { get; private set; } = PickedServices.None;

    /// <summary>What an action opens. The window sets it, because the plan and the forms stand over the whole of it.</summary>
    internal Func<OfferedAction, StartSetting?, Task> Opens { get; set; } = (_, _) => Task.CompletedTask;

    private bool MayCarryOut => !_model.Says.NotElevated;

    internal Task Ask(OfferedAction action, StartSetting? setting = null) =>
        OfferedActions.Offer(action, Picked, MayCarryOut).May ? Opens(action, setting) : Task.CompletedTask;

    /// <summary>
    /// One of the settings in the details, whose button opens what its action opens. That button is never grey, so what cannot
    /// be done is said when it is pressed.
    /// </summary>
    internal Task AskAt(OfferedAction action, ButtonBase button)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (OfferedActions.Offer(action, Picked, MayCarryOut) is { May: false, Tip: var why })
        {
            _model.Says.CouldNotDo(why);
            return Task.CompletedTask;
        }

        if (action.Opens != ActionOpens.Settings)
        {
            return Ask(action);
        }

        ActionMenus.Under(button, _menus.Settings());
        return Task.CompletedTask;
    }

    /// <summary>The menu of the picked rows.</summary>
    /// <param name="shows">Opens the details.</param>
    internal ContextMenu MenuOfRows(Action shows) => _menus.Row(
        shows,
        everything => Clipped.Put((everything ? Copying.Everything(Picked.Rows) : Copying.Name(Picked.Rows)) ?? string.Empty, _model.Says));

    private void Repick()
    {
        var rows = _table.Rows.Picking.Picked;

        Picked = rows.Count == 0 ? PickedServices.None : new PickedServices(rows, _ties ??= new Ties(_model.Chosen.Everything));
        Strip.Offer(Picked, MayCarryOut);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
