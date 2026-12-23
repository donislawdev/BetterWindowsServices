using System.IO;
using Bws.Core.Snapshots;

namespace Bws.Gui.ViewModels;

/// <summary>
/// Writes a table somebody chose a file for, and says what came of it - the comparison, the change history and
/// the driver check.
///
/// <b>ONE COPY SINCE 2026-12-23</b>, when the third table was about to carry the same twenty lines.
/// </summary>
internal static class ExportedTable
{
    /// <summary>
    /// Writes the text and tells the line under the window how it went. Hands back the sentence about a failure,
    /// or nothing, for a guard to read.
    ///
    /// <b>Written off the window's thread and atomically</b>: the folder somebody chose may be a share on the
    /// network, and a file cut off half way must not stand where a whole one stood (rule 24 of the project notes).
    /// </summary>
    /// <param name="text">The table, without the mark a spreadsheet reads the encoding from.</param>
    /// <param name="says">The line under the window, or nothing for a model built without one.</param>
    /// <param name="done">What to say once it is written.</param>
    /// <param name="failed">What to say when it is not, around the sentence Windows gave.</param>
    internal static async Task<string?> WriteAsync(string path, string text, Says? says, string done, Func<string, string> failed)
    {
        string? trouble = null;

        try
        {
            await Task.Run(() => AtomicFile.Write(path, Exporting.Mark + text)).ConfigureAwait(true);
        }
        catch (IOException failure)
        {
            trouble = failed(failure.Message);
        }
        catch (UnauthorizedAccessException failure)
        {
            trouble = failed(failure.Message);
        }

        if (trouble is null)
        {
            says?.Did(done);
        }
        else
        {
            says?.CouldNotDo(trouble);
        }

        return trouble;
    }
}
