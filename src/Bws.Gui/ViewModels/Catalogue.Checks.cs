namespace Bws.Gui.ViewModels;

/// <summary>
/// The check's cells for the component catalogue - GUI rule 4: every view in every state it has (backlog 669,
/// 2026-12-22). Over the catalogue's own entries, because the catalogue reads nothing from the machine it runs on.
/// </summary>
public static partial class Catalogue
{
    /// <summary>
    /// The question with its answer, twice - a view has five cells and this one more states than that - and the answer
    /// on its own. <b>Data</b> is a no, <b>empty</b> the check just opened, <b>wrong</b> a value that does not exist,
    /// <b>loading</b> the machine being read, <b>extreme</b> a long search, a long expectation and every entry failing.
    /// The second row has a yes, a search that picks nothing, and a mistake in the search over the list.
    /// </summary>
    private static Built[] CheckViews()
    {
        var entries = Specimens();
        var no = CheckFormSpecimens.No(entries);
        var yes = CheckFormSpecimens.Yes(entries);
        var nothing = CheckFormSpecimens.Nothing(entries);
        var extreme = CheckFormSpecimens.Longest(entries);

        return
        [
            View(() => new CheckView(), data: no, empty: CheckFormSpecimens.Opened(), wrong: CheckFormSpecimens.Mistyped(),
                loading: CheckFormSpecimens.Reading(), extreme: extreme),

            View(() => new CheckView(), key: nameof(CheckView) + " with the other answers",
                data: yes, empty: nothing, wrong: CheckFormSpecimens.MistakenSearch()),

            View(() => new CheckAnswerView(), data: no.Answer, empty: nothing.Answer, wrong: CheckFormSpecimens.Failed().Answer, extreme: extreme.Answer)
        ];
    }
}
