using System.Text;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The driver check as a file somebody can open in a spreadsheet - the change history's export with a check in it
/// (<see cref="HistoryExporting"/>), for the same reasons: the sentences first, because a table without them claims
/// more than the check knows, then which lines the table shows, then the table as it stands on screen.
///
/// <b>The driver package is a column of its own</b>, where the screen names it only for a file no entry runs: its
/// name is what <c>pnputil</c> takes to remove a driver.
/// </summary>
internal static class MemoryIntegrityExporting
{
    /// <summary>The name the save dialog offers.</summary>
    internal static string FileName() => Texts.Of("gui.memoryIntegrity.export.name") + ".csv";

    /// <summary>The whole answer as it stands on screen, as comma separated values.</summary>
    internal static string AsCsv(
        MemoryIntegrityAnswer answer, MemoryIntegrityFilter filter, IReadOnlyList<CheckedDriverRow> rows, string separator)
    {
        var text = new StringBuilder();

        foreach (var sentence in Sentences(answer, filter))
        {
            Exporting.Line(text, [sentence], separator);
        }

        text.Append("\r\n");

        Exporting.Line(
            text,
            [
                Texts.Of("gui.memoryIntegrity.column.result"),
                Texts.Of("gui.memoryIntegrity.column.driver"),
                Texts.Of("gui.memoryIntegrity.column.why"),
                Texts.Of("gui.memoryIntegrity.column.entry"),
                Texts.Of("gui.memoryIntegrity.column.package"),
                Texts.Of("gui.column.publisher"),
                Texts.Of("gui.column.fileVersion"),
                Texts.Of("gui.memoryIntegrity.column.file")
            ],
            separator);

        foreach (var row in rows)
        {
            Exporting.Line(
                text,
                [row.Result, row.Driver, row.Why, row.Entry, row.Package, row.Publisher, row.Version, row.File],
                separator);
        }

        return text.ToString();
    }

    /// <summary>What the window says once the file is written.</summary>
    internal static string Done(int lines, string file) =>
        lines == 1
            ? Texts.Of("gui.memoryIntegrity.export.done.one", lines, file)
            : Texts.Of("gui.memoryIntegrity.export.done.many", lines, file);

    private static IEnumerable<string> Sentences(MemoryIntegrityAnswer answer, MemoryIntegrityFilter filter)
    {
        yield return Texts.Of("gui.memoryIntegrity.title");
        yield return Texts.Of("gui.memoryIntegrity.checkedAt", HistoryWords.Exact(answer.At));
        yield return answer.Verdict;
        yield return answer.State;

        foreach (var note in answer.Notes)
        {
            yield return note;
        }

        yield return filter.Button;

        if (RowSearch.Words(filter.SearchText) is { Length: > 0 } words)
        {
            yield return Texts.Of("gui.memoryIntegrity.export.searched", RowSearch.Typed(words));
        }

        if (filter.Showing is { Length: > 0 } showing)
        {
            yield return showing;
        }
    }
}
