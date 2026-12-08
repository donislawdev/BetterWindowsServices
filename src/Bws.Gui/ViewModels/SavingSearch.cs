using Bws.Core.Querying;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The small sheet under the search box that keeps the search in it under a name - backlog 556 (b), the
/// owner's decision D14 of 2026-12-07: a button at the end of the box and Ctrl+S open it, a name is typed, and
/// the search stands under the empty box from then on, and answers <c>bws list --saved NAME</c>.
///
/// <para>
/// <b>The rules are the core's</b> (SavedQueries.WhyNot, asked on every key) and the writing is the window's
/// (KeptColumns.Save). What is left here is what the sheet says while somebody types: whether the name will do,
/// whether it replaces a search saved before, and which word the main button carries.
/// </para>
/// <para>
/// <b>An empty name is not called a mistake.</b> The sheet opens with nothing in the box, and a red edge before
/// anybody has typed a letter teaches people to ignore red edges - Save simply waits for a name. A full list is
/// said at once, because it is not something the name can fix.
/// </para>
/// </summary>
public sealed class SavingSearch : Checked
{
    private bool _isOpen;
    private bool _canStart;
    private string _query = string.Empty;
    private string _name = string.Empty;
    private IReadOnlyList<SavedQuery> _kept = [];

    /// <summary>
    /// The searches saved now, as the window keeps them - asked each time the sheet opens. Handed in by the
    /// window, which holds the file (SavedSearches.Watch). None until it does.
    /// </summary>
    public Func<IReadOnlyList<SavedQuery>>? Kept { get; set; }

    /// <summary>
    /// Whether the box holds a search that can be saved - the button at the end of the box is on only then.
    /// Told by the window as the model's query changes (<see cref="Follow"/>).
    /// </summary>
    public bool CanStart
    {
        get => _canStart;
        private set => Set(ref _canStart, value);
    }

    /// <summary>Whether the sheet is on screen.</summary>
    public bool IsOpen
    {
        get => _isOpen;
        private set => Set(ref _isOpen, value);
    }

    /// <summary>The search being saved, as it will be kept.</summary>
    public string Query => _query;

    /// <summary>The name box, as typed.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (Set(ref _name, value ?? string.Empty))
            {
                Changed();
            }
        }
    }

    /// <summary>
    /// What is wrong with saving now, as a sentence - or nothing, also while the name is still empty.
    /// </summary>
    public string Problem => Mistake switch
    {
        SavedQueryMistake.NameTooLong => Texts.Of("gui.save.mistake.nameTooLong", SavedQueries.LongestName),
        SavedQueryMistake.ControlCharacter => Texts.Of("gui.save.mistake.control"),
        SavedQueryMistake.QueryNotUsable => Texts.Of("gui.save.mistake.query"),
        SavedQueryMistake.Full => Texts.Of("gui.save.mistake.full", SavedQueries.MostKept),
        _ => string.Empty
    };

    /// <summary>
    /// What saving under this name does to a search saved before it - replaces it, or nothing because it is
    /// this very search - or nothing when the name is new.
    /// </summary>
    public string Replacing => Mistake is not null || SavedQueries.Named(_kept, _name) is not { } before ? string.Empty
        : Same(before) ? Texts.Of("gui.save.already", before.Name)
        : Texts.Of("gui.save.replaces", before.Name, before.Query);

    /// <summary>The word on the main button: Replace over a name that is taken, Save otherwise.</summary>
    public string Action => Texts.Of(SavedQueries.Named(_kept, _name) is null ? SaveKey : ReplaceKey);

    /// <summary>
    /// The hint on the button at the end of the box, with the longest search it saves. The number comes from the
    /// core, so the hint says the limit the button obeys - CodeRabbit on #149: a long search turned the button
    /// off and nothing on screen said why.
    /// </summary>
    public string ButtonHint => Texts.Of("gui.save.button.hint", SavedQueries.LongestQuery);

    /// <summary>The hint on the name box, with the longest name - from the core, for the reason above.</summary>
    public string NameHint => Texts.Of("gui.save.name.hint", SavedQueries.LongestName);

    /// <summary>Whether the main button does anything - a name that will do, and a change to make.</summary>
    public bool CanSave => SavedQueries.WhyNot(_kept, _name, _query) is null
        && !(SavedQueries.Named(_kept, _name) is { } before && Same(before));

    // Constants rather than literals in the expression above - TextKeyGuards knows the shapes a key is used in.
    private const string SaveKey = "gui.save.save";
    private const string ReplaceKey = "gui.save.replace";

    /// <inheritdoc />
    public override bool HasErrors => Mistake is SavedQueryMistake.NameTooLong or SavedQueryMistake.ControlCharacter;

    /// <summary>
    /// What is wrong, with "no name yet" kept quiet unless the list is full - which the name cannot fix, so it is
    /// said the moment the sheet opens.
    /// </summary>
    private SavedQueryMistake? Mistake => SavedQueries.WhyNot(_kept, _name, _query) switch
    {
        SavedQueryMistake.NameMissing when _kept.Count >= SavedQueries.MostKept => SavedQueryMistake.Full,
        SavedQueryMistake.NameMissing => null,
        var other => other
    };

    /// <summary>
    /// The model's query moved: the button is on when what the box shows is the text the model has read, and
    /// that text can be saved. A box ahead of the model by a keystroke is not the search the list answers.
    /// </summary>
    internal void Follow(string? inTheBox, QueryAsTyped typed)
    {
        ArgumentNullException.ThrowIfNull(typed);

        CanStart = string.Equals(inTheBox, typed.Text, StringComparison.Ordinal) && SavedQueries.Usable(typed.Text);
    }

    /// <summary>
    /// Opens the sheet over this search. The name box starts with the name it is saved under already, when it
    /// is - so saving it again is a rename or nothing, never a second copy by accident. Whether it opened: a
    /// search that cannot be saved opens nothing.
    /// </summary>
    public bool Open(string query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!SavedQueries.Usable(query))
        {
            return false;
        }

        _kept = Kept?.Invoke() ?? [];
        _query = SavedQueries.Tidy(query);
        _name = _kept.FirstOrDefault(one => string.Equals(one.Query, _query, StringComparison.Ordinal))?.Name ?? string.Empty;

        Raise(nameof(Query));
        Raise(nameof(Name));
        Changed();
        IsOpen = true;

        return true;
    }

    /// <summary>Puts the sheet away without saving anything. Whether there was one - Escape needs the answer.</summary>
    public bool Close()
    {
        if (!_isOpen)
        {
            return false;
        }

        IsOpen = false;

        return true;
    }

    /// <summary>
    /// What to save, and the sheet closes - or nothing, and the sheet stays, when the main button would do
    /// nothing. Enter in the name box asks this as well, so it answers the same as the button.
    /// </summary>
    internal SavedQuery? Take()
    {
        if (!_isOpen || !CanSave)
        {
            return null;
        }

        var taken = new SavedQuery(SavedQueries.Tidy(_name), _query);

        Close();

        return taken;
    }

    /// <inheritdoc />
    protected override IEnumerable<string> ErrorsOf(string property) =>
        property == nameof(Name) && HasErrors ? [Problem] : [];

    /// <summary>The search saved before is this one, name and all - saving would change nothing.</summary>
    private bool Same(SavedQuery before) =>
        string.Equals(before.Query, _query, StringComparison.Ordinal)
        && string.Equals(before.Name, SavedQueries.Tidy(_name), StringComparison.Ordinal);

    private void Changed()
    {
        RaiseErrors(nameof(Name));
        Raise(nameof(Problem));
        Raise(nameof(Replacing));
        Raise(nameof(Action));
        Raise(nameof(CanSave));
    }
}
