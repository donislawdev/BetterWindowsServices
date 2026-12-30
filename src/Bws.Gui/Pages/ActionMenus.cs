using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Bws.Core.Planning;

namespace Bws.Gui;

/// <summary>
/// The menus of what can be done to services: the one of a row and the two under the buttons. They are made when somebody
/// opens them, from the table in OfferedActions, and what cannot be used now stays where it always is and says why.
/// </summary>
/// <param name="offered">What is picked now.</param>
/// <param name="rights">Whether this window may carry a plan out.</param>
/// <param name="asked">What to do with the chosen one. The setting comes only with the startup type.</param>
internal sealed class ActionMenus(Func<PickedServices> offered, Func<bool> rights, Func<OfferedAction, StartSetting?, Task> asked)
{
    /// <summary>What "More" opens.</summary>
    internal ContextMenu More()
    {
        var menu = new ContextMenu();

        AddGroups(menu.Items, OfferedActions.More);
        return menu;
    }

    /// <summary>What "Startup type" opens: the settings, with a mark at the one there is now.</summary>
    internal ContextMenu Settings()
    {
        var menu = new ContextMenu();

        AddSettings(menu.Items);
        return menu;
    }

    /// <summary>The menu of the picked rows. A driver has only what copies it, because this program changes none.</summary>
    /// <param name="shows">Opens the details, for somebody who put them away.</param>
    /// <param name="copies">Copies, with the names or with everything.</param>
    internal ContextMenu Row(Action shows, Action<bool> copies)
    {
        var menu = new ContextMenu();

        Add(menu.Items, Texts.Of("gui.menu.details"), shows).InputGestureText = Texts.Of("gui.menu.details.gesture");
        menu.Items.Add(new Separator());

        if (offered().Selection.AnyService)
        {
            AddGroups(menu.Items, [OfferedActions.Main]);
            var more = new MenuItem { Header = Texts.Of("gui.action.more") };
            AddGroups(more.Items, OfferedActions.More);
            menu.Items.Add(more);
            menu.Items.Add(new Separator());
        }

        Add(menu.Items, Texts.Of("gui.menu.copyName"), () => copies(false));
        Add(menu.Items, Texts.Of("gui.menu.copyAll"), () => copies(true)).InputGestureText = Texts.Of("gui.menu.copyAll.gesture");
        return menu;
    }

    /// <summary>Opens a menu under a button, as wide as its words.</summary>
    internal static void Under(ButtonBase button, ContextMenu menu)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(menu);

        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private static MenuItem Add(ItemCollection to, string word, Action pressed)
    {
        var item = new MenuItem { Header = word };

        item.Click += (_, _) => pressed();
        to.Add(item);
        return item;
    }

    private void AddGroups(ItemCollection to, IReadOnlyList<IReadOnlyList<OfferedAction>> groups)
    {
        foreach (var group in groups)
        {
            if (to.Count > 0 && to[^1] is not Separator)
            {
                to.Add(new Separator());
            }

            foreach (var action in group)
            {
                to.Add(Made(action));
            }
        }
    }

    private MenuItem Made(OfferedAction action)
    {
        var (may, tip) = OfferedActions.Offer(action, offered(), rights());
        var item = new MenuItem { Header = action.Word, IsEnabled = may, ToolTip = tip, Tag = action.MayLoseData ? "Danger" : null };

        AutomationProperties.SetAutomationId(item, action.Id);
        if (action.Opens == ActionOpens.Settings && may)
        {
            AddSettings(item.Items);
            return item;
        }

        item.Click += async (_, _) => await asked(action, null).ConfigureAwait(true);
        return item;
    }

    private void AddSettings(ItemCollection to)
    {
        var now = offered().Setting;

        foreach (var setting in Enum.GetValues<StartSetting>())
        {
            var choice = new StartSettingChoice(setting);
            var item = new MenuItem { Header = choice.Label, ToolTip = choice.Hint, IsCheckable = true, IsChecked = setting == now };

            AutomationProperties.SetAutomationId(item, "setting" + setting);
            item.Click += async (_, _) => await asked(OfferedActions.StartType, setting).ConfigureAwait(true);
            to.Add(item);
        }

        // "Disabled" in a menu looks like something that happens at once.
        to.Add(new Separator());
        to.Add(new MenuItem { Header = Texts.Of("gui.action.startType.note"), IsEnabled = false, Tag = "Note" });
    }
}
