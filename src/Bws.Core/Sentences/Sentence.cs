namespace Bws.Core.Sentences;

/// <summary>
/// Which sentence an answer calls for, and the facts that fill it, in the order of its holes.
///
/// <b>The words are not here.</b> The window and the command line each look <paramref name="Name"/> up in a language
/// file of their own, so the two can say one thing differently. What they share is the choice, because which facts
/// belong to which answer is true of the answer and not of the place it is shown in.
///
/// <b>Every file of this folder chooses names, and each name is a literal where it is chosen</b> - in a <c>new</c> or a
/// <c>Say</c>. That is what lets a test read them and ask both language files for words.
/// </summary>
/// <param name="Name">
/// The key both language files know the sentence by, without the first part that says whose file it is.
/// </param>
/// <param name="Facts">What stands in the sentence's holes.</param>
public sealed record Sentence(string Name, params object[] Facts);
