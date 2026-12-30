
namespace Bws.Screens;

/// <summary>
/// Everything the details say of one service. What did not change is not said again, so a button somebody stands on stays
/// where it is while the service starts or stops.
/// </summary>
public sealed class PaneOne : Observable
{
    /// <summary>Up to this many of the latest changes stand here before the rest is asked for.</summary>
    private const int FirstChanges = 3;

    /// <summary>The columns whose words stand in the panel before anybody asks for more.</summary>
    private static readonly string[] Said = ["status", "startType", "account", "description", "processId", "memory", "triggers", "binaryPath", "tags", "note"];

    private readonly Chosen _chosen;
    private EntryRow? _row;
    private Ties _ties = Ties.None;
    private string _name = string.Empty;
    private string _serviceName = string.Empty;
    private ServiceState _state = ServiceState.None;
    private string _about = string.Empty;
    private string _notice = string.Empty;
    private IReadOnlyList<PaneFact> _facts = [];
    private IReadOnlyList<PaneTie> _tied = [];
    private PaneFile _file = PaneFile.None;
    private PaneChanges _changes = PaneChanges.None;
    private PaneNotes _notes = PaneNotes.Nothing;
    private IReadOnlyList<DetailSection> _values = [];
    private bool _everyChange;
    private bool _everyValue;

    internal PaneOne(Chosen chosen)
    {
        ArgumentNullException.ThrowIfNull(chosen);

        _chosen = chosen;
        _chosen.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName is nameof(Chosen.Sections) or nameof(Chosen.Notice))
            {
                Fill();
            }
        };
    }

    public string Name
    {
        get => _name;
        private set => Set(ref _name, value);
    }

    public string ServiceName
    {
        get => _serviceName;
        private set => Set(ref _serviceName, value);
    }

    public ServiceState State
    {
        get => _state;
        private set => Set(ref _state, value);
    }

    /// <summary>What its author says it does.</summary>
    public string About
    {
        get => _about;
        private set => Set(ref _about, value);
    }

    /// <summary>It is gone, or a part of it could not be read. Nothing most of the time.</summary>
    public string Notice
    {
        get => _notice;
        private set => Set(ref _notice, value);
    }

    public IReadOnlyList<PaneFact> Facts
    {
        get => _facts;
        private set => SetList(ref _facts, value, nameof(Facts));
    }

    /// <summary>What it needs, and what needs it.</summary>
    public IReadOnlyList<PaneTie> Tied
    {
        get => _tied;
        private set => SetList(ref _tied, value, nameof(Tied));
    }

    public PaneFile File
    {
        get => _file;
        private set => Set(ref _file, value);
    }

    public PaneChanges Changes
    {
        get => _changes;
        private set => Set(ref _changes, value);
    }

    public PaneNotes Notes
    {
        get => _notes;
        private set => Set(ref _notes, value);
    }

    /// <summary>The values that are not said above them, and nothing until somebody asks for them.</summary>
    public IReadOnlyList<DetailSection> Values
    {
        get => _values;
        private set => Set(ref _values, value);
    }

    public bool EveryChange
    {
        get => _everyChange;
        set
        {
            if (Set(ref _everyChange, value))
            {
                Changes = ReadChanges();
            }
        }
    }

    public bool EveryValue
    {
        get => _everyValue;
        set
        {
            if (Set(ref _everyValue, value))
            {
                Values = ReadValues();
            }
        }
    }

    internal EntryRow? Row => _row;

    /// <summary>Another service, or the same one with what it is tied to worked out again.</summary>
    internal void Show(EntryRow row, Ties ties)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(ties);

        _ties = ties;
        if (ReferenceEquals(row, _row) && _chosen.Showing)
        {
            Fill();
            return;
        }

        _row = row;
        EveryChange = false;
        _chosen.Row = row;
        _chosen.Show();
    }

    /// <summary>Nobody looks at it any more, so nothing more is read about it.</summary>
    internal void Leave()
    {
        _row = null;
        _chosen.Hide();
    }

    private void Fill()
    {
        if (_row is not { } row)
        {
            return;
        }

        Name = row.DisplayName;
        ServiceName = row.ServiceName;
        State = ServiceState.Of(row, _ties);
        About = Columns.Of("description")!.Reads(row.Entry) is { Length: > 0 } about ? about : Texts.Of("gui.pane.about.none");
        Notice = _chosen.Notice.Length == 0 && row.Entry.IsDriver ? Texts.Of("gui.action.onlyDrivers") : _chosen.Notice;
        Facts = PaneFacts.Of(row.Entry);
        Tied = [PaneTie.NeedsOf(row, _ties), PaneTie.NeededBy(row, _ties)];
        File = PaneFile.Of(row.Entry, _chosen.IsReading);
        Changes = ReadChanges();
        Notes = PaneNotes.Of(row.Entry);
        Values = ReadValues();
    }

    /// <summary>
    /// What the panel says already is not said twice. A value that says more there than here stays: the account is "Local
    /// System" above, and "Local System (LocalSystem)" among the values.
    /// </summary>
    private IReadOnlyList<DetailSection> ReadValues()
    {
        if (!EveryValue || _row is not { } row)
        {
            return [];
        }

        var said = Said.Select(id => Columns.Of(id)!).Select(column => (Texts.Of(column.LabelKey), column.Reads(row.Entry))).ToList();

        return
        [
            .. _chosen.Sections
                .Select(section => section.Without(line => said.Contains((line.Label, line.Value))))
                .Where(section => section.Lines.Count > 0 || section.Note.Length > 0)
        ];
    }

    private PaneChanges ReadChanges() => PaneChanges.Of(_chosen.Changes, EveryChange ? int.MaxValue : FirstChanges);

    private void SetList<T>(ref IReadOnlyList<T> field, IReadOnlyList<T> value, string property)
    {
        if (!field.SequenceEqual(value))
        {
            field = value;
            Raise(property);
        }
    }
}
