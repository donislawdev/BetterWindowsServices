using System.Windows.Controls;

namespace Bws.Gui;

/// <summary>
/// How this window hears that somebody is moving the list. What that means is <see cref="MachineWatch.Moved"/>.
/// </summary>
public partial class MainWindow
{
    /// <summary>
    /// ScrollChanged rather than the wheel, because a wheel is one of four ways this list moves - the bar, the keyboard
    /// and bringing a row into view are the others, and all of them arrive here. ScrollViewer.ScrollChanged is a BUBBLING
    /// event, so one handler on the grid sees the scroller inside it.
    /// </summary>
    private void HoldWhileScrolling() => Entries.AddHandler(
        ScrollViewer.ScrollChangedEvent,
        new ScrollChangedEventHandler((_, moved) => Moved(moved.VerticalChange, moved.HorizontalChange)),
        handledEventsToo: true);

    /// <summary>Whether the list is being left alone right now because somebody is moving it.</summary>
    internal bool HoldingForScroll => _watch.HoldingForScroll;

    /// <summary>The list moved by this much. Apart from the handler, because its event cannot be built by a test.</summary>
    internal void Moved(double vertical, double horizontal) => _watch.Moved(vertical, horizontal);
}
