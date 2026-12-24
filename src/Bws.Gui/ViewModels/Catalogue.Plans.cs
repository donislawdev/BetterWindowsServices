using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The plan sheet on the catalogue (GUI rule 4) - the sheet, its foot, the heavy ask, and since 2026-11-24 the
/// recovery form at its top (backlog 555 part a2). A file of its own because Catalogue.Views.cs stands at the
/// length the size guard counts as near its ceiling.
/// </summary>
public static partial class Catalogue
{
    /// <summary>
    /// The plan sheet's views - the sheet, its foot, the heavy ask at the foot, and the recovery form.
    ///
    /// <b>Out of <see cref="Views"/></b>, which stands at the share of its ceiling the shape guard counts as
    /// near. One subject, so one place - and the next state of the sheet lands here rather than in the list of
    /// everything, as the recovery form did on 2026-11-24.
    /// </summary>
    private static Built[] PlanViews(Prepared ready) =>
    [
        // Empty is a plan with nothing to do, since 2026-12-23: one sentence, no body and a button that is off.
        View(() => new PlanView(),
            data: ready.WithPlan.Planned, empty: ready.Asks.Idle.Planned,
            wrong: ready.WithRefusedPlan.Planned, extreme: ready.WithBulkPlan.Planned),

        View(() => new PlanFooter(),
            data: ready.WithPlan.Planned, wrong: ready.WithRefusedPlan.Planned, extreme: ready.WithBulkPlan.Planned),

        // The same foot while a run goes, since 2026-09-30 (backlog 497): data is a run under way,
        // loading is the same run interrupted and waiting on its step, extreme is the second level
        // offered with the window waiting to close. Catalogue.Runs.cs builds them.
        View(() => new PlanFooter(), key: nameof(PlanFooter) + " while a run goes",
            data: ready.Runs.Running.Planned, loading: ready.Runs.Interrupted.Planned, extreme: ready.Runs.Abandonable.Planned),

        // The whole sheet once the run has ended, since 2026-11-16: data is every entry where it was
        // asked to go - the green result and the button that closes the sheet - wrong is the step
        // refused, in amber.
        View(() => new PlanView(), key: nameof(PlanView) + " after a run",
            data: ready.Runs.Arrived.Planned, wrong: ready.Runs.FellShort.Planned),

        // The heavy ask on its own, since 2026-09-29 (backlog 475): data is one critical entry
        // asking for its name, wrong is a selection holding it, refused with no box.
        View(() => new PlanConfirmation(),
            data: ready.Asks.Typing.Planned, wrong: ready.Asks.Refusing.Planned),

        // The recovery form at the top of a recovery sheet (backlog 555 a2), in the states RecoveryFormSpecimens
        // builds: two parts edited, nothing set, two boxes that do not read, three entries that differ.
        View(() => new RecoveryFormView(),
            data: RecoveryFormSpecimens.Edited(), empty: RecoveryFormSpecimens.Empty(),
            wrong: RecoveryFormSpecimens.Mistyped(), extreme: RecoveryFormSpecimens.Differing(LongDescription)),

        // The account form at the top of an account sheet (backlog 555 c), in the states AccountFormSpecimens
        // builds: another account and a restart, the account unread, "This account" empty, the longest account.
        View(() => new AccountFormView(),
            data: AccountFormSpecimens.Edited(), empty: AccountFormSpecimens.Unread(),
            wrong: AccountFormSpecimens.Empty(), extreme: AccountFormSpecimens.Longest(LongDescription)),

        // THE THIRD FORM UNDER "More", 2026-12-02 (backlog 556 C). It stands where the list was rather than on
        // the sheet, and is here beside its two siblings because one subject belongs in one place. Wrong is the
        // file that could not be read, the view's own error. The boxes in red are a second row of their own.
        View(() => new NotesFormView(),
            data: NotesFormSpecimens.Edited(), empty: NotesFormSpecimens.Nothing(), wrong: NotesFormSpecimens.Unreadable(),
            loading: NotesFormSpecimens.Saving(), extreme: NotesFormSpecimens.Longest(LongDescription)),

        View(() => new NotesFormView(), key: nameof(NotesFormView) + " over boxes typed wrong", wrong: NotesFormSpecimens.Mistyped()),

        // THE SHEET THAT SAVES A SEARCH, 2026-12-07 (backlog 556 b) - a form like the three above, and here rather
        // than in Views because Catalogue.Views.cs stands at its ceiling of length. Its second row is the two
        // states where the main button is off for a reason the name cannot fix: saved already, and a full list.
        View(() => new SaveSearchSheet(),
            data: SavingSearchSpecimens.Typed(), empty: SavingSearchSpecimens.Opened(),
            wrong: SavingSearchSpecimens.TooLong(), extreme: SavingSearchSpecimens.Longest()),

        View(() => new SaveSearchSheet(), key: nameof(SaveSearchSheet) + " when the button cannot help",
            data: SavingSearchSpecimens.Already(), wrong: SavingSearchSpecimens.Full())
    ];

    /// <summary>Three sheets, by what each one asks of the person before its button can be pressed.</summary>
    /// <param name="Typing">A stop of one critical entry, which asks for its name (backlog 475).</param>
    /// <param name="Refusing">A stop of a selection holding that entry, which no name would unlock.</param>
    /// <param name="Idle">A start of an entry that runs already, so there is nothing to do.</param>
    internal sealed record PreparedAsks(MainViewModel Typing, MainViewModel Refusing, MainViewModel Idle);

    /// <summary>
    /// Builds the three.
    ///
    /// <b>The critical entry is added for these models only.</b> Putting it among the shared
    /// specimens would move every other cell drawn over them - the list, the overview, the bulk
    /// restart - and a catalogue whose cells change because a new one arrived is one nobody can
    /// compare against yesterday's.
    /// </summary>
    private static async Task<PreparedAsks> PrepareAsksAsync(IClock clock)
    {
        IReadOnlyList<ScmEntry> machine =
        [
            .. Specimens(),
            Specimen("RpcSs", "Remote Procedure Call (RPC)", EntryType.SharedProcess, StartType.Automatic, EntryStatus.Running, @"NT AUTHORITY\NetworkService")
        ];

        var typing = new MainViewModel(new Frozen(machine), clock);
        var refusing = new MainViewModel(new Frozen(machine), clock);
        var idle = new MainViewModel(new Frozen(machine), clock);

        foreach (var model in new[] { typing, refusing, idle })
        {
            await model.LoadAsync().ConfigureAwait(false);
        }

        await ShowPlanAsync(typing, ActionKind.Stop, "RpcSs").ConfigureAwait(false);
        await ShowPlanAsync(refusing, ActionKind.Stop, "Spooler", "RpcSs").ConfigureAwait(false);
        await ShowPlanAsync(idle, ActionKind.Start, "Spooler").ConfigureAwait(false);

        return new PreparedAsks(typing, refusing, idle);
    }
}
