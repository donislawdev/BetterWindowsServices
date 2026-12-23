using System.Text;
using Bws.Core.Notes;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>
/// The tags and notes file, damaged and written by hand. An administrator may open it in an editor, every
/// listing reads it, and the next change writes the whole of it again - so a file read wrongly is not only
/// shown wrongly, it is somebody's words gone at the next <c>bws tag</c>.
/// </summary>
public sealed class NotesFilePropertyTests
{
    /// <summary>
    /// Damaged anywhere, twice over: a book or a refusal in a person's words, never an exception of another
    /// kind, and a book that comes back is a book that goes round.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_damaged_file_is_a_book_or_a_refusal_in_words()
    {
        var original = NotesJson.Write(Kept);

        Gen.Select(Damaged.In(original), Damaged.In(original)).Searched(
            damage =>
            {
                var (first, second) = damage;
                var once = first.To(original, '}');

                // The second was drawn for the whole text, and the first may have left less of it.
                var twice = (second with { At = Math.Min(second.At, once.Length) }).To(once, '\\');

                return Read(twice) is not { } book || Same(book, NotesJson.Read(NotesJson.Write(book)));
            },
            new(20_000) { Print = damage => $"{damage.Item1}, then {damage.Item2}" });
    }

    /// <summary>One value of a file that still parses replaced by an odd one - refused, or a book that goes round.</summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_file_with_one_odd_value_is_a_book_or_a_refusal_in_words()
    {
        Damaged.Swapped(NotesJson.Write(Kept)).Searched(
            text => Read(text) is not { } book || Same(book, NotesJson.Read(NotesJson.Write(book))),
            new(5_000) { Print = text => text });
    }

    /// <summary>
    /// A file put together from pieces that are each known to be right or wrong. One wrong piece refuses the
    /// whole file, and with none the book holds exactly what was written - the answer is worked out from the
    /// pieces, never by reading the text.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_file_written_by_hand_is_read_whole_or_refused_whole()
    {
        Written.Searched(
            file =>
            {
                var read = Read(file.Text);

                return file.Owed is { } owed ? read is not null && Same(owed, read) : read is null;
            },
            new(20_000) { Print = file => file.Text });
    }

    /// <summary>
    /// The two that ended a listing with code 1 and no list, and the two that dropped somebody's words without
    /// saying so, until 2026-12-22 - written out, so each has a test naming it.
    /// </summary>
    [Theory]
    [InlineData("""{"schemaVersion":1,"services":{"Spooler":{"note":"\ud800"}}}""")]
    [InlineData("""{"schemaVersion":1,"services":{"\udc00":{"tags":["x"]}}}""")]
    [InlineData("""{"schemaVersion":1,"services":{"Spooler":{"note":"after 22:00","note":"after 23:00"}}}""")]
    [InlineData("""{"schemaVersion":1,"services":{"Spooler":{"tags":["x"]}},"services":{}}""")]
    public void A_character_that_is_none_and_a_key_written_twice_are_refused(string text)
    {
        Assert.Equal(NotesFault.NotNotes, Assert.Throws<NotesContentException>(() => NotesJson.Read(text)).Fault);
    }

    /// <summary>
    /// Whatever a file holds, no refusal carries a word from inside the program that read it. A position is
    /// kept, counted the way an editor counts.
    /// </summary>
    [Fact]
    public void A_refusal_says_where_and_nothing_about_the_reader()
    {
        var refused = Assert.Throws<NotesContentException>(() => NotesJson.Read("{\r\n  \"schemaVersion\": 1,\r\n  oops\r\n}"));

        Assert.Equal("'o' is an invalid start of a property name. Line 3, position 3.", refused.Message);
    }

    private static NotesBook? Read(string text)
    {
        try
        {
            return NotesJson.Read(text);
        }
        catch (NotesContentException refused)
        {
            // Any other exception leaves here and fails the property, which is the point of it.
            return Damaged.IsASentence(refused.Message)
                ? null
                : throw new InvalidOperationException("The refusal is no sentence for a person: " + refused.Message, refused);
        }
    }

    private static bool Same(NotesBook one, NotesBook other) => Said(one) == Said(other);

    private static string Said(NotesBook book) => string.Join(
        '\n', book.Services.Select(service => $"{service.Key}|{string.Join('|', service.Value.Tags)}|{service.Value.Note ?? "none"}"));

    /// <summary>A letter outside ASCII and one outside the first plane, so a cut can land inside either.</summary>
    private static readonly NotesBook Kept = NotesBook.Empty
        .With("Spooler", new ServiceNotes(["prod", "caf" + (char)0xE9], "Restart only after 22:00\r\n\"quoted\" \\ slash"))
        .With("Audiosrv", new ServiceNotes([], "Sound " + char.ConvertFromUtf32(0x1F527)))
        .With("W32Time", new ServiceNotes(["time", "sql stack"], null));

    /// <summary>One value as it is typed, and what it means - or null where it means the file is no good.</summary>
    private sealed record Piece<T>(string Typed, T? Means) where T : class;

    private sealed record HandWritten(string Text, NotesBook? Owed);

    private sealed record Service(string Text, string? Name, ServiceNotes? Notes);

    private static readonly Gen<Piece<string>> Name = Gen.Frequency(
        (8, Gen.OneOf("Spooler", "SPOOLER", "BITS", "W32Time", "Name with spaces", "").Select(name => new Piece<string>(Quoted(name), name))),
        (1, Gen.Const(new Piece<string>("\"\\ud800\"", null))));

    private static readonly Gen<Piece<string[]>> Tags = Gen.OneOf(
        new Piece<string[]>("", []),
        new Piece<string[]>("\"tags\": []", []),
        new Piece<string[]>("\"tags\": [\"prod\", \"web\"]", ["prod", "web"]),
        new Piece<string[]>("\"tags\": [\"Prod\", \"prod\"]", ["Prod"]),
        new Piece<string[]>("\"tags\": [\"a\\u0007\"]", ["a\a"]),
        new Piece<string[]>("\"tags\": \"prod\"", null),
        new Piece<string[]>("\"tags\": null", null),
        new Piece<string[]>("\"tags\": [\"a\", 5]", null),
        new Piece<string[]>("\"tags\": [[\"a\"]]", null),
        new Piece<string[]>("\"tags\": [\"\\udc00\"]", null),
        new Piece<string[]>("\"tags\": [\"a\"], \"tags\": [\"b\"]", null));

    private static readonly Gen<Piece<string>> Note = Gen.OneOf(
        new Piece<string>("", ""),
        new Piece<string>("\"note\": null", ""),
        new Piece<string>("\"note\": \"\"", ""),
        new Piece<string>("\"note\": \"after 22:00\"", "after 22:00"),
        new Piece<string>("\"note\": 5", null),
        new Piece<string>("\"note\": {}", null),
        new Piece<string>("\"note\": \"\\ud83d\"", null),
        new Piece<string>("\"note\": \"a\", \"note\": \"a\"", null));

    private static readonly Gen<string> Unknown = Gen.OneOf("", "", "\"colour\": \"red\"", "\"later\": {\"a\": [1, null]}");

    private static readonly Gen<Service> AService = Gen.Select(Name, Tags, Note, Unknown).Select(parts =>
    {
        var (name, tags, note, unknown) = parts;
        var inside = string.Join(", ", new[] { unknown, tags.Typed, note.Typed }.Where(part => part.Length > 0));

        return new Service(
            $"{name.Typed}: {{ {inside} }}",
            name.Means,
            tags.Means is null || note.Means is null ? null : new ServiceNotes(tags.Means, note.Means));
    });

    private static readonly Gen<HandWritten> Written = Gen.Select(AService.List[0, 3], Gen.Int[0, 11]).Select(drawn =>
    {
        var (services, schema) = drawn;

        // One in twelve files says its schema in a way this build does not read, which refuses it by itself.
        var version = schema switch { 0 => "\"1\"", 1 => "2", _ => "1" };
        var text = $"{{ \"schemaVersion\": {version}, \"services\": {{ {string.Join(", ", services.Select(service => service.Text))} }} }}";

        var twice = services.Select(service => service.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != services.Count;

        return version != "1" || twice || services.Exists(service => service.Name is null || service.Notes is null)
            ? new HandWritten(text, null)
            : new HandWritten(text, services.Aggregate(NotesBook.Empty, (book, service) => book.With(service.Name!, service.Notes!)));
    });

    private static string Quoted(string text) => new StringBuilder().Append('"').Append(text).Append('"').ToString();

    /// <summary>
    /// Tags and notes put on and taken off in any order, written to the file and read back after every change, beside
    /// a plain dictionary. Every change writes the whole file again, so a slip in one of them loses somebody's words
    /// about another service.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void Tags_and_notes_changed_in_any_order_are_the_ones_a_plain_dictionary_would_hold()
    {
        AStep.List[1, 15].Searched(Holds, new(4_000) { Print = steps => string.Join(", then ", steps) });
    }

    private static bool Holds(List<Step> steps)
    {
        var book = NotesBook.Empty;
        var plain = new SortedDictionary<string, Plain>(StringComparer.OrdinalIgnoreCase);

        foreach (var step in steps)
        {
            var asked = Asked(book.For(step.Service), step);
            var owed = plain.GetValueOrDefault(step.Service, new Plain([], null)).After(step);

            if (asked is null != owed is null)
            {
                return false;
            }

            if (asked is not null)
            {
                book = NotesJson.Read(NotesJson.Write(book.With(step.Service, asked)));
                plain[step.Service] = owed!;
            }

            if (!book.Services.Select(service => Said(service.Key, service.Value.Tags, service.Value.Note)).SequenceEqual(
                plain.Where(service => service.Value.Tags.Count > 0 || service.Value.Note is not null)
                    .Select(service => Said(service.Key, service.Value.Tags, service.Value.Note))))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>What both interfaces do with a change: ask whether it may be made, and make it.</summary>
    private static ServiceNotes? Asked(ServiceNotes before, Step step)
    {
        var tidy = step.Words.Select(ServiceNotes.Tidy);

        return step.What switch
        {
            Does.Tag => before.WhyNotTags(step.Words) is null ? before.WithTags(tidy) : null,
            Does.Untag => before.WithoutTags(tidy),
            _ => ServiceNotes.WhyNotNote(step.Words[0]) is null ? before.WithNote(step.Words[0]) : null
        };
    }

    /// <summary>The name in one case, because the book keeps the case of whoever wrote last and the dictionary the first.</summary>
    private static string Said(string service, IReadOnlyList<string> tags, string? note) =>
        $"{service.ToUpperInvariant()}|{string.Join('|', tags)}|{note ?? "none"}";

    private enum Does
    {
        Tag,
        Untag,
        Note
    }

    private sealed record Step(string Service, Does What, List<string> Words)
    {
        public override string ToString() => $"{What} {Service} <{string.Join("> <", Words)}>";
    }

    /// <summary>One service in the plain dictionary, and the rules written out a second time.</summary>
    private sealed record Plain(List<string> Tags, string? Note)
    {
        internal Plain? After(Step step) => step.What switch
        {
            Does.Note => Noted(step.Words[0]),
            Does.Tag => Tagged([.. step.Words.Select(word => word.Trim())]),
            _ => this with { Tags = [.. Tags.Where(tag => !step.Words.Exists(word => Same(word.Trim(), tag)))] }
        };

        private Plain? Noted(string note) =>
            Bell(note) || note.Length > 2_000 ? null : this with { Note = note.Length == 0 ? null : note };

        private Plain? Tagged(List<string> added)
        {
            var tags = new List<string>(Tags);

            foreach (var tag in added.Where(tag => !tags.Exists(one => Same(one, tag))))
            {
                tags.Add(tag);
            }

            return added.Exists(tag => tag.Length is 0 or > 40 || Bell(tag)) || tags.Count > 20 ? null : this with { Tags = tags };
        }

        private static bool Bell(string text) => text.Contains('\a', StringComparison.Ordinal);

        private static bool Same(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Few tags, so that one comes twice and is taken off again - and numbered ones, enough to reach the bound.</summary>
    private static readonly Gen<string> Tag = Gen.Frequency(
        (6, Gen.OneOf("prod", "PROD", " prod ", "sql stack", "web")),
        (4, Gen.Int[0, 30].Select(number => $"tag{number}")),
        (1, Gen.OneOf("", "  ", "a\ab", new string('t', 40), new string('t', 41))));

    private static readonly Gen<string> Text = Gen.OneOf(
        "", "after 22:00", "two\r\nlines\tand a tab", "\"quoted\" \\ slash", "bell \a", new string('n', 2_000), new string('n', 2_001));

    private static readonly Gen<Step> AStep =
        from service in Gen.OneOf("Spooler", "SPOOLER", "BITS")
        from what in Gen.OneOf(Does.Tag, Does.Tag, Does.Untag, Does.Note)
        from tags in Tag.List[1, 6]
        from note in Text
        select new Step(service, what, what == Does.Note ? [note] : tags);
}
