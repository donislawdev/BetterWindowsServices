using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;

namespace Bws.Gui.Tests;

/// <summary>The line that says what happened, and the small button that copies.</summary>
public sealed class MessageTests
{
    /// <summary>What went well leaves by itself. What failed or is still missing stays until somebody has seen it.</summary>
    [Fact]
    public void Only_a_success_leaves_by_itself()
    {
        var (host, message) = LookHost.Of(() => new Message { Closes = true });

        using (host)
        {
            Assert.False(Leaves(MessageLevel.Done, string.Empty));
            Assert.True(Leaves(MessageLevel.Done, "Stopped."));
            Assert.False(Leaves(MessageLevel.Problem, "It would not stop."));
            Assert.False(Leaves(MessageLevel.Warning, "No rights."));

            // One that has no cross has nothing to leave through either.
            WpfHost.On(() => message.Closes = false);
            Assert.False(Leaves(MessageLevel.Done, "Started."));
        }

        bool Leaves(MessageLevel level, string text) => WpfHost.On(() =>
        {
            (message.Level, message.Text) = (level, text);

            return message.Leaves;
        });
    }

    [Fact]
    public void The_cross_and_the_action_reach_who_asked()
    {
        var (gone, asked) = (0, 0);
        var (host, message) = LookHost.Of(() => new Message
        {
            Closes = true, Level = MessageLevel.Problem, Text = "It would not stop.", More = "Another service needs it.", Action = "Show",
        });

        using (host)
        {
            WpfHost.On(() =>
            {
                (message.Gone, message.Asked) = (() => gone++, () => asked++);
                Buttons().ForEach(OpenShell.Press);
            });

            Assert.Equal((1, 1), (gone, asked));
            Assert.Equal("It would not stop. Another service needs it.", WpfHost.On(() => UIElementAutomationPeer.CreatePeerForElement(message).GetName()));

            // Without an action there is no button for one.
            WpfHost.On(() => message.Action = string.Empty);
            WpfHost.Settled();
            Assert.Single(WpfHost.On(Buttons));
        }

        List<ButtonBase> Buttons() => [.. OpenShell.Under(message).OfType<ButtonBase>().Where(button => button.IsVisible)];
    }

    /// <summary>The tick after a copy is a promise that the text is in the clipboard, so a copy that failed shows none.</summary>
    [Fact]
    public void A_copy_shows_a_tick_only_when_it_worked_and_only_for_a_moment()
    {
        var works = false;
        List<string> asked = [];
        var (host, button) = LookHost.Of(() =>
        {
            var made = new CopyButton { Copies = "Spooler" };
            made.AddHandler(CopyButton.AskedEvent, new EventHandler<CopyAsked>((_, copy) =>
            {
                asked.Add(copy.Text);
                copy.Worked = works;
            }));

            return made;
        });

        using (host)
        {
            Assert.False(Pressed());

            works = true;
            Assert.True(Pressed());
            Assert.Equal(["Spooler", "Spooler"], asked);

            WpfHost.Until(() => !button.Done, "the tick is gone");
        }

        bool Pressed() => WpfHost.On(() =>
        {
            ((System.Windows.Automation.Provider.IInvokeProvider)UIElementAutomationPeer.CreatePeerForElement(button).GetPattern(PatternInterface.Invoke)).Invoke();
            button.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);

            return button.Done;
        });
    }
}
