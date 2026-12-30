using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace Bws.Gui;

/// <summary>
/// Where the keyboard stands in the list: brings that row into sight, and tells a reader of the screen which one it is.
/// </summary>
internal sealed class RowPlace(RowsSheet sheet)
{
    /// <summary>Where the row the keyboard stands on is, for whatever opens beside it.</summary>
    internal Rect OfCurrent => new(
        0, (Math.Max(0, sheet.Picking.Current) * sheet.Looks.Height) - sheet.Scroll.Down, sheet.Scroll.Room.Width, sheet.Looks.Height);

    /// <summary>Another list, or the answer to another search, is read from its beginning - or from the row somebody picked in it.</summary>
    internal void FromTheTop()
    {
        if (sheet.Picking.Count > 0)
        {
            Bring(sheet.Picking.Current);
        }
        else
        {
            sheet.Scroll.To(sheet.Scroll.Across, 0);
        }
    }

    /// <summary>Moves the list just as far as it takes to see the row.</summary>
    internal void Bring(int index)
    {
        var (scroll, height) = (sheet.Scroll, sheet.Looks.Height);
        var top = index * height;

        if (index < 0)
        {
            return;
        }

        if (top < scroll.Down)
        {
            scroll.To(scroll.Across, top);
        }
        else if (top + height > scroll.Down + scroll.Room.Height)
        {
            scroll.To(scroll.Across, top + height - scroll.Room.Height);
        }
    }

    /// <summary>
    /// Picks a row somebody came to from elsewhere. It stands in the middle, with what is around it, and never half cut
    /// under the headings.
    /// </summary>
    internal void Show(EntryRow row)
    {
        if (sheet.Picking.IndexOf(row) is >= 0 and var index)
        {
            sheet.Picking.Go(index);
            sheet.Scroll.To(
                sheet.Scroll.Across,
                Math.Max(0, index - (int)(sheet.Scroll.Room.Height / sheet.Looks.Height / 2)) * sheet.Looks.Height);
        }
    }

    /// <summary>Whether what somebody did last was with the keys, and not with something that points.</summary>
    internal static bool ByKeys => InputManager.Current.MostRecentInputDevice is not (MouseDevice or StylusDevice);

    /// <summary>Moves the list sideways as far as it takes to see a column whole. The first one always stands there.</summary>
    internal void Beside(ListedColumn column)
    {
        var (scroll, shown) = (sheet.Scroll, sheet.Shown);
        var left = shown.TakeWhile(one => one != column).Sum(one => one.Shown);

        if (left > 0)
        {
            scroll.To(Math.Min(Math.Max(scroll.Across, left + column.Shown - scroll.Room.Width), left - shown[0].Shown), scroll.Down);
        }
    }

    /// <summary>The keyboard or the pointer went to a row, and a reader of the screen is told which.</summary>
    internal void Went()
    {
        Bring(sheet.Picking.Current);
        sheet.Under();

        if (sheet.IsKeyboardFocused)
        {
            Tell();
        }
    }

    /// <summary>
    /// The keyboard came to the list or left it. It always stands on a row: a list that holds it and shows no sign of it
    /// looks as if the key did nothing. Nothing is picked by that.
    /// </summary>
    /// <param name="here">Whether it came.</param>
    /// <param name="byKeys">
    /// Whether it came by the keyboard, and then the row it stands on comes into sight. A pointer brings it to a row
    /// somebody looks at, and a list that moves under the pointer puts another row there.
    /// </param>
    internal void Stand(bool here, bool byKeys = true)
    {
        if (here && sheet.Picking.Current < 0)
        {
            sheet.Picking.Look(sheet.InSight.FirstOrDefault(-1));
        }

        if (here && byKeys)
        {
            Bring(sheet.Picking.Current);
        }

        sheet.Under();

        if (here)
        {
            Tell();
        }
    }

    private void Tell()
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.AutomationFocusChanged)
            && UIElementAutomationPeer.CreatePeerForElement(sheet) is RowsPeer peer)
        {
            peer.WentTo(sheet.Picking.CurrentRow);
        }
    }
}
