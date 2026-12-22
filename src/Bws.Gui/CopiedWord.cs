using System.Windows.Controls;
using System.Windows.Threading;

namespace Bws.Gui;

/// <summary>
/// Turns one copy button into "Copied" and back again - the plan sheet's commands, and since 2026-12-22 the command
/// under a check.
///
/// <b>The clipboard says nothing when it works, so the button has to.</b> Without a word,
/// somebody who is not sure whether the press landed presses it again - which is harmless here
/// and is exactly the doubt this removes.
///
/// <b>It is said even when the copy failed, and that is deliberate rather than sloppy.</b> A
/// refusal puts a sentence in the status line, which is louder than this and says more - two
/// reports of one failure in two places would read as two failures.
/// </summary>
internal static class CopiedWord
{
    internal static void SaySoOn(Button pressed)
    {
        ArgumentNullException.ThrowIfNull(pressed);

        // THE WORD IT HAD, NOT A FIXED KEY, since 2026-09-16: the button over a whole section says
        // "Copy all" and the one beside a line says "Copy", and both come here.
        var settled = pressed.Content;

        // AND THE WIDTH IT HAD. The style floors the width at the wider of the two short words, and
        // "Copy all" is wider than "Copied" - so without this the button would shrink under the
        // pointer when its word changed, which is GUI rule 3 broken by a press. Frozen at what it
        // measured rather than at a token per button, because the next copy button would need a
        // token of its own and the rule is one for all of them.
        pressed.MinWidth = Math.Max(pressed.MinWidth, pressed.ActualWidth);
        pressed.Content = pressed.TryFindResource("gui.plan.copied");

        var clock = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };

        clock.Tick += (_, _) =>
        {
            clock.Stop();

            // ONLY IF NOTHING ELSE HAS TOUCHED IT. An ItemsControl recycles nothing here, but the
            // panel can close and reopen inside two seconds, and putting a word back onto a button
            // that now belongs to a different command is the kind of fault nobody would look for.
            if (ReferenceEquals(pressed.Content, pressed.TryFindResource("gui.plan.copied")))
            {
                pressed.Content = settled;
            }
        };

        clock.Start();
    }
}
