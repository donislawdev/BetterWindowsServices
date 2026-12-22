using System.Windows;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The window's half of the change history (J2, 2026-10-20): "Change history" under "Audit..." opens it,
/// "Back to the list" puts it away, and "Export..." writes it to a file (AS-c, the same day).
///
/// <b>A type of its own rather than more lines in SnapshotDoors</b>, whose name would stop being true,
/// or in MainWindow, which stands on its ceiling of methods. One dialog here, the export's save dialog,
/// and everything past it lives in <see cref="HistoryReading"/>, where a test reaches it without a window.
/// </summary>
internal static class HistoryDoors
{
    /// <param name="owner">The window the save dialog belongs to.</param>
    internal static void Open(Window owner, ActionBar actions, HistoryView view, MainViewModel model)
    {
        actions.HistoryRequest += async (_, _) => await model.History.Open().ConfigureAwait(true);
        view.Finished += (_, _) => model.History.PutAway();
        view.ExportRequest += async (_, _) => await Export(owner, view, model).ConfigureAwait(true);
    }

    /// <summary>
    /// Asks where the history on screen should go and writes it there, its sentences first and the lines
    /// as the table shows them - the comparison's door (SnapshotDoors.Export), for the same reason.
    /// </summary>
    private static Task Export(Window owner, HistoryView view, MainViewModel model)
    {
        var dialog = FileDialogs.Save(HistoryExporting.FileName(), ".csv", Texts.Of("gui.export.kind"));

        return dialog.ShowDialog(owner) == true
            ? model.History.ExportAsync(dialog.FileName, view.InTheOrderOnScreen())
            : Task.CompletedTask;
    }
}
