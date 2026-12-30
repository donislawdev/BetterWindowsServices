namespace Bws.Screens;

/// <summary>
/// What stands in the middle of a list with no rows: what happened, why, and the ways out as presses.
///
/// <b>Never a sentence that tells a person which key to press</b>, which is what the window of 0.7.0 did: a way out that
/// has to be remembered is a way out most people do not take.
/// </summary>
/// <param name="What">What happened, in a few words.</param>
/// <param name="Why">What Windows said about it, when it said anything.</param>
/// <param name="Reading">The list is on its way, so nothing here is an answer yet.</param>
/// <param name="Again">Whether reading the machine again is a way out.</param>
/// <param name="Clears">Whether emptying the search is a way out.</param>
/// <param name="Elsewhere">The words that lead to the other list, where the same search finds something. Empty when it does not.</param>
public sealed record EmptyList(string What, string Why, bool Reading, bool Again, bool Clears, string Elsewhere)
{
    /// <summary>Before the first answer. A page is made with this, because it is on screen before anybody asked the machine.</summary>
    internal static EmptyList Loading() => Saying(Texts.Of("gui.empty.loading")) with { Reading = true };

    /// <summary>Null while there are rows.</summary>
    /// <param name="says">What the list says about itself.</param>
    /// <param name="scope">Which list is empty.</param>
    /// <param name="elsewhere">How many entries of the other list the same search finds. Asked only when it matters.</param>
    internal static EmptyList? Of(Says says, EntryScope scope, Func<int> elsewhere)
    {
        ArgumentNullException.ThrowIfNull(says);
        ArgumentNullException.ThrowIfNull(elsewhere);

        return says.Face switch
        {
            ListFace.Rows => null,
            ListFace.Loading => Loading(),
            ListFace.Failed => Saying(Texts.Of("gui.empty.unread")) with { Why = says.Status, Again = true },
            ListFace.NothingMatched or ListFace.AskedElsewhere =>
                Saying(says.ListMessage) with { Clears = true, Elsewhere = Leading(scope, elsewhere) },
            _ => Saying(says.ListMessage) with { Again = true }
        };
    }

    private static EmptyList Saying(string what) => new(what, string.Empty, false, false, false, string.Empty);

    private static string Leading(EntryScope scope, Func<int> elsewhere)
    {
        if (scope == EntryScope.Everything || elsewhere() is not (> 0 and var found))
        {
            return string.Empty;
        }

        return (scope, found) switch
        {
            (EntryScope.Drivers, 1) => Texts.Of("gui.empty.elsewhere.services.one", found),
            (EntryScope.Drivers, _) => Texts.Of("gui.empty.elsewhere.services.many", found),
            (_, 1) => Texts.Of("gui.empty.elsewhere.drivers.one", found),
            _ => Texts.Of("gui.empty.elsewhere.drivers.many", found)
        };
    }
}
