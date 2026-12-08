using System.Globalization;
using Bws.Core.Querying;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The sheet that saves a search, in the states the component catalogue shows it in (GUI rule 4) - backlog 556
/// part b, decision D14. Built through the sheet's own Open and Name, the way the window builds it, so a state
/// here cannot be one the sheet never reaches - and a search the sheet would refuse to open over is a broken
/// catalogue rather than a quietly empty cell.
/// </summary>
internal static class SavingSearchSpecimens
{
    /// <summary>The searches kept already, in the order they were saved.</summary>
    private static readonly SavedQuery[] Kept =
    [
        new("Stopped automatic", "status:stopped start:automatic"),
        new("Print", "name:spooler"),
    ];

    /// <summary>A new search with a name typed - the main button says Save and is on.</summary>
    internal static SavingSearch Typed() => Named(Over(Kept, "status:running type:driver"), "Running drivers");

    /// <summary>Just opened over a search not saved yet - no name, the main button off and nothing said about it.</summary>
    internal static SavingSearch Opened() => Over(Kept, "status:running type:driver");

    /// <summary>A name over the limit - the box red and the sentence under it saying how long a name may be.</summary>
    internal static SavingSearch TooLong() => Named(Opened(), new string('n', SavedQueries.LongestName + 1));

    /// <summary>The search in the box is saved already under the same name - the note says so and the button is off.</summary>
    internal static SavingSearch Already() => Over(Kept, "name:spooler");

    /// <summary>The list holds as many as are kept - said the moment the sheet opens, because no name can fix it.</summary>
    internal static SavingSearch Full()
    {
        SavedQuery[] full =
            [.. Enumerable.Range(1, SavedQueries.MostKept).Select(number => new SavedQuery("Search " + number.ToString("00", CultureInfo.InvariantCulture), "name:spooler"))];

        return Over(full, "status:running type:driver");
    }

    /// <summary>
    /// The longest name a search may have, taken by another search, over a query long enough to wrap - the main
    /// button says Replace, and the note under the name repeats the query it replaces.
    ///
    /// <b>Five terms rather than the 500 characters a search may hold.</b> A view on the catalogue is cut at
    /// HeightCatalogueTall, and a longer query only adds lines to its own row while pushing the note's end and
    /// both buttons under the cut - photographed so on 2026-12-07 with twenty terms.
    /// </summary>
    internal static SavingSearch Longest()
    {
        var name = new string('W', SavedQueries.LongestName);
        var query = string.Join(' ', Enumerable.Range(1, 5).Select(number => "name:vendor-agent-" + number.ToString("00", CultureInfo.InvariantCulture) + "*"));

        return Named(Over([.. Kept, new SavedQuery(name, "status:stopped start:automatic type:driver")], query), name);
    }

    private static SavingSearch Named(SavingSearch sheet, string name)
    {
        sheet.Name = name;

        return sheet;
    }

    private static SavingSearch Over(IReadOnlyList<SavedQuery> kept, string query)
    {
        var sheet = new SavingSearch { Kept = () => kept };

        return sheet.Open(query)
            ? sheet
            : throw new InvalidOperationException("The catalogue asked the save sheet to open over a search it refuses: " + query);
    }
}
