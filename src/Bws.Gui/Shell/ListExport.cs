using System.Globalization;
using System.IO;
using System.Windows;
using Bws.Core.Snapshots;

namespace Bws.Gui;

/// <summary>
/// Writing what the list shows to a file, for the window that asks. Which rows and which columns is the asking
/// window's to say, in the order they stand on screen. What the file SAYS is decided in <see cref="Exporting"/>.
/// </summary>
internal static class ListExport
{
    /// <summary>
    /// Asks where the file should go. Null when somebody backed out, which is not a failure and says nothing: it is
    /// the commonest thing that happens to a save dialog.
    ///
    /// <b>The name offered is the list's</b> - drivers.csv over the drivers rather than services.csv everywhere.
    /// Where the dialog starts is FileDialogs' answer, the same for every dialog in the window - 562.
    /// </summary>
    internal static string? Where(Window over, EntryScope scope)
    {
        var dialog = FileDialogs.Save(Exporting.FileName(scope), ".csv", Texts.Of("gui.export.kind"));

        return dialog.ShowDialog(over) == true ? dialog.FileName : null;
    }

    /// <summary>
    /// Writes the rows to a named file and says what happened - how many rows went where, or why none did. Hands
    /// back the sentence about the failure, for a guard to read.
    ///
    /// <b>WHEN IT WORKS IT SAYS SO, SINCE 2026-09-24 - UX-GUI-016, owner's decision.</b> Without it nothing on
    /// screen said how many rows went in, so checking an export against the window meant opening the file.
    ///
    /// <b>Apart from the dialog because the dialog is the one part nothing here can drive.</b> Measured 2026-08-25: a
    /// save dialog opened from a session started in the background never appears - twenty seconds of waiting and no
    /// window anywhere on the desktop. Everything on this side of the dialog is a file on disk, which a guard can read.
    ///
    /// <b>A byte order mark, written as a character rather than by the encoder.</b> AtomicFile deliberately writes
    /// none - a snapshot is read back by our own reader, which needs no help - but a CSV is opened by a spreadsheet
    /// that guesses the encoding without one, and display names are full of characters it guesses wrongly.
    /// </summary>
    internal static string? Write(string path, IReadOnlyList<string> columns, IReadOnlyList<EntryRow> rows, Says says)
    {
        ArgumentNullException.ThrowIfNull(says);

        var text = Exporting.AsCsv(columns, rows, Exporting.Separator(CultureInfo.CurrentCulture));

        try
        {
            AtomicFile.Write(path, Exporting.Mark + text);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            var trouble = Texts.Of("gui.export.failed", failure.Message);

            says.CouldNotDo(trouble);

            return trouble;
        }

        says.Did(Exporting.Done(rows, Path.GetFileName(path)));

        return null;
    }
}
