namespace Bws.Gui.ViewModels;

/// <summary>
/// What every filter over a table does the same way: it holds the choices under "Show", takes the words typed into
/// the search beside them, and tells the screen that the rows changed.
///
/// Its own type since the third table that can be narrowed, which is when the project's GUI rule 2 makes a thing a
/// component. Which rows are left, and every word somebody reads, stay with the table's own filter.
/// </summary>
public abstract class RowFilter : Observable, IRowChoices
{
    private IReadOnlyList<IReadOnlyList<RowChoice>> _groups = [];
    private string _searchText = string.Empty;

    /// <inheritdoc />
    public IReadOnlyList<IReadOnlyList<RowChoice>> Groups
    {
        get => _groups;
        private protected set => Set(ref _groups, value);
    }

    /// <inheritdoc />
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (!Set(ref _searchText, value ?? string.Empty))
            {
                return;
            }

            Words = RowSearch.Words(_searchText);

            Show();
        }
    }

    /// <inheritdoc />
    public abstract string Button { get; }

    /// <inheritdoc />
    public abstract string Hint { get; }

    /// <inheritdoc />
    public abstract string Showing { get; }

    /// <inheritdoc />
    public abstract bool Offered { get; }

    /// <inheritdoc />
    public abstract string SearchHint { get; }

    /// <inheritdoc />
    public abstract string SearchTip { get; }

    /// <summary>The words in the search, none while it is empty.</summary>
    private protected string[] Words { get; private set; } = [];

    /// <summary>Puts into the table the rows the ticks and the search leave, in the table's own order.</summary>
    private protected abstract void Fill();

    /// <summary>The rows worked out again, and the two sentences about them.</summary>
    private protected void Show()
    {
        Fill();

        Raise(nameof(Button));
        Raise(nameof(Showing));
    }
}
