using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Bws.Gui;

/// <summary>
/// Carries one copy button's command to the clipboard, and turns the button into "Copied" or "Not copied" for a
/// moment - the plan sheet's commands, and the command under a check.
///
/// <b>The clipboard says nothing when it works, so the button has to.</b> Without a word,
/// somebody who is not sure whether the press landed presses it again - which is harmless here
/// and is exactly the doubt this removes.
///
/// <b>And when it does not work, the button says that.</b> Why it did not is in the status line, but an open plan
/// covers that line, and a button saying "Copied" over a clipboard that still holds the last thing is how the wrong
/// command gets pasted into a terminal.
/// </summary>
internal static class CopiedWord
{
    /// <summary>What gives a button its own word back, for each button that is saying how a copy went.</summary>
    private static readonly ConditionalWeakTable<Button, Action> Saying = [];

    /// <param name="sheet">The view the button stands in.</param>
    /// <param name="e">The press, bubbled up from the button with the command on it.</param>
    /// <param name="request">Whoever owns the clipboard.</param>
    internal static void Ask(object sheet, RoutedEventArgs e, EventHandler<PlanView.CommandAsked>? request)
    {
        if (e.OriginalSource is not Button { Tag: string command } pressed)
        {
            return;
        }

        var asked = new PlanView.CommandAsked(command);

        request?.Invoke(sheet, asked);
        SaySoOn(pressed, asked.Copied);
    }

    private static void SaySoOn(Button pressed, bool copied)
    {
        var word = copied ? pressed.TryFindResource("gui.plan.copied") : pressed.TryFindResource("gui.plan.notCopied");

        // A second press while the button still says how the first one went. Its own word comes back first, or the
        // answer to the first press would be taken for it and stay there for good.
        if (Saying.TryGetValue(pressed, out var settle))
        {
            settle();
        }

        // THE WORD IT HAD, NOT A FIXED KEY, since 2026-09-16: the button over a whole section says
        // "Copy all" and the one beside a line says "Copy", and both come here.
        var settled = pressed.Content;

        // AND THE WIDTH IT HAD. The style floors the width at the wider of the two short words, and
        // "Copy all" is wider than "Copied" - so without this the button would shrink under the
        // pointer when its word changed, which is GUI rule 3 broken by a press. Frozen at what it
        // measured rather than at a token per button, because the next copy button would need a
        // token of its own and the rule is one for all of them.
        pressed.MinWidth = Math.Max(pressed.MinWidth, pressed.ActualWidth);
        pressed.Content = word;

        var clock = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };

        void Settle()
        {
            clock.Stop();
            _ = Saying.Remove(pressed);

            // ONLY IF NOTHING ELSE HAS TOUCHED IT. An ItemsControl recycles nothing here, but the
            // panel can close and reopen inside two seconds, and putting a word back onto a button
            // that now belongs to a different command is the kind of fault nobody would look for.
            if (ReferenceEquals(pressed.Content, word))
            {
                pressed.Content = settled;
            }
        }

        clock.Tick += (_, _) => Settle();
        Saying.Add(pressed, Settle);
        clock.Start();
    }
}
