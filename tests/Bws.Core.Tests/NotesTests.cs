using System.Security.AccessControl;
using System.Security.Principal;
using Bws.Core.Notes;

namespace Bws.Core.Tests;

/// <summary>
/// Tags and notes - backlog 556 (a), owner's decisions D2, D4, D5 and D6 of 2026-12-01. The words of a
/// person about an entry, kept in one file of the machine, read by everybody and changed only elevated.
///
/// <para>
/// The file tests run under a folder of their own in the temporary directory. A folder the test makes
/// itself is one somebody other than the three can change, so it must be refused - that part runs with
/// or without elevation. The round trip through <see cref="AdministratorsFolder.Prepare"/> needs
/// elevation, and without it the test asserts the refusal instead, the way the folder tests do.
/// </para>
/// </summary>
public sealed class NotesTests : IDisposable
{
    private readonly string _parent = Path.Combine(Path.GetTempPath(), "bws-notes-" + Guid.NewGuid().ToString("N")[..8]);

    public NotesTests() => Directory.CreateDirectory(_parent);

    public void Dispose() => Directory.Delete(_parent, recursive: true);

    [Fact]
    public void Tags_are_one_word_whatever_the_case_and_keep_the_spelling_first_written()
    {
        var notes = ServiceNotes.Empty.WithTags(["Prod", "sql stack"]).WithTags(["prod", "PROD", "web"]);

        Assert.Equal(["Prod", "sql stack", "web"], notes.Tags);
        Assert.Equal(["sql stack"], notes.WithoutTags(["PROD", "WEB"]).Tags);
        Assert.True(notes.WithoutTags(notes.Tags).WithNote("").IsEmpty);
    }

    [Theory]
    [InlineData("   ", NotesMistake.EmptyTag)]
    [InlineData("0123456789012345678901234567890123456789x", NotesMistake.TagTooLong)]
    [InlineData("bell\a", NotesMistake.ControlCharacter)]
    public void A_tag_that_cannot_be_kept_says_why(string tag, NotesMistake mistake)
    {
        Assert.Equal(mistake, ServiceNotes.Empty.WhyNotTags([tag]));

        // Canary: the longest tag allowed, with spaces around it that are not kept, is fine.
        Assert.Null(ServiceNotes.Empty.WhyNotTags(["  " + new string('a', ServiceNotes.LongestTag) + "  "]));
    }

    [Fact]
    public void More_tags_than_the_limit_are_refused_counting_the_ones_already_there()
    {
        var full = ServiceNotes.Empty.WithTags([.. Enumerable.Range(1, ServiceNotes.MostTags).Select(n => "t" + n)]);

        Assert.Equal(NotesMistake.TooManyTags, full.WhyNotTags(["one more"]));
        Assert.Null(full.WhyNotTags(["T1"]));
    }

    [Fact]
    public void A_note_may_hold_lines_and_tabs_but_no_other_control_character()
    {
        Assert.Null(ServiceNotes.WhyNotNote("Restart only after 22:00.\r\n\tBilling runs at 2:00."));
        Assert.Equal(NotesMistake.ControlCharacter, ServiceNotes.WhyNotNote("escape \u001b[2J"));
        Assert.Equal(NotesMistake.NoteTooLong, ServiceNotes.WhyNotNote(new string('n', ServiceNotes.LongestNote + 1)));
        Assert.Null(ServiceNotes.WhyNotNote(new string('n', ServiceNotes.LongestNote)));
    }

    [Fact]
    public void The_book_finds_an_entry_whatever_the_case_and_drops_one_left_with_nothing()
    {
        var book = NotesBook.Empty
            .With("spooler", new ServiceNotes(["prod"], null))
            .With("Spooler", new ServiceNotes(["prod"], "after 22:00"))
            .With("W32Time", new ServiceNotes(["time"], null));

        Assert.Equal(["Spooler", "W32Time"], book.Services.Select(service => service.Key));
        Assert.Equal("after 22:00", book.For("SPOOLER").Note);
        Assert.Equal(["W32Time"], book.With("spooler", ServiceNotes.Empty).Services.Select(service => service.Key));
    }

    [Fact]
    public void The_file_text_goes_round_and_says_what_it_holds_in_its_own_words()
    {
        // A letter outside ASCII, built rather than typed: no source file here carries one.
        var accented = "caf" + (char)0xE9;
        var book = NotesBook.Empty
            .With("Spooler", new ServiceNotes(["prod", accented], "Restart only after 22:00"))
            .With("Audiosrv", new ServiceNotes([], "Sound"));

        var text = NotesJson.Write(book);
        var back = NotesJson.Read(text);

        Assert.Contains("\"schemaVersion\": 1", text, StringComparison.Ordinal);
        Assert.Contains(accented, text, StringComparison.Ordinal);
        Assert.Equal(["Audiosrv", "Spooler"], back.Services.Select(service => service.Key));
        Assert.Equal(["prod", accented], back.For("Spooler").Tags);
        Assert.Equal("Sound", back.For("Audiosrv").Note);
        Assert.Empty(back.For("Audiosrv").Tags);
    }

    [Theory]
    [InlineData("""{"schemaVersion":2,"services":{}}""", NotesFault.Newer)]
    [InlineData("""{"services":{}}""", NotesFault.NotNotes)]
    [InlineData("""{"schemaVersion":"1","services":{}}""", NotesFault.NotNotes)]
    [InlineData("""{"schemaVersion":null,"services":{}}""", NotesFault.NotNotes)]
    [InlineData("""{"schemaVersion":1.5,"services":{}}""", NotesFault.NotNotes)]
    [InlineData("""{"schemaVersion":1,"services":{"A":{},"a":{"tags":["y"]}}}""", NotesFault.NotNotes)]
    [InlineData("""[1,2]""", NotesFault.NotNotes)]
    [InlineData("""{"schemaVersion":1,"services":{"A":{"tags":"prod"}}}""", NotesFault.NotNotes)]
    [InlineData("""{"schemaVersion":1,"services":{"A":{"note":5}}}""", NotesFault.NotNotes)]
    [InlineData("""{"schemaVersion":1,"services":{"A":{"tags":["x"]},"a":{"tags":["y"]}}}""", NotesFault.NotNotes)]
    [InlineData("""{"schemaVersion":1,"services":{"A":{"tags":["x"]}""", NotesFault.NotNotes)]
    public void Text_that_is_not_a_file_this_build_reads_is_refused_with_the_fault(string text, NotesFault fault)
    {
        var refused = Assert.Throws<NotesContentException>(() => NotesJson.Read(text));

        Assert.Equal(fault, refused.Fault);

        // Canary: the same shape, spelled right, reads - and a property this build does not know
        // is not a reason to refuse a schema 1 file.
        Assert.Equal(["x"], NotesJson.Read("""{"schemaVersion":1,"later":true,"services":{"A":{"tags":["x"],"colour":"red"}}}""").For("a").Tags);
    }

    [Fact]
    public void Every_entry_gets_its_own_notes_and_a_file_not_read_is_unreadable_on_every_entry()
    {
        var book = NotesBook.Empty.With("spooler", new ServiceNotes(["prod"], "after 22:00"));
        var entries = new[] { Entries.Named("Spooler", "Print Spooler"), Entries.Named("W32Time", "Windows Time") };

        var filled = NotesPass.Fill(entries, new NotesReading(book, null, 0, string.Empty));
        var nothing = NotesPass.Fill(entries, NotesReading.Nothing);
        var refused = NotesPass.Fill(entries, new NotesReading(null, NotesFault.NotTrusted, AccessDenied.Code, "folder"));

        Assert.Equal(["prod"], filled[0].Tags.Value);
        Assert.Equal("after 22:00", filled[0].Note.Value);
        Assert.Equal(ReadOutcome.Absent, filled[1].Tags.Outcome);
        Assert.Equal(ReadOutcome.Absent, filled[1].Note.Outcome);
        Assert.All(nothing, entry => Assert.Equal(ReadOutcome.Absent, entry.Tags.Outcome));
        Assert.All(refused, entry => Assert.Equal(ReadOutcome.Denied, entry.Tags.Outcome));
        Assert.All(refused, entry => Assert.Equal(ReadOutcome.Denied, entry.Note.Outcome));
        Assert.Equal(ReadOutcome.NotRead, entries[0].Tags.Outcome);
    }

    [Fact]
    public void A_query_about_tags_or_the_note_reads_them_and_an_unread_file_is_never_no_tags()
    {
        var book = NotesBook.Empty.With("Spooler", new ServiceNotes(["sql-stack"], "Billing runs at 2:00"));
        var entry = NotesPass.Fill([Entries.Named("Spooler", "Print Spooler")], new NotesReading(book, null, 0, string.Empty))[0];
        var refused = NotesPass.Fill([entry], new NotesReading(null, NotesFault.NotTrusted, AccessDenied.Code, "folder"))[0];

        Assert.True(QueryParserTests.Valid("tag:sql").Match(entry).Matched);
        Assert.True(QueryParserTests.Valid("tags:=sql-stack").Match(entry).Matched);
        Assert.False(QueryParserTests.Valid("tag:prod").Match(entry).Matched);
        Assert.True(QueryParserTests.Valid("note:billing").Match(entry).Matched);

        // Not part of a bare word: tagging an entry must not change what a saved search finds.
        Assert.False(QueryParserTests.Valid("billing").Match(entry).Matched);

        Assert.True(QueryParserTests.Valid("tag:sql").Match(refused).Unreadable);
        Assert.True(QueryParserTests.Valid("tag:?").Match(refused).Matched);
    }

    [Fact]
    public void No_folder_is_no_tags_and_a_folder_nobody_can_vouch_for_is_refused_file_or_no_file()
    {
        Assert.Equal(NotesReading.Nothing, NotesFile.Read(Path.Combine(_parent, "absent")));

        // The temporary folder hands down rights for an account outside the three, on every machine this
        // runs on - and with no file in it the answer is still a refusal, because looking for the file
        // would mean going through the folder before it passed (D7).
        Assert.Equal(NotesFault.NotTrusted, NotesFile.Read(_parent).Fault);
    }

    [Fact]
    public void A_file_in_a_folder_somebody_else_can_change_is_not_trusted()
    {
        // The file's own list passes the rule for what lies inside (the three, and its owner held back by
        // OWNER RIGHTS), so what refuses it below is the folder alone.
        var path = NotesFile.PathIn(_parent);
        File.WriteAllText(path, """{"schemaVersion":1,"services":{"Spooler":{"tags":["prod"]}}}""");
        var own = new FileSecurity();
        own.SetSecurityDescriptorSddlForm("D:P(A;;FA;;;SY)(A;;FA;;;BA)(A;;0x1200a9;;;OW)", AccessControlSections.Access);
        new FileInfo(path).SetAccessControl(own);

        var read = NotesFile.Read(_parent);

        Assert.Equal(NotesFault.NotTrusted, read.Fault);
        Assert.Null(read.Book);
        Assert.Contains(_parent, read.Detail, StringComparison.OrdinalIgnoreCase);

        // Canary: the file alone passes, so a read that judged only the file would have taken its tags.
        Assert.Null(AdministratorsFolder.Inspect(path).Fault);
    }

    [Fact]
    public void A_change_waits_its_turn_and_refuses_when_another_change_holds_it_too_long()
    {
        var home = Path.Combine(_parent, "BetterWindowsServices");

        // Only an elevated process makes the folder these changes need - on CI, which runs elevated.
        if (!Session.IsElevated())
        {
            Assert.Equal(NotesFault.Unwritable, NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);
            return;
        }

        Assert.Null(NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);

        using (new FileStream(Path.Combine(home, NotesFile.LockName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            var waited = NotesFile.Change(home, "Spooler", notes => notes.WithNote("after 22:00"), TimeSpan.FromMilliseconds(200));

            Assert.Equal(NotesFault.Busy, waited.Fault);
        }

        Assert.Null(NotesFile.Read(home).Book!.For("Spooler").Note);
        Assert.Null(NotesFile.Change(home, "Spooler", notes => notes.WithNote("after 22:00")).Fault);
        Assert.Equal("after 22:00", NotesFile.Read(home).Book!.For("Spooler").Note);
    }

    [Fact]
    public void A_change_waits_for_a_reader_holding_the_file_and_lands_once_it_lets_go()
    {
        var home = Path.Combine(_parent, "BetterWindowsServices");

        if (!Session.IsElevated())
        {
            Assert.Equal(NotesFault.Unwritable, NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);
            return;
        }

        Assert.Null(NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);

        // A reader opens the file the way NotesFile.Read does, and Windows refuses a move over a file held
        // that way - measured 2026-12-09 (tools/vm-service/notes-race-probe.ps1), where it turned one of two
        // bws tag started together into "nothing was changed" in 3 rounds of 20.
        var heldUp = false;

        using (var reader = new FileStream(NotesFile.PathIn(home), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            // The reader lets go from inside the wait, on the thread of the change itself. Told through a task
            // instead, this test would hear of the wait only when the thread pool has a thread free, and on a
            // busy runner that comes after the whole patience is spent.
            var change = NotesFile.Change(home, "Spooler", notes => notes.WithNote("after 22:00"), NotesFile.Patience, () =>
            {
                heldUp = true;
                reader.Dispose();
            });

            // Canary: the change met the reader. One that did not wait would end refused, and never say so.
            Assert.True(heldUp);
            Assert.Null(change.Fault);
        }

        Assert.Equal("after 22:00", NotesFile.Read(home).Book!.For("Spooler").Note);
        Assert.Equal(["prod"], NotesFile.Read(home).Book!.For("Spooler").Tags);
    }

    [Fact]
    public void The_patience_counts_the_change_from_its_start_so_its_own_work_leaves_no_wait_for_a_reader()
    {
        var home = Path.Combine(_parent, "BetterWindowsServices");

        if (!Session.IsElevated())
        {
            Assert.Equal(NotesFault.Unwritable, NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);
            return;
        }

        Assert.Null(NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);

        // Canary: with its patience still ahead of it, the change is held up by a reader like the one below - so
        // the second half is not true merely because the reader never got in the way. The patience is the real one
        // and the reader lets go at once: a short one is spent on its own work when the runner is busy.
        using (var reader = new FileStream(NotesFile.PathIn(home), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var heldUpInTime = false;
            var waited = NotesFile.Change(home, "Spooler", notes => notes.WithNote("before"), NotesFile.Patience, () =>
            {
                heldUpInTime = true;
                reader.Dispose();
            });

            Assert.Null(waited.Fault);
            Assert.True(heldUpInTime);
        }

        using (new FileStream(NotesFile.PathIn(home), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            // Its own work - the read, the change and the text - takes longer than the whole patience, so the
            // one try it always makes is also its last. A clock started again for the replacing would wait.
            var heldUpLate = false;
            var spent = NotesFile.Change(
                home,
                "Spooler",
                notes =>
                {
                    Thread.Sleep(TimeSpan.FromMilliseconds(400));
                    return notes.WithNote("after 22:00");
                },
                TimeSpan.FromMilliseconds(200),
                () => heldUpLate = true);

            Assert.Equal(NotesFault.Unwritable, spent.Fault);
            Assert.False(heldUpLate);
        }

        Assert.Equal("before", NotesFile.Read(home).Book!.For("Spooler").Note);
    }

    [Fact]
    public async Task A_reader_that_never_lets_go_ends_the_wait_with_what_Windows_said_and_nothing_written()
    {
        var home = Path.Combine(_parent, "BetterWindowsServices");

        if (!Session.IsElevated())
        {
            Assert.Equal(NotesFault.Unwritable, NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);
            return;
        }

        Assert.Null(NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);

        using (new FileStream(NotesFile.PathIn(home), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            // On a thread of its own, so the ten seconds below are not spent waiting for the pool to have one free.
            var change = Task.Factory.StartNew(
                () => NotesFile.Change(home, "Spooler", notes => notes.WithNote("after 22:00"), TimeSpan.FromMilliseconds(300)),
                TestContext.Current.CancellationToken,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);

            // The wait has an end: a change that waited for this reader for ever would hang the run rather than
            // fail it, so it is given far more than its 300 ms and has to be done by then.
            Assert.Same(change, await Task.WhenAny(change, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)));

            var refused = await change;

            Assert.Equal(NotesFault.Unwritable, refused.Fault);
            Assert.NotEmpty(refused.Detail);
        }

        Assert.Null(NotesFile.Read(home).Book!.For("Spooler").Note);
        Assert.Empty(Directory.GetFiles(home, "*.tmp"));
    }

    [Fact]
    public void Changes_made_at_once_to_different_entries_all_land()
    {
        var home = Path.Combine(_parent, "BetterWindowsServices");

        if (!Session.IsElevated())
        {
            Assert.Equal(NotesFault.Unwritable, NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);
            return;
        }

        var names = Enumerable.Range(0, 8).Select(index => "Service" + index.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();

        // The folder first, so the eight below race on the file and not on making the folder.
        Assert.Null(NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"])).Fault);

        var written = names.AsParallel().WithDegreeOfParallelism(names.Length)
            .Select(name => NotesFile.Change(home, name, notes => notes.WithTags(["web"])))
            .ToArray();

        Assert.All(written, change => Assert.Null(change.Fault));
        Assert.All(names, name => Assert.Equal(["web"], NotesFile.Read(home).Book!.For(name).Tags));
    }

    [Fact]
    public void A_change_lands_in_a_file_every_user_may_read_and_only_administrators_may_change()
    {
        var home = Path.Combine(_parent, "BetterWindowsServices");

        var written = NotesFile.Change(home, "Spooler", notes => notes.WithTags(["prod"]).WithNote("after 22:00"));

        if (!Session.IsElevated())
        {
            Assert.Equal(NotesFault.Unwritable, written.Fault);
            Assert.False(File.Exists(NotesFile.PathIn(home)));
            return;
        }

        Assert.Null(written.Fault);
        Assert.True(written.Before!.IsEmpty);

        var read = NotesFile.Read(home);
        Assert.Null(read.Fault);
        Assert.Equal(["prod"], read.Book!.For("spooler").Tags);

        var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
        var file = new FileInfo(NotesFile.PathIn(home)).GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier)).OfType<FileSystemAccessRule>().ToList();
        var folder = new DirectoryInfo(home).GetAccessControl().GetAccessRules(true, false, typeof(SecurityIdentifier)).OfType<FileSystemAccessRule>().ToList();

        // The file: users may read it, and the three inherited entries are still there (W3 lost them).
        Assert.Contains(file, rule => users.Equals(rule.IdentityReference) && rule.FileSystemRights.HasFlag(FileSystemRights.ReadData) && !rule.IsInherited);
        Assert.Contains(file, rule => rule.IsInherited && rule.IdentityReference.Value == "S-1-5-32-544");

        // The folder: users may read its list, and that entry is handed to nothing below it.
        Assert.Contains(folder, rule => users.Equals(rule.IdentityReference) && rule.FileSystemRights.HasFlag(FileSystemRights.ReadPermissions) && rule.InheritanceFlags == InheritanceFlags.None);
        Assert.DoesNotContain(file, rule => users.Equals(rule.IdentityReference) && rule.FileSystemRights.HasFlag(FileSystemRights.WriteData));

        var again = NotesFile.Change(home, "spooler", notes => notes.WithoutTags(["PROD"]));
        Assert.Equal(["prod"], again.Before!.Tags);
        Assert.Empty(NotesFile.Read(home).Book!.For("Spooler").Tags);
        Assert.Empty(Directory.GetFiles(home, "*.tmp"));
    }
}
