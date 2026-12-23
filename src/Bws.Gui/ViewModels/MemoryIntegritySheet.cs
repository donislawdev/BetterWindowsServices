using System.Globalization;
using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The driver check in place of the tools, for as long as it is up. Filled again by every check rather than made
/// again, so the table keeps its order, its tick and its search across F5.
///
/// <b>FOUR STATES, AND WORDS TELL THEM APART.</b> The first check still out - a sentence and no table. Failed - the
/// sentence is Windows' reason and the way out, and nothing from an earlier check stays under it. Checked - the
/// answer over the table. Checked and being checked again - the answer stays, and its last line says so.
/// </summary>
public sealed class MemoryIntegritySheet : Observable
{
    private MemoryIntegrityAnswer? _answer;
    private string _said = string.Empty;
    private string _when = string.Empty;
    private bool _idle = true;
    private IReadOnlyList<CheckedDriverRow> _picked = [];

    internal MemoryIntegritySheet() => Checking();

    /// <summary>The lines the table shows and the choices over it.</summary>
    public MemoryIntegrityFilter Filter { get; } = new();

    /// <summary>What the check found, or nothing while there is no answer.</summary>
    public MemoryIntegrityAnswer? Answer
    {
        get => _answer;
        private set
        {
            if (Set(ref _answer, value))
            {
                Raise(nameof(Exportable));
            }
        }
    }

    /// <summary>When the files were checked, or that they are being checked again.</summary>
    public string When
    {
        get => _when;
        private set => Set(ref _when, value);
    }

    /// <summary>The sentence in place of the table - being checked, or why it could not be done - or nothing.</summary>
    public string Said
    {
        get => _said;
        private set => Set(ref _said, value);
    }

    /// <summary>Whether nothing is being checked now, so another check can be asked for.</summary>
    public bool Idle
    {
        get => _idle;
        private set => Set(ref _idle, value);
    }

    /// <summary>Whether there is an answer to write to a file.</summary>
    public bool Exportable => Answer is not null;

    /// <summary>Whether something picked in the table is on the list too.</summary>
    public bool CanShow => PickedNames.Count > 0;

    /// <summary>What "Show in the list" does, or why it cannot be pressed.</summary>
    public string ShowHint =>
        CanShow ? Texts.Of("gui.memoryIntegrity.showInList.hint")
        : _picked.Count == 0 ? Texts.Of("gui.memoryIntegrity.showInList.pick")
        : Texts.Of("gui.memoryIntegrity.showInList.none");

    /// <summary>The entries behind what is picked, by the name that never changes.</summary>
    internal IReadOnlyList<string> PickedNames =>
        [.. _picked.SelectMany(row => row.ServiceNames).Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Somebody picked these lines of the table.</summary>
    internal void Pick(IReadOnlyList<CheckedDriverRow> rows)
    {
        _picked = rows;

        Raise(nameof(CanShow));
        Raise(nameof(ShowHint));
    }

    /// <summary>A check has started.</summary>
    internal void Checking()
    {
        Idle = false;

        if (Answer is null)
        {
            Said = Texts.Of("gui.memoryIntegrity.checking");
        }
        else
        {
            When = Texts.Of("gui.memoryIntegrity.checkingAgain");
        }
    }

    /// <summary>A check came back.</summary>
    internal void Take(MemoryIntegrityReport report, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(report);

        Filter.Renew(report.Drivers);
        Said = string.Empty;
        When = Texts.Of("gui.memoryIntegrity.checkedAt", at.ToLocalTime().ToString("T", CultureInfo.CurrentCulture));
        Answer = new MemoryIntegrityAnswer(report, at);
        Idle = true;
    }

    /// <summary>A check could not be made.</summary>
    internal void Failed(string why)
    {
        Filter.Renew([]);
        Answer = null;
        When = string.Empty;
        Said = Texts.Of("gui.memoryIntegrity.failed", why);
        Idle = true;
    }
}

/// <summary>
/// The sentences over the table: the answer, whether Memory integrity is on, and what the answer has to admit.
/// </summary>
public sealed class MemoryIntegrityAnswer
{
    internal MemoryIntegrityAnswer(MemoryIntegrityReport report, DateTimeOffset at)
    {
        At = at;
        Outcome = report.AllClear ? PlanOutcome.Arrived : PlanOutcome.FellShort;
        Verdict = MemoryIntegrityWords.Verdict(report);
        State = MemoryIntegrityWords.State(report.State);
        Notes = MemoryIntegrityWords.Notes(report);
    }

    /// <summary>When the files were checked - with its date, for the exported file, which outlives the day.</summary>
    internal DateTimeOffset At { get; }

    /// <summary>
    /// Which mark and edge the answer wears - the plan sheet's own two, the way the check of a list wears them.
    /// The good one only when nothing was found and nothing was left out.
    /// </summary>
    public PlanOutcome Outcome { get; }

    /// <summary>The answer in one sentence.</summary>
    public string Verdict { get; }

    /// <summary>Whether Memory integrity is on.</summary>
    public string State { get; }

    /// <summary>What to do about it, and what the check cannot see.</summary>
    public IReadOnlyList<string> Notes { get; }
}
