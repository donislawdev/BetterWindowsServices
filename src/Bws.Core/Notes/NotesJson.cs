using System.Text.Json;

namespace Bws.Core.Notes;

/// <summary>Why the text of the tags and notes file could not be taken as one.</summary>
internal sealed class NotesContentException(NotesFault fault, string detail) : Exception(detail)
{
    internal NotesFault Fault { get; } = fault;
}

/// <summary>
/// The tags and notes file as text, both ways. Frozen in <c>docs/02</c> as schema 1:
///
/// <code>
/// { "schemaVersion": 1,
///   "services": { "Spooler": { "tags": ["prod"], "note": "Restart only after 22:00" } } }
/// </code>
///
/// <para>
/// <b>Read by hand rather than by the serializer</b>, because the file is one an administrator may edit
/// in a text editor and every way it can be wrong deserves a sentence naming the entry, not an exception
/// about a type. What a property this build does not know is not an error - a later schema 1 build may
/// add one, and a schema it does not know is refused as newer rather than guessed at.
/// </para>
/// </summary>
internal static class NotesJson
{
    internal const int SchemaVersion = 1;

    private static readonly JsonWriterOptions Writing = new()
    {
        Indented = true,

        // Letters as themselves, the way the snapshot writes them (SnapshotJson): the file is read by
        // people as well as by this tool, and a Polish tag should read as itself, not as escapes.
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// A key written twice is refused, for the reason a name written twice is: this program never writes one,
    /// and reading either of the two would drop the other from the file at the next change - a note somebody
    /// wrote, gone because a merge kept both sides.
    /// </summary>
    private static readonly JsonDocumentOptions Reading = new() { MaxDepth = 8, AllowDuplicateProperties = false };

    internal static string Write(NotesBook book)
    {
        using var buffer = new MemoryStream();
        using var writer = new Utf8JsonWriter(buffer, Writing);

        writer.WriteStartObject();
        writer.WriteNumber("schemaVersion", SchemaVersion);
        writer.WriteStartObject("services");

        foreach (var (name, notes) in book.Services)
        {
            Service(writer, name, notes);
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.Flush();

        return System.Text.Encoding.UTF8.GetString(buffer.ToArray()) + Environment.NewLine;
    }

    private static void Service(Utf8JsonWriter writer, string name, ServiceNotes notes)
    {
        writer.WriteStartObject(name);

        if (notes.Tags.Count > 0)
        {
            writer.WriteStartArray("tags");
            notes.Tags.ToList().ForEach(writer.WriteStringValue);
            writer.WriteEndArray();
        }

        if (notes.Note is { } note)
        {
            writer.WriteString("note", note);
        }

        writer.WriteEndObject();
    }

    /// <exception cref="NotesContentException">The text is not a tags and notes file this build reads.</exception>
    internal static NotesBook Read(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text, Reading);

            return Read(document.RootElement);
        }
        catch (JsonException broken)
        {
            throw new NotesContentException(NotesFault.NotNotes, JsonTrouble.Said(broken));
        }
        catch (InvalidOperationException broken)
        {
            // HALF OF A SURROGATE PAIR, written as an escape, is valid JSON and is no text, and the reader
            // throws this the moment it makes one a string. Every kind below is asked before a value is
            // read, so nothing else here can throw it. Found on 2026-12-22 by the first property over this
            // file: one such escape ended every bws list with code 1 and no list. PreferencesDocument.Open
            // meets the same thing in the same way.
            throw new NotesContentException(NotesFault.NotNotes, broken.Message);
        }
    }

    private static NotesBook Read(JsonElement root)
    {
        var schema = Schema(root);

        if (schema > SchemaVersion)
        {
            throw new NotesContentException(NotesFault.Newer, "schemaVersion " + schema.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        if (!root.TryGetProperty("services", out var services))
        {
            return NotesBook.Empty;
        }

        if (services.ValueKind != JsonValueKind.Object)
        {
            throw new NotesContentException(NotesFault.NotNotes, "services is not an object");
        }

        return Services(services);
    }

    /// <summary>
    /// The schema the file says it is written in. <b>Its kind is asked first</b>, because TryGetInt32
    /// throws on a string rather than saying no, and "1" in quotes is a mistake a hand can make.
    /// </summary>
    private static int Schema(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object
        && root.TryGetProperty("schemaVersion", out var version)
        && version.ValueKind == JsonValueKind.Number
        && version.TryGetInt32(out var schema)
        && schema >= 1
            ? schema
            : throw new NotesContentException(NotesFault.NotNotes, "no schemaVersion this build knows");

    /// <summary>
    /// Every entry, into a book made once. A name written twice is refused even when one of the two
    /// holds nothing, since which of them was meant cannot be told.
    /// </summary>
    private static NotesBook Services(JsonElement services)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var entries = new List<KeyValuePair<string, ServiceNotes>>();

        foreach (var service in services.EnumerateObject())
        {
            if (!seen.Add(service.Name))
            {
                throw new NotesContentException(NotesFault.NotNotes, service.Name + " is named twice");
            }

            entries.Add(new(service.Name, Entry(service)));
        }

        return NotesBook.Of(entries);
    }

    private static ServiceNotes Entry(JsonProperty service)
    {
        var value = service.Value;

        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new NotesContentException(NotesFault.NotNotes, service.Name + " is not an object");
        }

        var tags = new List<string>();

        if (value.TryGetProperty("tags", out var list))
        {
            if (list.ValueKind != JsonValueKind.Array || list.EnumerateArray().Any(tag => tag.ValueKind != JsonValueKind.String))
            {
                throw new NotesContentException(NotesFault.NotNotes, "the tags of " + service.Name + " are not a list of words");
            }

            tags.AddRange(list.EnumerateArray().Select(tag => tag.GetString()!));
        }

        string? note = null;

        if (value.TryGetProperty("note", out var written) && written.ValueKind != JsonValueKind.Null)
        {
            if (written.ValueKind != JsonValueKind.String)
            {
                throw new NotesContentException(NotesFault.NotNotes, "the note of " + service.Name + " is not text");
            }

            note = written.GetString();
        }

        return new ServiceNotes(tags, note);
    }
}
