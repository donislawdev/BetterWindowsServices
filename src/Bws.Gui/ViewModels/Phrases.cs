using Bws.Core.Sentences;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The phrases the core puts together, said in the window's own words and language. The command line has a class of the
/// same name and a language file of its own, so the two can word one thing differently and never disagree about what it
/// is.
/// </summary>
internal static class Phrases
{
    internal static readonly RecoveryPhrases Recovery = new(Texts.Said);

    internal static readonly ComingBackPhrases ComingBack = new(Texts.Said);

    internal static readonly SignaturePhrases Signature = new(Texts.Said);

    internal static readonly TriggerPhrases Trigger = new(Texts.Said);
}
