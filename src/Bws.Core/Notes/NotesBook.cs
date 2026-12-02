namespace Bws.Core.Notes;

/// <summary>
/// Everything the tags and notes file holds: the notes of every entry somebody wrote about, by service
/// name. The name is the identity (<c>ADR-14</c>), compared without regard to case like everywhere else
/// in this tool, and kept in the spelling it was last written with.
///
/// <b>Sorted by name</b>, so the file comes out in the same order every time and two copies of it can be
/// compared line by line - the file is meant to be kept next to runbooks (<c>docs/01</c>, H).
/// </summary>
public sealed class NotesBook
{
    private readonly SortedDictionary<string, ServiceNotes> _services;

    private NotesBook(SortedDictionary<string, ServiceNotes> services) => _services = services;

    public static NotesBook Empty { get; } = new(new SortedDictionary<string, ServiceNotes>(StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// A book of entries read from the file, made at once. <see cref="With"/> copies the whole book, so a
    /// file read through it entry by entry would copy about half the square of its length - at the ceiling
    /// of the file, tens of thousands of short entries, on every listing. The names must differ, and an
    /// entry with nothing in it is left out, as With leaves it out.
    /// </summary>
    internal static NotesBook Of(IEnumerable<KeyValuePair<string, ServiceNotes>> entries)
    {
        var services = new SortedDictionary<string, ServiceNotes>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, notes) in entries.Where(entry => !entry.Value.IsEmpty))
        {
            services.Add(name, notes);
        }

        return new NotesBook(services);
    }

    public IEnumerable<KeyValuePair<string, ServiceNotes>> Services => _services;

    public ServiceNotes For(string serviceName)
    {
        ArgumentNullException.ThrowIfNull(serviceName);

        return _services.TryGetValue(serviceName, out var notes) ? notes : ServiceNotes.Empty;
    }

    /// <summary>A copy with this entry's notes replaced - and the entry gone from the book when they are empty.</summary>
    public NotesBook With(string serviceName, ServiceNotes notes)
    {
        ArgumentNullException.ThrowIfNull(serviceName);
        ArgumentNullException.ThrowIfNull(notes);

        var copy = new SortedDictionary<string, ServiceNotes>(_services, StringComparer.OrdinalIgnoreCase);

        // Removed and added rather than assigned: an assignment keeps the key it found, so the name
        // would stay in whatever case somebody first typed it.
        copy.Remove(serviceName);

        if (!notes.IsEmpty)
        {
            copy.Add(serviceName, notes);
        }

        return new NotesBook(copy);
    }
}
