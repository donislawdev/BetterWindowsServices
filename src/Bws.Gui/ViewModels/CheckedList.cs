using Bws.Core.Querying;

namespace Bws.Gui.ViewModels;

/// <summary>
/// Which entries a check from the window is about: what the list shows, the tab and the search together, taken when
/// the check was opened. The owner's decision CK-1 of 2026-12-22 - the list is where somebody chooses, with its
/// filters and its suggestions, and a second box for the same thing would be a second place to get it wrong.
/// </summary>
internal sealed class CheckedList
{
    private const string EveryEntry = "name:any";

    /// <summary>
    /// Everything that is not a driver, by name. Read off the kinds an entry has (EntryType), and a test joins every
    /// kind with every tab, so a new kind missing here is a red test.
    /// </summary>
    private const string NotADriver = "ownProcess,sharedProcess,unknown";

    private CheckedList(string query, string words)
    {
        Query = query;
        Words = words;
        Parsed = QueryParser.Parse(query);
    }

    /// <summary>The one query that picks what the list shows - what <c>bws check --query</c> is offered with.</summary>
    internal string Query { get; }

    /// <summary>The same thing in words, for the person: "Services matching start:auto".</summary>
    internal string Words { get; }

    /// <summary>
    /// The query read as a finished one. It does not read when the search has a mistake in it - and then the list
    /// still shows the answer to an earlier search, so there is nothing a check could be about.
    /// </summary>
    internal QueryParseResult Parsed { get; }

    internal static CheckedList Of(EntryScope scope, string search)
    {
        ArgumentNullException.ThrowIfNull(search);

        return new CheckedList(Joined(scope, search), Said(scope, search.Trim()));
    }

    /// <summary>
    /// The tab and the search as one query.
    /// </summary>
    /// <remarks>
    /// <b>The drivers tab is the hard one.</b> Two values of one field are alternatives in the language, so
    /// <c>type:driver</c> beside a search for <c>type:kernelDriver</c> picks every driver - 464 instead of the 417 the
    /// list shows, measured 2026-12-22. Turning a value away narrows whatever else is there, so beside a search that
    /// asks for a type the tab is written as everything it is not.
    /// </remarks>
    private static string Joined(EntryScope scope, string search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return Scopes.QueryFor(scope) is { Length: > 0 } scoping ? scoping : EveryEntry;
        }

        var asked = search.TrimStart();

        return scope switch
        {
            EntryScope.Everything => asked,
            EntryScope.Drivers when QueryParser.Parse(asked).Query?.AsksFor(Scopes.DriverField) == true =>
                QueryMembers.With(asked, Scopes.DriverField, NotADriver, negated: true),
            _ => QueryMembers.With(asked, Scopes.DriverField, Scopes.DriverValue, negated: scope == EntryScope.Services)
        };
    }

    private static string Said(EntryScope scope, string search) => (scope, search.Length) switch
    {
        (EntryScope.Services, 0) => Texts.Of("gui.check.which.services"),
        (EntryScope.Drivers, 0) => Texts.Of("gui.check.which.drivers"),
        (EntryScope.Everything, 0) => Texts.Of("gui.check.which.all"),
        (EntryScope.Services, _) => Texts.Of("gui.check.which.servicesMatching", search),
        (EntryScope.Drivers, _) => Texts.Of("gui.check.which.driversMatching", search),
        _ => Texts.Of("gui.check.which.allMatching", search)
    };
}
