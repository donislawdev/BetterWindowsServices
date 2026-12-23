using System.ComponentModel;
using System.Globalization;
using System.IO;
using Bws.Core;
using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// <c>bws tool memory-integrity</c> in the window: which drivers Windows would block with Memory integrity on
/// (docs/PROJEKT-INTEGRALNOSC-PAMIECI-20261223.md). The work and the state, with no window in it - GUI rule 15 of
/// the project notes, the arrangement <see cref="Checking"/> has.
///
/// <b>It reads the machine again rather than asking the rows of the list</b>, on every press and on F5, so the
/// window and the command line answer alike - and it works in a window whose own reading failed.
///
/// <b>ONE CHECK AT A TIME.</b> A second ask while one is out waits for that one, and its answer goes to whatever is
/// on screen when it arrives: put away meanwhile, it goes nowhere, and opened again, to the new page.
/// </summary>
public sealed class MemoryIntegrityChecking : Observable
{
    private readonly IScmCatalog _catalog;
    private readonly IBinaryInspector? _inspector;
    private readonly IMemoryIntegrityFacts? _facts;
    private readonly IClock _clock;
    private readonly Func<Says> _says;
    private MemoryIntegritySheet? _shown;

    internal MemoryIntegrityChecking(
        IScmCatalog catalog, IBinaryInspector? inspector, IMemoryIntegrityFacts? facts, IClock clock, Func<Says> says)
    {
        _catalog = catalog;
        _inspector = inspector;
        _facts = facts;
        _clock = clock;
        _says = says;
    }

    /// <summary>A check has ended with its page on screen - with the sentence it ended in, for a screen reader.</summary>
    internal event EventHandler<CheckEnded>? Ended;

    /// <summary>The page with the answer, or nothing while the tools are there.</summary>
    public MemoryIntegritySheet? Shown
    {
        get => _shown;
        private set => Set(ref _shown, value);
    }

    /// <summary>The check out right now, or a finished task. Kept so that a test and the catalogue can wait for it.</summary>
    internal Task Out { get; private set; } = Task.CompletedTask;

    /// <summary>Puts the page in place of the tools and checks.</summary>
    internal Task Open()
    {
        Shown ??= new MemoryIntegritySheet();

        return Again();
    }

    /// <summary>The check once more - nothing without a page to put the answer on.</summary>
    internal Task Again()
    {
        if (Shown is null)
        {
            return Task.CompletedTask;
        }

        if (Out.IsCompleted)
        {
            Out = CheckAsync();
        }

        return Out;
    }

    /// <summary>Puts the tools back - true when the page was up.</summary>
    internal bool PutAway()
    {
        if (Shown is null)
        {
            return false;
        }

        Shown = null;

        return true;
    }

    /// <summary>
    /// Writes the answer to a file - its sentences, then the lines the table shows in the order it shows them.
    /// Hands back the sentence about a failure, for a guard to read.
    /// </summary>
    internal async Task<string?> ExportAsync(string path, IReadOnlyList<CheckedDriverRow> rows)
    {
        if (Shown is not { Answer: { } answer } sheet)
        {
            return null;
        }

        return await ExportedTable.WriteAsync(
            path,
            MemoryIntegrityExporting.AsCsv(answer, sheet.Filter, rows, Exporting.Separator(CultureInfo.CurrentCulture)),
            _says(),
            MemoryIntegrityExporting.Done(rows.Count, Path.GetFileName(path)),
            why => Texts.Of("gui.memoryIntegrity.export.failed", why)).ConfigureAwait(true);
    }

    /// <summary>
    /// Checks off the window's thread - about two seconds over 503 files on sixteen processors, 2026-12-23 - and
    /// hands the answer to the page.
    ///
    /// <b>One failure is expected, and it is the manager's</b>: without its list of entries there is nothing to
    /// check. Everything else Windows can refuse is a part of the answer (<see cref="IMemoryIntegrityFacts"/>).
    /// </summary>
    private async Task CheckAsync()
    {
        Shown?.Checking();

        try
        {
            var report = await Task.Run(Checked).ConfigureAwait(true);

            Shown?.Take(report, _clock.Now);
        }
        catch (Win32Exception failure)
        {
            Shown?.Failed(failure.Message);
        }

        if (Shown is { } sheet)
        {
            Ended?.Invoke(this, new CheckEnded(sheet.Answer?.Verdict ?? sheet.Said));
        }
    }

    /// <summary>The answer - an empty one from a model built without a machine to ask, which is a test's.</summary>
    private MemoryIntegrityReport Checked() => _facts is null || _inspector is null
        ? new MemoryIntegrityReport(
            Reading<MemoryIntegrityState>.NotRead(), Reading<CodeIntegrityLog>.NotRead(), Reading<int>.NotRead(), [])
        : MemoryIntegrityCheck.Run(_catalog.ReadAll(), _facts, _inspector);
}

/// <summary>What a check ended with, in one sentence.</summary>
internal sealed class CheckEnded(string said) : EventArgs
{
    internal string Said { get; } = said;
}
