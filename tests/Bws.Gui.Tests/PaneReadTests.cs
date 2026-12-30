using Bws.Core;

namespace Bws.Gui.Tests;

/// <summary>What the details say of the things that are read apart from the list: the file, its signature, the changes and the notes.</summary>
public sealed class PaneReadTests
{
    private const string Program = @"C:\Windows\System32\spoolsv.exe";

    private static readonly ScmEntry WithAFile = Rows.Entry("Spooler") with
    {
        BinaryPath = Reading<string>.Present(Program + " -k"),
        BinaryFile = Reading<string>.Present(Program)
    };

    [Fact]
    public void An_entry_without_a_program_says_so_and_offers_no_folder()
    {
        var file = PaneFile.Of(Rows.Entry("Spooler"), reading: false);

        Assert.Equal((Texts.Of("gui.pane.file.none"), string.Empty, string.Empty), (file.Command, file.Path, file.Signed));
        Assert.False(file.OnThisComputer);
        Assert.Null(file.Trusted);
    }

    /// <summary>The folder of a file on another computer is not opened: that would sign this person in over there without a word.</summary>
    [Fact]
    public void A_file_on_another_computer_offers_no_folder()
    {
        var away = PaneFile.Of(WithAFile with { BinaryFile = Reading<string>.Present(@"\\server\share\agent.exe") }, reading: false);

        Assert.True(PaneFile.Of(WithAFile, reading: false).OnThisComputer);
        Assert.NotEmpty(away.Path);
        Assert.False(away.OnThisComputer);
    }

    [Fact]
    public void Who_signed_the_file_is_said_in_words_and_never_guessed()
    {
        var unread = PaneFile.Of(WithAFile, reading: false);
        Assert.Null(unread.Trusted);
        Assert.StartsWith(Texts.Of("gui.pane.signed.unread", string.Empty), unread.Signed, StringComparison.Ordinal);
        Assert.Equal(Texts.Of("gui.pane.signed.reading"), PaneFile.Of(WithAFile, reading: true).Signed);

        Assert.Equal((Texts.Of("gui.pane.signed.by", "Microsoft Windows"), true), Signed(SignatureStatus.Trusted, "Microsoft Windows"));
        Assert.Equal((Texts.Of("gui.pane.signed.by", Texts.Of("gui.cell.unknown")), true), Signed(SignatureStatus.Trusted, null));
        Assert.Equal((Texts.Of("gui.pane.signed.not"), false), Signed(SignatureStatus.NotSigned, null));

        // Every other answer is a file Windows does not trust, and the publisher it claims is left out.
        foreach (var status in Enum.GetValues<SignatureStatus>().Except([SignatureStatus.Trusted, SignatureStatus.NotSigned]))
        {
            var (said, trusted) = Signed(status, "Somebody");
            Assert.False(trusted);
            Assert.StartsWith(Texts.Of("gui.pane.signed.distrusted", string.Empty), said, StringComparison.Ordinal);
            Assert.DoesNotContain("Somebody", said, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_version_stands_after_the_publisher()
    {
        var signed = WithAFile with
        {
            Signature = Reading<BinarySignature>.Present(new BinarySignature(SignatureStatus.Trusted, 0, "Contoso")),
            FileVersion = Reading<string>.Present("10.0.1")
        };

        Assert.Equal(Texts.Of("gui.pane.signed.version", Texts.Of("gui.pane.signed.by", "Contoso"), "10.0.1"), PaneFile.Of(signed, reading: false).Signed);
    }

    [Fact]
    public void The_latest_changes_come_first_and_the_rest_is_a_press_away()
    {
        var few = PaneChanges.Of(Read(5), most: 3);

        Assert.Equal(["change 1", "change 2", "change 3"], few.Latest.Select(change => change.What));
        Assert.Equal(["day 1", "day 2", "day 3"], few.Latest.Select(change => change.When));
        Assert.Equal((Texts.Of("gui.pane.changes.all", 5), "as far as the log goes", string.Empty), (few.Rest, few.Reach, few.Word));
        Assert.Empty(PaneChanges.Of(Read(3), most: 3).Rest);
        Assert.Equal(few, PaneChanges.Of(Read(5), most: 3));
    }

    /// <summary>No change, a log that could not be read and one not asked yet are three answers, and none of them is a blank.</summary>
    [Fact]
    public void No_changes_and_an_unread_log_are_different_words()
    {
        Assert.Equal(Texts.Of("gui.pane.changes.none"), PaneChanges.Of(Read(0), most: 3).Word);

        var refused = PaneChanges.Of(DetailSection.Written("gui.pane.changes", [], "The log could not be read.", unread: true), most: 3);
        Assert.Equal(("The log could not be read.", string.Empty), (refused.Word, refused.Reach));
        Assert.Same(PaneChanges.None, PaneChanges.Of(read: null, most: 3));
    }

    [Fact]
    public void Tags_and_a_note_are_shown_or_offered()
    {
        var bare = PaneNotes.Of(Rows.Entry("Spooler"));
        Assert.Equal((Texts.Of("gui.pane.notes.none"), Texts.Of("gui.pane.add")), (bare.None, bare.Act));

        var said = PaneNotes.Of(Rows.Entry("Spooler") with { Note = Reading<string>.Present("Do not touch.") });
        Assert.Equal(("Do not touch.", string.Empty, Texts.Of("gui.pane.change")), (said.Note, said.None, said.Act));

        var tagged = PaneNotes.Of(Rows.Entry("Spooler") with { Tags = OfferedActionTests.Names("print", "office") });
        Assert.Contains("office", tagged.Tags, StringComparison.Ordinal);
        Assert.Empty(tagged.None);
    }

    /// <summary>What Windows does after a failure, in one line: the same step again is counted, and the last one stays as it is.</summary>
    [Fact]
    public void What_happens_after_a_failure_fits_one_line()
    {
        var restarts = Short(RecoveryAction.RestartService, RecoveryAction.RestartService, RecoveryAction.Nothing);

        Assert.NotEmpty(Short());
        Assert.NotEmpty(Short(RecoveryAction.RestartService));
        Assert.Contains("(x2)", restarts, StringComparison.Ordinal);
        Assert.True(char.IsUpper(restarts[0]));

        // The last step is what happens every time from then on, so counting it would say less than the truth.
        var same = Short(RecoveryAction.RestartService, RecoveryAction.RestartService, RecoveryAction.RestartService);
        Assert.DoesNotContain("x3", same, StringComparison.Ordinal);
        Assert.NotEqual(restarts, same);
    }

    private static string Short(params RecoveryAction[] actions) => RecoveryWords.Short(Reading<RecoverySettings>.Present(new RecoverySettings(
        new RecoveryList([.. actions.Select(action => new RecoveryItem(action, TimeSpan.FromMinutes(1)))], TimeSpan.FromDays(1)),
        OnNonCrashFailures: false)));

    private static (string Said, bool? Trusted) Signed(SignatureStatus status, string? publisher)
    {
        var file = PaneFile.Of(WithAFile with { Signature = Reading<BinarySignature>.Present(new BinarySignature(status, 0, publisher)) }, reading: false);

        return (file.Signed, file.Trusted);
    }

    private static DetailSection Read(int lines) => DetailSection.Written(
        "gui.pane.changes",
        [.. Enumerable.Range(1, lines).Select(at => DetailLine.Written("day " + at, "change " + at))],
        "as far as the log goes");
}
