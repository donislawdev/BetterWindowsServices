using System.Text.Json;
using Bws.Core;
using Bws.Core.Notes;

namespace Bws.Cli.Tests;

/// <summary>
/// <c>bws tag</c> and <c>bws note</c> - backlog 556 part (a), owner's decision D4 of 2026-12-01: how the verbs are
/// read, what they refuse before the manager is opened, what they refuse without elevation, and the tags and the
/// note in the JSON of an entry.
/// </summary>
public sealed class NotesCommandTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "bws-cli-notes-" + Guid.NewGuid().ToString("N")[..8], "BetterWindowsServices");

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
