namespace Bws.Core;

/// <summary>
/// Which sentence an answer calls for, and the facts that fill it, in the order of its holes.
///
/// <b>The words are not here.</b> The window and the command line each look <paramref name="Name"/> up in a language
/// file of their own, so the two can say one thing differently. What they share is the choice, because which facts
/// belong to which answer is true of the answer and not of the place it is shown in.
/// </summary>
/// <param name="Name">The last part of the key both language files know the sentence by.</param>
/// <param name="Facts">What stands in the sentence's holes.</param>
public sealed record Sentence(string Name, params object[] Facts);
