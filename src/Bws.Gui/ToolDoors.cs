using System.Windows;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The window's half of the Tools tab: what pressing a card opens, and the five presses of the driver check.
///
/// <b>A type of its own rather than more lines in MainWindow</b>, which stands on its ceiling of methods - the shape
/// HistoryDoors has. Everything past a press lives in <see cref="MemoryIntegrityChecking"/>, where a test reaches it
/// without a window.
/// </summary>
internal static class ToolDoors
{
    /// <param name="owner">The window the save dialog belongs to.</param>
    /// <param name="plans">Where a quick fix opens the ordinary plan sheet for its service.</param>
    internal static void Open(Window owner, ToolsView tools, MainViewModel model, PlanDoors plans)
    {
        var checking = model.Tabs.Tools.MemoryIntegrity;
        var report = tools.Report;

        tools.CardRequest += async (_, asked) => await (asked.Card switch
        {
            // Through the door a plan for one named entry comes through - OpenFresh says why one door rather than two.
            QuickFixCard fix => plans.OpenFresh(fix.Ask),
            _ => checking.Open()
        }).ConfigureAwait(true);

        report.Finished += (_, _) => checking.PutAway();
        report.AgainRequest += async (_, _) => await checking.Again().ConfigureAwait(true);
        report.ExportRequest += async (_, _) => await Export(owner, report, checking).ConfigureAwait(true);
        report.ShowRequest += (_, _) => model.ShowTheDrivers(checking.Shown?.PickedNames ?? []);

        checking.Ended += (_, ended) => report.Ended(ended.Said);

        checking.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName != nameof(MemoryIntegrityChecking.Shown))
            {
                return;
            }

            if (checking.Shown is null)
            {
                tools.GiveTheKeyboardBack();
            }
            else
            {
                report.TakeTheKeyboard();
            }
        };
    }

    /// <summary>
    /// Asks where the answer should go and writes it there, its sentences first and the lines as the table shows
    /// them - the change history's door (HistoryDoors.Export).
    /// </summary>
    private static Task Export(Window owner, MemoryIntegrityView report, MemoryIntegrityChecking checking)
    {
        var dialog = FileDialogs.Save(MemoryIntegrityExporting.FileName(), ".csv", Texts.Of("gui.export.kind"));

        return dialog.ShowDialog(owner) == true
            ? checking.ExportAsync(dialog.FileName, report.InTheOrderOnScreen())
            : Task.CompletedTask;
    }
}
