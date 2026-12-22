using Bws.Core;
using Bws.Core.Querying;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The check of a list in the states the component catalogue shows it in (GUI rule 4) - backlog 669. Every answer is
/// what the core says about the catalogue's own entries, so a state here cannot be one the window never reaches.
/// </summary>
internal static class CheckFormSpecimens
{
    private static readonly DateTimeOffset Read = new(2026, 12, 22, 13, 45, 10, TimeSpan.Zero);

    /// <summary>Just opened: nothing expected yet, the button off and the reason beside it.</summary>
    internal static CheckForm Opened() => new(CheckedList.Of(EntryScope.Services, string.Empty), string.Empty);

    /// <summary>A value that does not exist, so the box is red and says so.</summary>
    internal static CheckForm Mistyped() => new(CheckedList.Of(EntryScope.Services, "start:auto"), "status:runing");

    /// <summary>A mistake in the search over the list: nothing to check, whatever the box says.</summary>
    internal static CheckForm MistakenSearch() => new(CheckedList.Of(EntryScope.Services, "stat:runing"), "status:running");

    /// <summary>The machine being read.</summary>
    internal static CheckForm Reading()
    {
        var form = new CheckForm(CheckedList.Of(EntryScope.Services, "start:auto"), "status:running");

        form.Reading(busy: true);

        return form;
    }

    /// <summary>A no, with every way an entry can fail to pass.</summary>
    internal static CheckForm No(IReadOnlyList<ScmEntry> entries) =>
        Answered(EntryScope.Everything, "signed:no", "status:running signed:yes", entries, elevated: true);

    /// <summary>A yes.</summary>
    internal static CheckForm Yes(IReadOnlyList<ScmEntry> entries) =>
        Answered(EntryScope.Everything, string.Empty, "name:any", entries, elevated: true);

    /// <summary>A search that picks nothing on this machine, which is a no - and whose quote marks only PowerShell 7 carries.</summary>
    internal static CheckForm Nothing(IReadOnlyList<ScmEntry> entries) =>
        Answered(EntryScope.Services, "name:=\"any\"", "status:running", entries, elevated: true);

    /// <summary>The manager did not answer.</summary>
    internal static CheckForm Failed()
    {
        var form = new CheckForm(CheckedList.Of(EntryScope.Services, "start:auto"), "status:running");

        form.Take(form.Asked!, CheckAnswer.Failed("Access is denied."));

        return form;
    }

    /// <summary>A long search, a long expectation and every entry failing it, in a window without rights.</summary>
    internal static CheckForm Longest(IReadOnlyList<ScmEntry> entries) => Answered(
        EntryScope.Everything,
        "!name:a-name-nobody-gave-anything,another-name-nobody-gave-anything,a-third-name-nobody-gave-anything,a-fourth-one",
        "description:\"nothing on this sheet is described like this\" display:\"and nothing on it is called this\" status:paused",
        entries,
        elevated: false);

    private static CheckForm Answered(EntryScope scope, string search, string expected, IReadOnlyList<ScmEntry> entries, bool elevated)
    {
        var form = new CheckForm(CheckedList.Of(scope, search), expected);
        var asked = form.Asked!;

        form.Take(
            asked,
            CheckAnswer.Of(QueryCheck.Run(entries, asked.Selection, asked.Expected), asked.Expected.Fields, Read, elevated, asked.Command));

        return form;
    }
}
