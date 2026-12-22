using System.ComponentModel;
using Bws.Core;
using Bws.Core.Querying;

namespace Bws.Gui.ViewModels;

/// <summary>
/// <c>bws check</c> in the window: whether every entry the list shows is as somebody says it should be. Since
/// 2026-12-22, backlog 669.
///
/// <b>It reads the machine again rather than asking the rows the list already holds</b>, on every press and on every
/// refresh. The question is "is it so now", the rows hold the costly fields only when a column or the search asked
/// for them, and the command line this view offers underneath reads afresh - so the two answer alike.
///
/// <b>Off the window's thread</b>, like every reading here: half a second when only states are asked about, and one
/// and a half to four when signatures are, over 801 entries on sixteen processors, measured 2026-12-22 through the
/// command line. It changes nothing on the machine, so there is no plan in front of it.
/// </summary>
public sealed class Checking : Observable, IMiddleView
{
    private readonly IScmCatalog _catalog;
    private readonly IBinaryInspector? _inspector;
    private readonly IProcessMemoryReader? _reader;
    private readonly IClock _clock;
    private readonly Func<Says> _says;
    private CheckForm? _form;

    /// <summary>
    /// What was last written in the box, for as long as this window runs - so going back to the list to search for
    /// something else does not cost typing the expectation again.
    /// </summary>
    private string _expected = string.Empty;

    internal Checking(IScmCatalog catalog, IBinaryInspector? inspector, IProcessMemoryReader? reader, IClock clock, Func<Says> says)
    {
        _catalog = catalog;
        _inspector = inspector;
        _reader = reader;
        _clock = clock;
        _says = says;
    }

    /// <summary>The check on screen, or nothing while the list is there.</summary>
    public CheckForm? Form
    {
        get => _form;
        private set => Set(ref _form, value);
    }

    /// <inheritdoc />
    MiddleView IMiddleView.Stands => Form is null ? MiddleView.List : MiddleView.Check;

    /// <summary>Opens the check over what the list shows now.</summary>
    internal void Open(EntryScope scope, string search)
    {
        _expected = Form?.Expected ?? _expected;
        Form = new CheckForm(CheckedList.Of(scope, search), _expected);
    }

    /// <inheritdoc />
    public bool PutAway()
    {
        if (Form is not { } form)
        {
            return false;
        }

        _expected = form.Expected;
        Form = null;

        return true;
    }

    /// <summary>
    /// The check again, when one has been answered - the refresh of the window. A form nobody has pressed "Check" on
    /// stays as it is: refreshing is not asking.
    /// </summary>
    internal Task Fresh() => Form?.Answer is null ? Task.CompletedTask : RunAsync();

    /// <summary>
    /// Reads the machine, judges, and hands the answer to the form it was asked on. Gives back the answer that is on
    /// screen now, or nothing: a form put away meanwhile takes it where nobody looks, and one opened since is another
    /// form, with an answer of its own that has been said already.
    /// </summary>
    internal async Task<CheckAnswer?> RunAsync()
    {
        if (Form is not { Asked: { } asked } form)
        {
            return null;
        }

        CheckAnswer answer;

        form.Reading(busy: true);

        try
        {
            var (result, read) = await Task.Run(() => Checked(asked)).ConfigureAwait(true);

            // Built here, on the window's thread, because a time is written in the culture of the thread a window
            // runs on.
            answer = CheckAnswer.Of(result, asked.Expected.Fields, read, _says().Elevated, asked.Command);
        }
        catch (Win32Exception failure)
        {
            answer = CheckAnswer.Failed(failure.Message);
        }
        finally
        {
            form.Reading(busy: false);
        }

        return form.Take(asked, answer) && ReferenceEquals(form, Form) ? answer : null;
    }

    private (CheckResult Result, DateTimeOffset Read) Checked(CheckAsked asked)
    {
        var entries = _catalog.ReadAll();
        var read = _clock.Now;

        return (
            CheckReading.Run(
                entries,
                CheckSubject.Picked(asked.Selection),
                asked.Expected,
                (some, families) => ExtraPasses.Fill(some, families, _catalog, _inspector, _reader)),
            read);
    }
}
