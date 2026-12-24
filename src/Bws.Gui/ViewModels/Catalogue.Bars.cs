namespace Bws.Gui.ViewModels;

/// <summary>
/// The bar of actions on the catalogue (GUI rule 4), over both kinds of list. A file of its own since 2026-12-23,
/// when the bar began to look different over drivers and Catalogue.Views.cs stood over its ceiling of length.
/// </summary>
public static partial class Catalogue
{
    private static Built[] BarViews() =>
    [
        // The bar reads nothing - the window tells it what is picked. THE THIRD CELL IS THE BAR OVER SEVERAL,
        // since 2026-09-16, and it borrows the "extreme" column because the sheet has no column for it: the
        // verbs that take any number are live and the ones under More that take one entry are off.
        //
        // THE WRONG CELL IS DRIVERS ALONE, since 2026-09-23 - UX-GUI-003. Every button off, each
        // saying the tool does not touch drivers, which is a refusal rather than an empty pick.
        //
        // AND THE DATA CELL IS A SESSION WITHOUT RIGHTS, the same day - UX-GUI-004 (b). The
        // write buttons wear the shield there, and the extreme cell is the bar without it. One running
        // service is picked in it, so Start is off - the state answers since 2026-12-23 (UX-GUI-023).
        Made(nameof(ActionBar),
            data: Bar(EntryScope.Services, needsRights: true, "Spooler"),
            empty: Bar(EntryScope.Services, needsRights: false),
            wrong: Bar(EntryScope.Everything, needsRights: false, "disk"),
            extreme: Bar(EntryScope.Services, needsRights: false, "Spooler", "wuauserv")),

        // On the drivers' list the bar is a different row: one thing to do with a driver, and what acts on
        // the listing (UX-GUI-025).
        Made(nameof(ActionBar) + " on the Drivers tab",
            data: Bar(EntryScope.Drivers, needsRights: true, "disk"),
            empty: Bar(EntryScope.Drivers, needsRights: false))
    ];

    /// <summary>The bar over a list, with these entries of the sheet's own machine picked in it.</summary>
    private static ActionBar Bar(EntryScope scope, bool needsRights, params string[] picked)
    {
        var bar = new ActionBar { NeedsRights = needsRights, Scope = scope };

        bar.Picked(new Selection([.. Specimens().Where(entry => picked.Contains(entry.ServiceName))]));

        return bar;
    }
}
