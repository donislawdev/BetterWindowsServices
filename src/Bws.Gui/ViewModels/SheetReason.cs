namespace Bws.Gui.ViewModels;

/// <summary>
/// Why a plan sheet is open, when the press alone does not say it: a stop that failed, a card on the Tools page, or an
/// AI assistant that asked. It stays with the sheet when an offer on it is taken or a form under it asks again.
/// </summary>
internal sealed class SheetReason(string text)
{
    /// <summary>What the sheet says before everything else.</summary>
    internal string Text => text;

    /// <summary>
    /// Whether the sheet came up by itself a moment ago, over a list somebody may just be clicking in - the button of
    /// the sheet is off meanwhile, because a click that was meant for the list may not carry a plan out (ProposalDoor).
    /// </summary>
    internal bool JustArrived { get; private set; }

    /// <summary>What the sheet does when that changes. One sheet at a time shows a reason, so there is one to tell.</summary>
    internal Action? Changed { get; set; }

    internal void Arrived(bool justNow)
    {
        JustArrived = justNow;
        Changed?.Invoke();
    }

    /// <summary>A sentence of the sheet after the reason, where there is one.</summary>
    internal static string Before(SheetReason? reason, string sentence) =>
        reason is null ? sentence : Texts.Of("gui.plan.notice.because", reason.Text, sentence);
}
