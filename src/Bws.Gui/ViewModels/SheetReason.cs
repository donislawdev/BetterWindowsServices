using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>
/// Why a plan sheet is open, when the press alone does not say it: a stop that failed, a card on the Tools page, or an
/// AI assistant that asked. It stays with the sheet when an offer on it is taken or a form under it asks again.
/// </summary>
/// <param name="words">
/// The reason in words, for the plan on the sheet - or for none, while a form waits for its first one. Asked again for
/// every plan that takes the place of the last, because an offer taken adds steps the first words said nothing about.
/// </param>
internal sealed class SheetReason(Func<BulkPlan?, string> words)
{
    /// <summary>A reason that has nothing to do with what is in the plan.</summary>
    internal SheetReason(string text)
        : this(_ => text)
    {
    }

    /// <summary>What the sheet says before everything else.</summary>
    internal string Text => words(On);

    /// <summary>The plan it stands over now, handed over by the sheet.</summary>
    internal BulkPlan? On { get; set; }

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
