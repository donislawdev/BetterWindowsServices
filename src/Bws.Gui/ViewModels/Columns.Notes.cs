using System.Buffers;
using Bws.Core;

namespace Bws.Gui.ViewModels;

/// <summary>
/// THE TAGS AND THE NOTE AN ADMINISTRATOR PINNED TO AN ENTRY, TWO COLUMNS AND ONE HEADING - backlog 556 part C,
/// 2026-12-02. They come from the tags and notes file of this machine rather than from the manager (NotedCatalog
/// puts them into every entry as it is listed), so neither declares a family: there is nothing to read later.
///
/// <b>Off until somebody turns them on</b>, like every column the list does not need at a glance - on a machine
/// nobody tagged they would be two empty columns. The details panel shows both under their heading for every
/// entry, which is where a note such as "restart only after 22:00" is read before an action.
///
/// <b>Its own file from the first day</b>, the reason Columns.Recovery.cs gives: the catalogue in Columns.cs
/// stands near its size ceiling, and these two are one subject.
/// </summary>
internal static partial class Columns
{
    /// <summary>The two, tags first - the one the search box asks about. A method for the reason RecoveryColumns gives.</summary>
    private static Column[] NotesColumns() =>
    [
        new Column
        {
            Id = "tags",
            LabelKey = "gui.column.tags",
            WidthKey = "ColumnTags",
            Face = ColumnFace.Text,
            ShownAtFirst = false,

            // Every tag through Printable, as the command line prints them: the file is read as it is, and a
            // file somebody edited by hand can hold what a tag typed here never could.
            Reads = entry => CellFaces.Say(entry.Tags, TagWords)
        },
        new Column
        {
            Id = "note",
            LabelKey = "gui.column.note",
            WidthKey = "ColumnNote",

            // PROSE, like the description: one line in the list (the list draws every written cell through OneLine),
            // the whole of it, line breaks and all, under its label in the panel.
            Face = ColumnFace.Prose,
            ShownAtFirst = false,
            Reads = entry => CellFaces.Say(entry.Note, NoteWords)
        }
    ];

    /// <summary>The tags as one cell, each through Printable, with the separator a list cell uses in this language.</summary>
    internal static string TagWords(IReadOnlyList<string> tags) =>
        string.Join(Texts.Of("gui.cell.list.separator"), tags.Select(Printable.Of));

    /// <summary>
    /// A note as it is shown: its own line breaks kept - a note may say two things - and every other character
    /// that moves text or reorders it written out by Printable, one line at a time. A tab is a space here, because
    /// a cell has no tab stops to honour and Printable would write it out as a code point.
    /// </summary>
    internal static string NoteWords(string note) =>
        string.Join('\n', note.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')
            .Select(line => Printable.Of(line.Replace('\t', ' ').TrimEnd('\r'))));

    /// <summary>
    /// A cell's words on one line: every line break written as the separator this language puts between lines, and
    /// blank lines dropped. A text block breaks a line at each of these characters whatever its wrapping says, so a
    /// note of two lines made its row twice as tall as its neighbours, and a copied field of two lines started a new
    /// row of a spreadsheet halfway through its value. The panel keeps the breaks - it is where the whole note is read.
    /// </summary>
    internal static string OneLine(string text) =>
        text.AsSpan().IndexOfAny(LineBreaks) < 0
            ? text
            : string.Join(
                Texts.Of("gui.cell.lineBreak"),
                text.Split(LineEnds, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    /// <summary>What a text block breaks a line at: line feed, carriage return, and the line and paragraph separators.</summary>
    private static readonly SearchValues<char> LineBreaks = SearchValues.Create(['\n', '\r', (char)0x2028, (char)0x2029]);

    /// <summary>The same as split points, the pair first so a Windows line end is one break and not two.</summary>
    private static readonly string[] LineEnds = ["\r\n", "\n", "\r", ((char)0x2028).ToString(), ((char)0x2029).ToString()];
}
