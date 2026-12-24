using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>
/// What the rows somebody picked stand for, and which actions fit the state they are in right now.
///
/// <b>One answer for the bar and for the menu on a row</b>, since 2026-12-23 (UX-GUI-021 and 022). The bar greys
/// what does not fit and says why (<see cref="WhyNot"/>), the menu leaves it out - and two places working the
/// same thing out apart would one day offer Start in one and hide it in the other.
///
/// <b>It is about what is worth offering, never about what is allowed.</b> The state is the one the last reading
/// left, so an entry can stop between that reading and the press. The plan is worked out from the machine again
/// and says so then - nothing here stands between a press and that plan.
///
/// <b>Something fits when it fits at least one of the picked entries.</b> A plan over five services says about
/// each of them what will happen, so one that has nothing to do does not take the action from the other four.
/// </summary>
internal sealed class Selection
{
    /// <summary>Nothing picked, which is how a window opens.</summary>
    internal static readonly Selection Nothing = new([]);

    private readonly List<ScmEntry> _services;

    /// <param name="entries">Every entry the picked rows stand for, a folded family with its instances.</param>
    internal Selection(IReadOnlyCollection<ScmEntry> entries)
    {
        Count = entries.Count;

        // DRIVERS ARE COUNTED AND NEVER ASKED ABOUT: the core refuses every action over one, whatever its state
        // (PlanBuilder.DecidedOnSight). A driver beside a service leaves the service's actions on.
        _services = [.. entries.Where(entry => !entry.IsDriver)];
    }

    /// <summary>
    /// What the rows picked in the list stand for.
    ///
    /// <b>Entries and not rows, since 2026-09-16.</b> A folded per-user family is one row standing for a template
    /// and every session's copy, and three of the actions take exactly one entry - so a bar told "one row" would
    /// offer a plan over the whole family. Counted the way <see cref="Picking.Names"/> builds every plan.
    /// </summary>
    internal static Selection Of(IReadOnlyList<EntryRow> picked) =>
        new([.. picked.SelectMany(row => row.Instances.Prepend(row)).Select(row => row.Entry)]);

    /// <summary>How many entries are picked, drivers included.</summary>
    internal int Count { get; }

    /// <summary>Whether everything picked is a driver, which this tool shows and never changes.</summary>
    internal bool OnlyDrivers => Count > 0 && _services.Count == 0;

    /// <summary>Whether there is anything here a plan could be about.</summary>
    internal bool AnyService => _services.Count > 0;

    /// <summary>Whether any picked service is in this state.</summary>
    internal bool Any(EntryStatus status) => _services.Exists(entry => entry.Status == status);

    /// <summary>
    /// Whether an action takes one entry at a time. Two entries sharing one process would be two plans ending the
    /// same process, and an account is chosen for one service.
    /// </summary>
    internal static bool TakesOne(ActionKind kind) =>
        kind is ActionKind.ForceStop or ActionKind.ForceRestart or ActionKind.SetAccount;

    /// <summary>Whether an action has something to do for at least one of the picked entries.</summary>
    internal bool Fits(ActionKind kind) =>
        !(TakesOne(kind) && Count > 1) && _services.Exists(entry => Fits(kind, entry));

    /// <summary>
    /// Whether an action has something to do for one entry.
    ///
    /// <b>An entry on its way somewhere, or whose state could not be read, is offered everything but a pause and a
    /// resume.</b> By the time a person has pressed, it has arrived - and which way it went is not known here.
    ///
    /// <b>A pause is refused only where the manager SAID the entry does not take one.</b> An answer that could not
    /// be read leaves it on offer, because "no" and "not known" are different things.
    /// </summary>
    private static bool Fits(ActionKind kind, ScmEntry entry) => kind switch
    {
        ActionKind.Start => entry.Status is not (EntryStatus.Running or EntryStatus.Paused),
        ActionKind.Pause => entry.Status == EntryStatus.Running && entry.AcceptsPause is not { IsPresent: true, Value: false },
        ActionKind.Resume => entry.Status == EntryStatus.Paused,
        ActionKind.Stop or ActionKind.Restart or ActionKind.ForceStop or ActionKind.ForceRestart => entry.Status != EntryStatus.Stopped,

        // A setting is not about the state at all.
        _ => true
    };
}
