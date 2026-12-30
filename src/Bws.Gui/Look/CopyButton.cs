using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Bws.Gui;

/// <summary>Somebody asked for some words to be put on the clipboard.</summary>
public sealed class CopyAsked(RoutedEvent asked, object source, string text) : RoutedEventArgs(asked, source)
{
    public string Text { get; } = text;

    /// <summary>Whether they are there now. Another program can hold the clipboard, and then they are not.</summary>
    public bool Worked { get; set; }
}

/// <summary>
/// A button that copies the words it is given, and says for a moment that it did. The window puts them on the clipboard, so
/// a refusal is said where every other one is.
/// </summary>
public sealed class CopyButton : Button
{
    public static readonly RoutedEvent AskedEvent = EventManager.RegisterRoutedEvent(
        "Asked", RoutingStrategy.Bubble, typeof(EventHandler<CopyAsked>), typeof(CopyButton));

    public static readonly DependencyProperty CopiesProperty =
        DependencyProperty.Register(nameof(Copies), typeof(string), typeof(CopyButton), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DoneProperty =
        DependencyProperty.Register(nameof(Done), typeof(bool), typeof(CopyButton), new PropertyMetadata(false));

    /// <summary>Long enough to be seen, and gone before the button is wanted again.</summary>
    private static readonly TimeSpan Seen = TimeSpan.FromSeconds(1.5);

    private readonly DispatcherTimer _seen = new() { Interval = Seen };

    public CopyButton()
    {
        _seen.Tick += (_, _) => Rest();
        Unloaded += (_, _) => Rest();
    }

    /// <summary>The words it copies.</summary>
    public string Copies
    {
        get => (string)GetValue(CopiesProperty);
        set => SetValue(CopiesProperty, value);
    }

    /// <summary>They were copied a moment ago.</summary>
    public bool Done
    {
        get => (bool)GetValue(DoneProperty);
        set => SetValue(DoneProperty, value);
    }

    protected override void OnClick()
    {
        base.OnClick();

        var asked = new CopyAsked(AskedEvent, this, Copies);
        RaiseEvent(asked);
        if (!asked.Worked)
        {
            return;
        }

        Done = true;
        _seen.Stop();
        _seen.Start();
        UIElementAutomationPeer.CreatePeerForElement(this)?.RaiseNotificationEvent(
            AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.MostRecent, Texts.Of("gui.plan.copied"), "copied");
    }

    private void Rest()
    {
        _seen.Stop();
        Done = false;
    }
}
