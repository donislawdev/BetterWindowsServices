using System.Globalization;
using System.Text;
using Bws.Core;

namespace Bws.Cli;

/// <summary>
/// The human readable shape of a listing.
///
/// One rule drives every choice here: a cell must never let "there is nothing" and
/// "I was not allowed to look" render the same way. An empty cell means the first.
/// Refusal says so out loud.
/// </summary>
internal static class ListingTable
{
    private const string Nothing = "";

    /// <remarks>
    /// <b>THE DESCRIPTION IS DELIBERATELY NOT A COLUMN HERE, and it is in <c>--json</c>.</b> It
    /// arrived on 2026-08-12 and every other field of a listing reached both outputs, so the
    /// absence needs its reason written down rather than left to look like an oversight.
    ///
    /// A description is prose, not a label. The longest one measured on this machine is 1251
    /// characters and two contain a newline, against a table whose seven columns share the width
    /// of a terminal - so a column for it either takes the room the other seven need or shows
    /// four words and an ellipsis on every row. The window can offer it as a column somebody
    /// turns on and drags wider, and a machine reading <c>--json</c> gets the whole thing. A
    /// terminal table is the one surface where it cannot be either.
    ///
    /// <b>It is still reachable from here</b>, which is what makes this a choice about layout
    /// rather than about the data: <c>--query description:printer</c> narrows the listing by it,
    /// and <c>--query description:none</c> finds the 384 entries of 819 that have none.
    /// </remarks>
    internal static string Render(IReadOnlyList<ScmEntry> entries)
    {
        // The signature column appears only when there is something in it, and the answer
        // comes from the entries rather than from a switch somebody passed. Reading it off
        // the data is what stops the header and the cells from ever disagreeing: a column
        // shown because a flag was set, over entries nobody actually read, would be a row
        // of blanks that looks like a row of "unsigned".
        var signed = entries.Any(entry => entry.Signature.Outcome != ReadOutcome.NotRead);

        // Same rule, same reason: the column is there because the data is, never because a
        // switch was passed. --memory turns the reading on and the column follows from that,
        // so there is no arrangement in which the header appears over cells nobody filled.
        var measured = entries.Any(entry => entry.Memory.Outcome != ReadOutcome.NotRead);

        var rows = new List<string[]>(entries.Count + 1);
        rows.Add(Row(
        [
            Texts.Of("cli.column.name"),
            Texts.Of("cli.column.displayName"),
            Texts.Of("cli.column.type"),
            Texts.Of("cli.column.status"),
            Texts.Of("cli.column.startType"),
            Texts.Of("cli.column.account"),
            Texts.Of("cli.column.processId")
        ], signed ? Texts.Of("cli.column.signature") : null, measured ? Texts.Of("cli.column.memory") : null));

        foreach (var entry in entries)
        {
            rows.Add(Row(
            [
                entry.ServiceName,

                // The rule rather than the raw value, for the reason ServiceDisplayName carries:
                // two entries hand back an indirection nobody resolved instead of a label.
                ServiceDisplayName.Of(entry.DisplayName, entry.ServiceName),
                entry.EntryType.ToString(),
                StatusWords.Of(entry.Status),
                StartCell(entry),
                Cell(entry.Account, value => value),
                Cell(entry.ProcessId, value => value.ToString(CultureInfo.InvariantCulture))
            ], signed ? SignatureCell(entry) : null, measured ? MemoryCell(entry) : null));
        }

        return Layout(rows);
    }

    /// <remarks>
    /// <b>Every cell through <see cref="Printable"/>, since 2026-10-05</b> (stability report C-4).
    /// Cells are the one thing this tool prints that does not go through a sentence, so the door in
    /// Texts does not reach them - and a tab or a line break in a display name is exactly what turns
    /// one row into two. Before the widths are counted, so a column is as wide as what is shown.
    /// </remarks>
    private static string[] Row(string[] cells, params string?[] extras) =>
        [.. cells.Concat(extras.Where(extra => extra is not null).Select(extra => extra!)).Select(Printable.Of)];

    /// <summary>
    /// What the entry's process is holding, and how many entries that answer covers.
    ///
    /// The working set rather than the commit, because it is the number a person can check
    /// against Task Manager and against Get-Process. The other one is in the machine
    /// readable output, where nothing has to fit in a column.
    ///
    /// The sharing is said in the cell rather than left to be worked out from the process
    /// ids, and that is the whole reason this column is safe to show. Five rows quoting the
    /// same 36 MB is correct and adds up to five times the truth, and a person scanning a
    /// column adds it up. Measured on a real machine: 105 of 110 processes host one entry,
    /// so this widens five rows rather than the table.
    /// </summary>
    private static string MemoryCell(ScmEntry entry)
    {
        if (entry.Memory.Outcome == ReadOutcome.Denied)
        {
            return Texts.Of("cli.cell.noAccess");
        }

        if (!entry.Memory.IsPresent)
        {
            return Nothing;
        }

        var memory = entry.Memory.Value!;
        var size = Megabytes(memory.WorkingSet);

        return memory.IsShared
            ? Texts.Of("cli.cell.memoryShared", size, memory.SharedBy)
            : size;
    }

    /// <summary>
    /// Megabytes with one decimal, which is what Task Manager shows and therefore what a
    /// person can compare us against. Bytes are in the machine readable output for anybody
    /// who needs them exact.
    /// </summary>
    private static string Megabytes(long bytes) =>
        Texts.Of("cli.cell.megabytes", (bytes / (1024.0 * 1024)).ToString("N1", CultureInfo.InvariantCulture));

    /// <summary>
    /// What the system thinks of the file, with who signed it in the same cell.
    ///
    /// One column rather than two, for the same reason the start type carries its
    /// qualifiers rather than spreading into three: the listing is already 260 characters
    /// across on a real machine, and a publisher is only ever read alongside a status.
    ///
    /// An unsigned file shows the status alone. There is no publisher to put in brackets
    /// and an empty pair of them would read as a name nobody could work out.
    ///
    /// A name the signature does not vouch for says so inside the brackets, although the
    /// verdict stands right beside it - "Tampered (Microsoft Windows)" reads as a Microsoft
    /// file, and one rule for every place a name appears is simpler than an exception for the
    /// one cell where the verdict happens to be near (security report S-6, 2026-10-06).
    /// </summary>
    private static string SignatureCell(ScmEntry entry)
    {
        if (entry.Signature.Outcome == ReadOutcome.Denied)
        {
            return Texts.Of("cli.cell.noAccess");
        }

        if (!entry.Signature.IsPresent)
        {
            return Nothing;
        }

        var signature = entry.Signature.Value!;

        // A WORD FOR A PERSON RATHER THAN THE NAME OF AN ENUMERATION VALUE - backlog 260, the same
        // repair StatusWords carries for the state column. What went out of here before was
        // NotSigned and UntrustedRoot, which the window has never said. The JSON is untouched and
        // ListingJson is where that is asserted.
        var status = Phrases.Signature.Of(signature.Status);

        return signature.Publisher is null ? status
            : signature.VouchesForPublisher ? Texts.Of("cli.cell.signedBy", status, signature.Publisher)
            : Texts.Of("cli.cell.signedByNotVerified", status, signature.Publisher);
    }

    /// <summary>
    /// The start type, with what qualifies it said out loud next to it rather than in
    /// columns of their own. services.msc puts the delay in the same place, and two whole
    /// columns that are empty for most entries would cost more width than they earn.
    ///
    /// An automatic entry whose delay flag was refused says so. Printing a plain
    /// "Automatic" there would be a claim that it starts at boot, which is precisely what
    /// nobody managed to find out.
    ///
    /// A trigger is marked here for the same reason the delay is: it changes what the start
    /// type means. Measured on a real machine on 2026-08-01, four of the ten entries that
    /// looked like "automatic and not running" were waiting to be asked for rather than
    /// broken, and nothing on the screen said so.
    /// </summary>
    private static string StartCell(ScmEntry entry)
    {
        var cell = Cell(entry.StartType, value => value.ToString());

        // WHICH qualifiers apply is decided in the core, because the window shows the same
        // column and two copies of one rule drift apart quietly. What stays here is the
        // WORDING, which is different on purpose: these come out of cli.en.json and the
        // window's come out of gui.en.json.
        //
        // Everything below is unchanged in behaviour from the version that computed it here,
        // and the contract tests over a real machine are what says so.
        var qualifies = StartQualifiers.Of(entry);

        if (qualifies.Delayed)
        {
            cell = Texts.Of("cli.cell.startDelayed", cell);
        }
        else if (qualifies.DelayUnknown)
        {
            cell = Texts.Of("cli.cell.startDelayedUnknown", cell);
        }

        if (qualifies.OnTrigger)
        {
            cell = Texts.Of("cli.cell.startTrigger", cell);
        }

        // A missing file changes what the start type means more sharply than the two above:
        // whatever the manager was going to do with this entry, it cannot. Said here for the
        // same reason and at the same cost - measured on a real machine, five entries of 810,
        // so it widens five rows rather than the table.
        //
        // A column of its own was the other option and was measured rather than guessed: the
        // listing is already 260 characters across and the paths would take it past 400, for
        // something that is empty on 805 rows out of 810. The path itself is in --json, where
        // a person who wants it can get at it.
        return qualifies.FileMissing ? Texts.Of("cli.cell.startFileMissing", cell) : cell;
    }

    private static string Cell<T>(Reading<T> reading, Func<T, string> show) => reading.Outcome switch
    {
        ReadOutcome.Present => show(reading.Value!),

        // Deliberately not blank and deliberately not a dash. Both of those read as
        // "nothing here", which is the one meaning this cell must never carry. "No access" only
        // when it is one - see AccessDenied, stability report R-7.
        ReadOutcome.Denied => reading.ErrorCode == AccessDenied.Code
            ? Texts.Of("cli.cell.noAccess")
            : Texts.Of("cli.cell.unreadable"),

        _ => Nothing
    };

    /// <remarks>
    /// <b>Internal since 2026-10-15, for the change history's table</b> - the second table in this
    /// command line, laid out by the same rule rather than by a copy of it, so the two cannot come to
    /// disagree about how wide a letter is.
    /// </remarks>
    internal static string Layout(List<string[]> rows)
    {
        var columns = rows[0].Length;
        var widths = new int[columns];

        foreach (var row in rows)
        {
            for (var column = 0; column < columns; column++)
            {
                widths[column] = Math.Max(widths[column], Wide(row[column]));
            }
        }

        var text = new StringBuilder();

        foreach (var row in rows)
        {
            for (var column = 0; column < columns; column++)
            {
                // The last column carries no trailing padding, so copying a line out of a
                // terminal does not bring invisible spaces with it.
                if (column == columns - 1)
                {
                    text.Append(row[column]);

                    continue;
                }

                text.Append(row[column]).Append(' ', widths[column] + 2 - Wide(row[column]));
            }

            text.AppendLine();
        }

        return text.ToString().TrimEnd();
    }

    /// <summary>
    /// How many columns a cell takes on screen, as far as this can be known.
    ///
    /// <b>Not the length of the string</b>, and that is what it used to be. A display name is
    /// whatever the vendor wrote and the machine's language allows, so it can hold a character
    /// stored as two units - an emoji in a product name, a rare ideograph - and counting units
    /// made every row after it in that column two spaces out. `PadRight` counts the same way, so
    /// the two mistakes did not cancel: the width was wrong and the padding was wrong with it.
    ///
    /// Text elements rather than units, so a character built from several units counts once, and
    /// so does a letter with a combining accent.
    ///
    /// <b>WHAT THIS STILL DOES NOT KNOW, said rather than left to be found.</b> A full-width
    /// character - the Han, Kana and Hangul ranges - occupies two terminal columns and is counted
    /// here as one, so a listing on a Japanese or Chinese Windows still drifts. Getting that
    /// right needs the East Asian Width table, which .NET does not expose and which is more than
    /// a listing column is worth today. `CLAUDE.md` says not to assume an English Windows, and
    /// this is the one place that still does.
    /// </summary>
    internal static int Wide(string cell)
    {
        var elements = System.Globalization.StringInfo.GetTextElementEnumerator(cell);
        var width = 0;

        while (elements.MoveNext())
        {
            width++;
        }

        return width;
    }
}
