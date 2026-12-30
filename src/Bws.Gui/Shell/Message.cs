using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace Bws.Gui;

public enum MessageLevel
{
    Warning,
    Done,
    Problem,
}

/// <summary>
/// One thing the window has to say, in the same shape wherever it stands: over the page, under the search box, along the
/// bottom. It takes room of its own and never lies over anything. Without a sentence it is not there at all.
///
/// <b>Good news leaves by itself, bad news does not.</b> A sentence about something done goes after a few seconds, unless
/// somebody points at it or stands in it, because it answers a question they no longer have. A problem stays until it is
/// closed or the person does something else.
/// </summary>
[TemplatePart(Name = Act, Type = typeof(ButtonBase))]
[TemplatePart(Name = Close, Type = typeof(ButtonBase))]
public sealed class Message : Control
{
    public static readonly DependencyProperty LevelProperty = Of(nameof(Level), MessageLevel.Warning);

    public static readonly DependencyProperty TextProperty = Of(nameof(Text), string.Empty);

    /// <summary>The reason, or what is true meanwhile. A second, quieter line.</summary>
    public static readonly DependencyProperty MoreProperty = Of(nameof(More), string.Empty);

    /// <summary>What the one button says. No words, no button.</summary>
    public static readonly DependencyProperty ActionProperty = Of(nameof(Action), string.Empty);

    /// <summary>What pointing at the button says.</summary>
    public static readonly DependencyProperty TipProperty = Of<string?>(nameof(Tip), null);

    public static readonly DependencyProperty ClosesProperty = Of(nameof(Closes), false);

    /// <summary>Whether it lies along the bottom of the page and not inside it.</summary>
    public static readonly DependencyProperty AtTheBottomProperty = Of(nameof(AtTheBottom), false);

    private const string Act = "PART_Act";

    private const string Close = "PART_Close";

    /// <summary>Long enough to read two sentences twice.</summary>
    private static readonly TimeSpan Enough = TimeSpan.FromSeconds(8);

    private readonly DispatcherTimer _enough = new() { Interval = Enough };

    public Message()
    {
        _enough.Tick += (_, _) =>
        {
            if (!IsMouseOver && !IsKeyboardFocusWithin)
            {
                PutAway();
            }
        };
    }

    public MessageLevel Level
    {
        get => (MessageLevel)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string More
    {
        get => (string)GetValue(MoreProperty);
        set => SetValue(MoreProperty, value);
    }

    public string Action
    {
        get => (string)GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }

    public string? Tip
    {
        get => (string?)GetValue(TipProperty);
        set => SetValue(TipProperty, value);
    }

    public bool Closes
    {
        get => (bool)GetValue(ClosesProperty);
        set => SetValue(ClosesProperty, value);
    }

    public bool AtTheBottom
    {
        get => (bool)GetValue(AtTheBottomProperty);
        set => SetValue(AtTheBottomProperty, value);
    }

    /// <summary>The button was pressed.</summary>
    internal Action? Asked { get; set; }

    /// <summary>It was closed, or it was good news and its time is over. Whoever put the sentence here takes it back.</summary>
    internal Action? Gone { get; set; }

    /// <summary>Whether it will leave without being closed.</summary>
    internal bool Leaves => _enough.IsEnabled;

    /// <summary>What closing it does. The clock does the same.</summary>
    internal void PutAway()
    {
        _enough.Stop();
        Gone?.Invoke();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (GetTemplateChild(Act) is ButtonBase act)
        {
            act.Click += (_, _) => Asked?.Invoke();
        }

        if (GetTemplateChild(Close) is ButtonBase close)
        {
            close.Click += (_, _) => PutAway();
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Spoken(this);

    private static DependencyProperty Of<T>(string name, T at) =>
        DependencyProperty.Register(name, typeof(T), typeof(Message), new PropertyMetadata(at, (on, e) => ((Message)on).Changed(e.Property)));

    private void Changed(DependencyProperty what)
    {
        _enough.Stop();

        if (Text.Length == 0)
        {
            return;
        }

        if (Closes && Level == MessageLevel.Done)
        {
            _enough.Start();
        }

        if (what == TextProperty)
        {
            // After everything else about this message has been set, so that the reason is read out with it.
            _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, Announce);
        }
    }

    /// <summary>For somebody who hears the window. A strip that appeared is something they would never come across.</summary>
    private void Announce()
    {
        if (Text.Length > 0 && UIElementAutomationPeer.CreatePeerForElement(this) is { } peer)
        {
            peer.RaiseNotificationEvent(
                Level == MessageLevel.Done ? AutomationNotificationKind.ActionCompleted : AutomationNotificationKind.Other,
                AutomationNotificationProcessing.MostRecent,
                peer.GetName(),
                "message");
        }
    }

    private sealed class Spoken(Message message) : FrameworkElementAutomationPeer(message)
    {
        protected override string GetClassNameCore() => nameof(Message);

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

        protected override string GetNameCore() => message.More.Length == 0 ? message.Text : message.Text + " " + message.More;
    }
}
