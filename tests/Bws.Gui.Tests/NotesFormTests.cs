using System.Globalization;
using Bws.Core;
using Bws.Core.Notes;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The tags and note form without a window - backlog 556 part C, the owner's decisions D8-D10 of 2026-12-02: one
/// entry, tags separated by commas, the core's own limits asked on every key, and a save that never writes over a
/// change somebody else made while the form was open.
/// </summary>
public sealed class NotesFormTests
{
    private static readonly Reading<IReadOnlyList<string>> NoTags = Reading<IReadOnlyList<string>>.Absent();
    private static readonly Reading<string> NoNote = Reading<string>.Absent();

    [Fact]
    public void The_form_opens_on_what_the_listing_read_and_has_nothing_to_save()
    {
        var form = Form(Reading<IReadOnlyList<string>>.Present(["prod", "web"]), Reading<string>.Present("Restart after 22:00"));

        Assert.Equal("prod, web", form.TagsText);
        Assert.Equal("Restart after 22:00", form.NoteText);
        Assert.False(form.Changed);
        Assert.False(form.CanSave);
        Assert.Equal(Texts.Of("gui.notes.form.unchanged"), form.Withheld);
        Assert.Equal(Texts.Of("gui.notes.form.title", "Print Spooler"), form.Title);
    }

    /// <summary>
    /// A tag with a comma in it comes only from the command line. Changing the note alone must keep it whole - the
    /// canary half: the same tag typed into the box splits in two, which is what an untouched box must not do.
    /// </summary>
    [Fact]
    public void An_untouched_tags_box_keeps_a_tag_with_a_comma_whole()
    {
        var form = Form(Reading<IReadOnlyList<string>>.Present(["a,b"]), NoNote);

        form.NoteText = "Now with a note";

        Assert.Equal(["a,b"], form.Wanted!.Tags);
        Assert.True(form.CanSave);

        form.TagsText = form.TagsText;
        form.TagsText = "a,b ";

        Assert.Equal(["a", "b"], form.Wanted!.Tags);
    }

    [Fact]
    public void Typed_tags_are_split_on_commas_tidied_folded_and_said_back()
    {
        var form = Form(NoTags, NoNote);

        form.TagsText = " prod ,, Web, web, ";

        Assert.Equal(["prod", "Web"], form.Wanted!.Tags);
        Assert.Equal(Texts.Of("gui.notes.form.tagsSaid", "prod" + Texts.Of("gui.cell.list.separator") + "Web"), form.TagsSaid);
        Assert.True(form.CanSave);

        form.TagsText = " , ";

        Assert.Equal(Texts.Of("gui.notes.form.noTags"), form.TagsSaid);
        Assert.False(form.Changed);
    }

    /// <summary>The core's limits, asked on every key: the box goes red through the binding and the button goes off.</summary>
    [Theory]
    [InlineData("tags", "gui.notes.mistake.tagTooLong")]
    [InlineData("count", "gui.notes.mistake.tooManyTags")]
    [InlineData("note", "gui.notes.mistake.noteTooLong")]
    [InlineData("bell", "gui.notes.mistake.noteControl")]
    public void What_the_core_refuses_is_said_under_its_box_and_holds_the_button(string typed, string key)
    {
        var form = Form(NoTags, NoNote);

        var expected = typed switch
        {
            "tags" => Texts.Of(key, ServiceNotes.LongestTag),
            "count" => Texts.Of(key, ServiceNotes.MostTags, ServiceNotes.MostTags + 1),
            "note" => Texts.Of(key, ServiceNotes.LongestNote),
            _ => Texts.Of(key)
        };

        switch (typed)
        {
            case "tags": form.TagsText = new string('x', ServiceNotes.LongestTag + 1); break;
            case "count": form.TagsText = string.Join(", ", Enumerable.Range(0, ServiceNotes.MostTags + 1).Select(n => "t" + n)); break;
            case "note": form.NoteText = new string('n', ServiceNotes.LongestNote + 1); break;
            default: form.NoteText = "a bell " + (char)7; break;
        }

        var said = form.TagsProblem + form.NoteProblem;
        var box = typed is "tags" or "count" ? nameof(NotesForm.TagsText) : nameof(NotesForm.NoteText);

        Assert.Equal(expected, said);
        Assert.True(form.HasErrors);
        Assert.NotEmpty(form.GetErrors(box).Cast<string>());
        Assert.Null(form.Wanted);
        Assert.False(form.CanSave);
    }

    [Fact]
    public void A_note_may_hold_line_breaks_and_tabs()
    {
        var form = Form(NoTags, NoNote);

        form.NoteText = "Two things:" + Environment.NewLine + "\tthe second one";

        Assert.Empty(form.NoteProblem);
        Assert.True(form.CanSave);
        Assert.Equal(Texts.Of("gui.notes.form.noteSaid", form.NoteText.Length, ServiceNotes.LongestNote), form.NoteSaid);
    }

    [Fact]
    public void A_window_without_rights_shows_the_notes_locked_and_offers_the_way_to_rights()
    {
        var form = Form(Reading<IReadOnlyList<string>>.Present(["prod"]), NoNote, elevated: false);

        form.NoteText = "typed anyway";

        Assert.True(form.Locked);
        Assert.True(form.OffersElevation);
        Assert.False(form.CanSave);
        Assert.Equal(Texts.Of("gui.notes.form.unelevated"), form.Rights);
        Assert.Empty(form.Withheld);
    }

    /// <summary>A file that could not be read is never written over, and the boxes do not pass for "no tags".</summary>
    [Fact]
    public void A_file_that_could_not_be_read_locks_the_form_and_says_why()
    {
        var form = Form(Reading<IReadOnlyList<string>>.Denied(5, "not trusted"), Reading<string>.Denied(5, "not trusted"));

        form.TagsText = "prod";

        Assert.True(form.Locked);
        Assert.Null(form.Wanted);
        Assert.False(form.CanSave);
        Assert.Equal(Texts.Of("gui.notes.form.unreadable", 5, "not trusted"), form.Rights);
    }

    [Fact]
    public async Task A_save_writes_what_the_form_says_closes_it_and_lists_the_machine_again()
    {
        var says = new Says();
        var reread = 0;
        ServiceNotes? written = null;
        var editing = new NotesEditing(
            (name, change) =>
            {
                Assert.Equal("Spooler", name);
                written = change(ServiceNotes.Empty);

                return new NotesWriting(ServiceNotes.Empty, written, null, string.Empty);
            },
            () => says,
            () => { reread++; return Task.CompletedTask; });

        editing.Open(EntryRow.Of(Rows.Entry("Spooler", "Print Spooler") with { Tags = NoTags, Note = NoNote }), elevated: true);
        editing.Form!.TagsText = "prod";
        editing.Form.NoteText = "Restart after 22:00";

        await editing.SaveAsync();

        Assert.Equal(["prod"], written!.Tags);
        Assert.Equal("Restart after 22:00", written.Note);
        Assert.Null(editing.Form);
        Assert.Equal(1, reread);
        Assert.Equal(Texts.Of("gui.notes.saved", "Print Spooler"), says.Done);
    }

    /// <summary>
    /// Somebody else changed the entry while the form was open: the change the core is handed leaves the newer notes
    /// as they are, and the form starts again from them. The canary: over the notes it opened with, the same change
    /// does write the form's.
    /// </summary>
    [Fact]
    public async Task A_change_made_meanwhile_is_shown_and_not_overwritten()
    {
        var says = new Says();
        var theirs = new ServiceNotes(["theirs"], "their note");
        Func<ServiceNotes, ServiceNotes>? handed = null;
        var editing = new NotesEditing(
            (_, change) =>
            {
                handed = change;

                return new NotesWriting(theirs, change(theirs), null, string.Empty);
            },
            () => says,
            () => Task.CompletedTask);

        editing.Open(EntryRow.Of(Rows.Entry("Spooler", "Print Spooler") with { Tags = NoTags, Note = NoNote }), elevated: true);
        var form = editing.Form!;
        form.TagsText = "mine";

        await editing.SaveAsync();

        Assert.Same(theirs, handed!(theirs));
        Assert.Equal(["mine"], handed(ServiceNotes.Empty).Tags);
        Assert.Same(form, editing.Form);
        Assert.Equal("theirs", form.TagsText);
        Assert.Equal("their note", form.NoteText);
        Assert.False(form.Changed);
        Assert.Equal(Texts.Of("gui.status.couldNotDo", Texts.Of("gui.notes.changedMeanwhile", "Print Spooler")), says.Problem);
    }

    [Fact]
    public async Task A_refused_write_keeps_the_form_with_what_was_typed()
    {
        var says = new Says();
        var editing = new NotesEditing(
            (_, _) => new NotesWriting(null, null, NotesFault.Busy, string.Empty),
            () => says,
            () => Task.CompletedTask);

        editing.Open(EntryRow.Of(Rows.Entry("Spooler", "Print Spooler") with { Tags = NoTags, Note = NoNote }), elevated: true);
        editing.Form!.TagsText = "prod";

        await editing.SaveAsync();

        Assert.Equal("prod", editing.Form!.TagsText);
        Assert.True(editing.Form.CanSave);
        Assert.Equal(Texts.Of("gui.status.couldNotDo", Texts.Of("gui.notes.fault.busy")), says.Problem);
    }

    /// <summary>
    /// While a save waits for the file the boxes take no typing, and the view hears so: a written save closes the form,
    /// so what was typed in the wait would go without a word. The canary half: the same form takes typing before the
    /// press and again after a refused write, with what was typed still in it.
    /// </summary>
    [Fact]
    public async Task The_boxes_take_no_typing_while_a_save_waits()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var editing = new NotesEditing(
            (_, _) =>
            {
                entered.Set();
                release.Wait(TimeSpan.FromSeconds(30));

                return new NotesWriting(null, null, NotesFault.Busy, string.Empty);
            },
            () => new Says(),
            () => Task.CompletedTask);

        editing.Open(EntryRow.Of(Rows.Entry("Spooler", "Print Spooler")), elevated: true);
        var form = editing.Form!;
        form.TagsText = "prod";
        var raised = new List<string?>();
        form.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        Assert.False(form.Locked);

        var saving = editing.SaveAsync();
        Assert.True(entered.Wait(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken));

        Assert.True(form.Locked);
        Assert.Contains(nameof(NotesForm.Locked), raised);

        release.Set();
        await saving;

        Assert.False(form.Locked);
        Assert.Equal("prod", form.TagsText);
    }

    /// <summary>
    /// A note of two lines is one line in the list and in a copy, and two in the panel. The canary half is the panel:
    /// read from the same entry it does hold the break, so one line in the list is the list's doing and not the entry's.
    /// ProseCellGuards holds that the list's columns draw through the converter at all.
    /// </summary>
    [Fact]
    public void A_note_of_two_lines_is_one_line_in_the_list_and_in_a_copy_and_two_in_the_panel()
    {
        var entry = Rows.Entry("Spooler") with { Note = Reading<string>.Present("Restart after 22:00\r\n\r\nAsk the database team") };
        var oneLine = "Restart after 22:00" + Texts.Of("gui.cell.lineBreak") + "Ask the database team";

        Assert.Equal(oneLine, OneLineCell.Shared.Convert(EntryRow.Of(entry)["note"], typeof(string), string.Empty, CultureInfo.InvariantCulture));
        Assert.Contains(Texts.Of("gui.column.note") + "\t" + oneLine, Details.AsText(entry).Split(Environment.NewLine));
        Assert.Contains(
            Details.Of(entry).SelectMany(section => section.Lines),
            line => line.Shown == "Restart after 22:00\n\nAsk the database team");
    }

    /// <summary>Every fault has words of its own - a key missing from the language file would read as the key.</summary>
    [Fact]
    public void Every_fault_is_said_in_words()
    {
        foreach (var fault in Enum.GetValues<NotesFault>())
        {
            var said = NotesEditing.Refused(fault, "detail");

            Assert.DoesNotContain("gui.notes", said, StringComparison.Ordinal);
            Assert.NotEmpty(said);
        }
    }

    private static NotesForm Form(Reading<IReadOnlyList<string>> tags, Reading<string> note, bool elevated = true) =>
        new("Spooler", "Print Spooler", tags, note, elevated);
}
