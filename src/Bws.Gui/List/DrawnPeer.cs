using System.Windows;
using System.Windows.Automation.Peers;

namespace Bws.Gui;

/// <summary>
/// Something in the list that a reader of the screen should find, although it is a drawing and no control. Everything a
/// drawn thing has nothing to say about is answered here, once.
/// </summary>
internal abstract class DrawnPeer : AutomationPeer
{
    protected override string GetAcceleratorKeyCore() => string.Empty;

    protected override string GetAccessKeyCore() => string.Empty;

    protected override string GetHelpTextCore() => string.Empty;

    protected override string GetItemStatusCore() => string.Empty;

    protected override string GetItemTypeCore() => string.Empty;

    protected override AutomationPeer? GetLabeledByCore() => null;

    protected override AutomationOrientation GetOrientationCore() => AutomationOrientation.None;

    protected override bool IsContentElementCore() => true;

    protected override bool IsControlElementCore() => true;

    protected override bool IsEnabledCore() => true;

    protected override bool IsPasswordCore() => false;

    protected override bool IsRequiredForFormCore() => false;

    protected override bool HasKeyboardFocusCore() => false;

    protected override bool IsKeyboardFocusableCore() => false;

    protected override void SetFocusCore()
    {
        // A cell takes no keyboard. Its row does, and says so for itself.
    }

    /// <summary>Near its left edge, where there always is something of it.</summary>
    protected override Point GetClickablePointCore()
    {
        var at = GetBoundingRectangleCore();

        return at.IsEmpty ? default : new Point(at.X + Math.Min(20, at.Width / 2), at.Y + (at.Height / 2));
    }
}
