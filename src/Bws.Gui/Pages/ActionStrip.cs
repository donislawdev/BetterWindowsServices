using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Bws.Gui;

/// <summary>
/// The buttons over the list, one for each of the main actions and one for the rest. Their words never change and none of
/// them ever hides, so a hand finds them where they were. What they would do now is in their tips.
/// </summary>
internal sealed class ActionStrip : StackPanel
{
    private readonly List<(OfferedAction Action, Button Button, Icon? Picture)> _main = [];
    private readonly Button _more = new() { Content = Texts.Of("gui.action.more") };

    /// <param name="menus">The menus under two of the buttons.</param>
    /// <param name="asked">What to do with an action that opens no menu.</param>
    internal ActionStrip(ActionMenus menus, Func<OfferedAction, Task> asked)
    {
        ArgumentNullException.ThrowIfNull(menus);
        ArgumentNullException.ThrowIfNull(asked);

        Orientation = Orientation.Horizontal;
        AutomationProperties.SetName(this, Texts.Of("gui.action.strip"));

        foreach (var action in OfferedActions.Main)
        {
            var button = new Button();
            var picture = action.Picture.Length > 0 ? Faced(button, action) : null;

            if (action.Opens == ActionOpens.Settings)
            {
                button.Content = action.Word;
                button.SetResourceReference(ContentControl.ContentTemplateProperty, "WordArrow");
                button.Click += (_, _) => ActionMenus.Under(button, menus.Settings());
            }
            else
            {
                button.Click += async (_, _) => await asked(action).ConfigureAwait(true);
            }

            Put(button, action.Id, action.Word);
            _main.Add((action, button, picture));
        }

        _more.SetResourceReference(ContentControl.ContentTemplateProperty, "WordArrow");
        _more.Click += (_, _) => ActionMenus.Under(_more, menus.More());
        Put(_more, "actionMore", Texts.Of("gui.action.more"));
    }

    /// <summary>What can be done to what is picked now, and why the rest cannot.</summary>
    internal void Offer(PickedServices picked, bool rights)
    {
        foreach (var (action, button, picture) in _main)
        {
            Say(button, OfferedActions.Offer(action, picked, rights));
            picture?.SetResourceReference(Icon.ForegroundProperty, button.IsEnabled ? action.Paint : "TextDisabled");
        }

        Say(_more, OfferedActions.OfferMore(picked));
    }

    private static void Say(ButtonBase button, (bool May, string Tip) offer)
    {
        (button.IsEnabled, button.ToolTip) = offer;
        AutomationProperties.SetHelpText(button, offer.Tip);
    }

    private static Icon Faced(Button button, OfferedAction action)
    {
        var picture = new Icon { Filled = !action.Outlined };
        var word = new TextBlock { Text = action.Word };
        var face = new StackPanel { Orientation = Orientation.Horizontal };

        picture.SetResourceReference(Icon.PictureProperty, action.Picture);
        picture.SetResourceReference(Icon.SizeProperty, picture.Filled ? "IconTiny" : "IconSmall");
        word.SetResourceReference(MarginProperty, "GapBeforeWord");
        face.Children.Add(picture);
        face.Children.Add(word);
        button.Content = face;
        return picture;
    }

    private void Put(Button button, string id, string word)
    {
        AutomationProperties.SetAutomationId(button, id);
        AutomationProperties.SetName(button, word);
        button.SetResourceReference(MarginProperty, "GapBetweenButtons");
        Children.Add(button);
    }
}
