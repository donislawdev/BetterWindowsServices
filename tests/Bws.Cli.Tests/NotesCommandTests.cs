using System.Text.Json;
using Bws.Core;
using Bws.Core.History;
using Bws.Core.Notes;

namespace Bws.Cli.Tests;

/// <summary>
/// <c>bws tag</c> and <c>bws note</c> - backlog 556 part (a), owner's decision D4 of 2026-12-01: how the verbs are
/// read, what they refuse before the manager is opened, what they refuse without elevation, and the tags and the
/// note in the JSON of an entry.
/// </summary>
[Collection(nameof(SharedConsole))]
public sealed class NotesCommandTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "bws-cli-notes-" + Guid.NewGuid().ToString("N")[..8], "BetterWindowsServices");

    /// <summary>
    /// The folder above the administrators' folder is there, as ProgramData is on every Windows - the
    /// folder itself is never made over a missing one, and an elevated run would refuse on that instead
    /// of writing.
    /// </summary>
    public NotesCommandTests() => Directory.CreateDirectory(Path.GetDirectoryName(_home)!);

    public void Dispose()
    {
        var parent = Path.GetDirectoryName(_home)!;

        if (Directory.Exists(parent))
        {
            Directory.Delete(parent, recursive: true);
        }
    }

    [Fact]
    public void Every_word_after_the_name_is_a_tag_and_remove_takes_them_off()
    {
        var added = CommandLine.Read(["tag", "Spooler", "prod", "do not touch"]);
        var removed = CommandLine.Read(["TAG", "spooler", "--remove", "prod"]);
        var note = CommandLine.Read(["note", "Spooler", "Restart only after 22:00"]);

        Assert.True(added.NothingWrong);
        Assert.Equal(CommandKind.Tag, added.Kind);
        Assert.Equal("Spooler", added.ServiceName);
        Assert.Equal(["prod", "do not touch"], added.Notes.Words);
        Assert.False(added.Notes.Remove);
        Assert.False(added.IsWrite);

        Assert.True(removed.NothingWrong);
        Assert.True(removed.Notes.Remove);
        Assert.Equal(["prod"], removed.Notes.Words);

        Assert.Equal(CommandKind.Note, note.Kind);
        Assert.Equal(["Restart only after 22:00"], note.Notes.Words);

        // On every other verb the words are not tags and --remove is not an option of theirs.
        Assert.Equal(["--remove"], CommandLine.Read(["list", "--remove"]).Misplaced);
        Assert.Empty(CommandLine.Read(["show", "Spooler"]).Notes.Words);
    }

    [Theory]
    [InlineData("tag")]
    [InlineData("note")]
    [InlineData("tag Spooler")]
    [InlineData("tag Spooler --remove")]
    [InlineData("note Spooler")]
    [InlineData("note Spooler two pieces")]
    [InlineData("note Spooler --remove old")]
    [InlineData("tag Spooler 01234567890123456789012345678901234567890")]
    public void A_tag_or_note_ask_that_cannot_be_carried_out_is_refused_before_the_manager(string line)
    {
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(line.Split(' '))));
    }

    [Theory]
    [InlineData("tag Spooler prod")]
    [InlineData("tag Spooler --remove prod web")]
    [InlineData("note Spooler restart-after-22")]
    [InlineData("note Spooler --remove")]
    public void A_whole_ask_goes_on_to_the_manager(string line)
    {
        // The canary for the theory above: the same verbs, asked properly, are not refused.
        Assert.Null(Refusals.Answer(CommandLine.Read(line.Split(' '))));
    }

    [Fact]
    public void A_name_with_a_space_is_quoted_in_the_command_a_refusal_suggests()
    {
        var spaced = Heard(() => Refusals.Answer(CommandLine.Read(["note", "AMD Crash Defender Service"])));
        var plain = Heard(() => Refusals.Answer(CommandLine.Read(["note", "Spooler"])));

        Assert.Contains("bws note \"AMD Crash Defender Service\" \"Restart only after 22:00\"", spaced, StringComparison.Ordinal);

        // Canary: a name that needs no quotes gets none, so the line above is about the space.
        Assert.Contains("bws note Spooler \"Restart only after 22:00\"", plain, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_elevation_nothing_is_written_and_a_name_nobody_has_is_a_mistake()
    {
        var entries = new[] { Entries.Plain("Spooler", "Print Spooler") };

        var (refused, code) = NotesCommand.Run(CommandLine.Read(["tag", "Spooler", "prod"]), entries, _home, elevated: false);
        var (missing, mistake) = NotesCommand.Run(CommandLine.Read(["tag", "Nobody", "prod"]), entries, _home, elevated: true);

        Assert.Null(refused);
        Assert.Equal(ExitCode.Runtime, code);
        Assert.False(Directory.Exists(_home));
        Assert.Null(missing);
        Assert.Equal(ExitCode.Usage, mistake);
    }

    [Fact]
    public void Tags_are_written_and_said_back_or_the_write_is_refused_without_rights()
    {
        var entries = new[] { Entries.Plain("Spooler", "Print Spooler") };

        var (said, code) = NotesCommand.Run(CommandLine.Read(["tag", "spooler", "prod", " web "]), entries, _home, elevated: true);

        if (!Session.IsElevated())
        {
            // The process is not elevated even though the argument says so - the folder refuses, and that is
            // a fault said on the error channel, never a success.
            Assert.Null(said);
            Assert.Equal(ExitCode.Runtime, code);
            return;
        }

        Assert.Equal(ExitCode.Ok, code);
        Assert.Contains("prod, web", said, StringComparison.Ordinal);
        Assert.Equal(["prod", "web"], NotesFile.Read(_home).Book!.For("Spooler").Tags);
    }

    /// <summary>
    /// The verbs that say "no such entry" without the full account of the reading: a session without
    /// administrator rights may simply not have been shown the entry, so the sentence about that stands
    /// under the refusal. Asked with rights as well, which is what keeps the first half from being true of a
    /// line printed always.
    /// </summary>
    [Fact]
    public void A_name_nobody_finds_says_what_this_session_cannot_see_and_only_without_rights()
    {
        var entries = new[] { Entries.Plain("Spooler", "Print Spooler") };
        var hidden = Texts.Of("cli.warning.notElevated");

        foreach (var elevated in new[] { false, true })
        {
            var tag = Heard(() => NotesCommand.Run(CommandLine.Read(["tag", "Nobody", "prod"]), entries, _home, elevated).Exit);
            var history = Heard(() => HistoryCommand.Run(
                CommandLine.Read(["history", "Nobody"]), new NothingRecorded(), new SystemClock(), () => ["Spooler"], elevated).Exit);

            Assert.Contains("Nobody", tag, StringComparison.Ordinal);
            Assert.Contains("Nobody", history, StringComparison.Ordinal);
            Assert.Equal(!elevated, tag.Contains(hidden, StringComparison.Ordinal));
            Assert.Equal(!elevated, history.Contains(hidden, StringComparison.Ordinal));
        }
    }

    private sealed class NothingRecorded : IChangeHistoryReader
    {
        public ChangeHistory Read() =>
            new(new LogCoverage { Name = "System", ReachesBack = null, Overwritten = false, Full = false, Mode = LogMode.Circular }, []);
    }

    /// <summary>What the error channel heard while the answer was given.</summary>
    private static string Heard(Func<int?> answer)
    {
        var was = Console.Error;
        using var error = new StringWriter();

        Console.SetError(error);

        try
        {
            _ = answer();

            return error.ToString();
        }
        finally
        {
            Console.SetError(was);
        }
    }

    [Fact]
    public void The_json_of_an_entry_carries_its_tags_and_note_and_says_when_the_file_could_not_be_read()
    {
        var tagged = Entries.Plain("Spooler", "Print Spooler") with
        {
            Tags = Reading<IReadOnlyList<string>>.Present(["prod"]),
            Note = Reading<string>.Present("after 22:00")
        };
        var refused = Entries.Plain("Spooler", "Print Spooler") with
        {
            Tags = Reading<IReadOnlyList<string>>.Denied(AccessDenied.Code, "not trusted"),
            Note = Reading<string>.Denied(AccessDenied.Code, "not trusted")
        };
        var untagged = Entries.Plain("Spooler", "Print Spooler") with
        {
            Tags = Reading<IReadOnlyList<string>>.Absent(),
            Note = Reading<string>.Absent()
        };

        using var written = JsonDocument.Parse(ListingJson.One(tagged));
        using var unread = JsonDocument.Parse(ListingJson.One(refused));
        using var none = JsonDocument.Parse(ListingJson.One(untagged));

        Assert.Equal("prod", written.RootElement.GetProperty("tags")[0].GetString());
        Assert.Equal("after 22:00", written.RootElement.GetProperty("note").GetString());
        Assert.Equal(AccessDenied.Code, unread.RootElement.GetProperty("unreadable").GetProperty("tags").GetProperty("errorCode").GetInt32());
        Assert.True(unread.RootElement.GetProperty("unreadable").TryGetProperty("note", out _));
        Assert.False(none.RootElement.TryGetProperty("tags", out _));
        Assert.False(none.RootElement.TryGetProperty("note", out _));

        // The snapshot's own document never carries them - a tag is not the state of the service.
        Assert.DoesNotContain("Tags", JsonSerializer.Serialize(Bws.Core.Snapshots.EntryDocument.From(tagged)), StringComparison.OrdinalIgnoreCase);
    }
}
