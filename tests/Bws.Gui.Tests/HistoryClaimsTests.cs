using Bws.Core.History;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// What the window's change history may claim about the log - logic report H02 and H03, 2026-10-27. A
/// missing account is not a finding about who made a change, and how far back a log reaches is not a
/// promise that nothing between then and now is missing.
/// </summary>
public sealed class HistoryClaimsTests
{
    [Fact]
    public void A_change_with_no_account_recorded_is_not_counted_as_not_by_system()
    {
        // H03: the log may record a change without an account, and it may have been SYSTEM's.
        var unknown = HistoryLog.ByPerson("Spooler", HistoryLog.Day(21, 9)) with { By = null };
        var filter = new HistoryFilter([.. HistoryLog.Ordinary().Changes.Prepend(unknown)], HistoryLog.Now);

        Assert.Equal(Texts.Of("gui.history.show.counted", Texts.Of("gui.history.show.notSystem"), 3), filter.Groups[1][1].Label);

        filter.Groups[1][1].IsChosen = true;

        Assert.DoesNotContain(filter.Rows, row => row.Group.Latest.By is null);
    }

    [Fact]
    public void No_log_is_promised_to_have_lost_nothing_and_an_archived_one_says_where_its_past_is()
    {
        // H02, the command line's rule: the reach is said and nothing more, and an archived log keeps its
        // older events in files the window does not read.
        var circular = HistoryWords.Admissions(HistoryLog.Ordinary(), [], oneEntry: false);
        var archived = HistoryWords.Admissions(
            HistoryLog.Ordinary() with { Log = HistoryLog.Log() with { Mode = LogMode.AutoBackup } }, [], oneEntry: false);

        Assert.DoesNotContain(circular, line => line.Text.Contains("lost nothing", StringComparison.Ordinal));
        Assert.DoesNotContain(new HistoryNote(Texts.Of("gui.history.log.autoBackup")), circular);
        Assert.Contains(new HistoryNote(Texts.Of("gui.history.log.autoBackup")), archived);
    }

    [Fact]
    public void Only_a_sentence_about_changes_that_are_missing_is_a_warning()
    {
        // UX-GUI-028: four amber lines over an ordinary log made a healthy machine look like one with a problem.
        var cleared = HistoryLog.Ordinary();
        var ordinary = cleared with { Log = cleared.Log with { Cleared = null, Overwritten = true } };

        Assert.All(HistoryWords.Admissions(ordinary, ordinary.Changes, oneEntry: false), note => Assert.False(note.Incomplete, note.Text));

        // A log somebody cleared, one that has stopped taking events, and a change nobody could put a name to.
        Assert.True(HistoryWords.Admissions(cleared, cleared.Changes, oneEntry: false)[0].Incomplete);
        Assert.Contains(
            new HistoryNote(Texts.Of("gui.history.log.full"), Incomplete: true),
            HistoryWords.Admissions(ordinary with { Log = ordinary.Log with { Mode = LogMode.Retain, Full = true } }, [], oneEntry: false));
        Assert.Contains(
            new HistoryNote(Texts.Of("gui.history.unnamed.one", 1), Incomplete: true),
            HistoryWords.Admissions(
                ordinary with { Changes = [HistoryLog.ByPerson("Spooler", HistoryLog.Day(18, 9)) with { ServiceName = null }] }, [], oneEntry: true));
    }

    [Fact]
    public void The_third_group_reaches_back_from_the_moment_the_log_was_read()
    {
        // Read on the 20th at one in the afternoon, so the last day is the three changes of that morning. No
        // "last 7 days": every change is younger than that, so it would say "any time" again.
        var filter = new HistoryFilter(HistoryLog.Ordinary().Changes, HistoryLog.Now);

        Assert.Equal([Counted("gui.history.show.anyTime", 7), Counted("gui.history.show.day", 3)], filter.Groups[2].Select(choice => choice.Label));

        filter.Groups[2][1].IsChosen = true;
        filter.Groups[1][1].IsChosen = true;

        // The last day and not by SYSTEM: the driver, once.
        Assert.Equal(Texts.Of("gui.history.displayNameOnly", "WinDivert"), Assert.Single(filter.Rows).Entry);

        // The button names both, and so does the line an exported file opens with, which is this one.
        Assert.Equal(
            Texts.Of("gui.history.show", Texts.Of("gui.history.show.notSystem") + Texts.Of("gui.cell.list.separator") + Texts.Of("gui.history.show.day")),
            filter.Button);

        // Two days later the same tick would be over nothing, so it is not offered and lets go.
        filter.Renew(HistoryLog.Ordinary().Changes, HistoryLog.Now.AddDays(2));

        Assert.Equal(2, filter.Groups.Count);
        Assert.Equal(Texts.Of("gui.history.show", Texts.Of("gui.history.show.notSystem")), filter.Button);
    }

    [Fact]
    public void Two_choices_that_leave_nothing_between_them_say_so_and_the_search_is_not_blamed()
    {
        // Each choice shows something by itself: SYSTEM was at it this morning, a person two days ago.
        var filter = new HistoryFilter(
            [HistoryLog.BySystem("BITS", HistoryLog.Day(20, 11)), HistoryLog.ByPerson("Spooler", HistoryLog.Day(18, 9))], HistoryLog.Now);
        var nothing = Texts.Of("gui.history.show.nothing", Texts.Of("gui.history.show.all"), Texts.Of("gui.history.show.anyTime"));

        filter.Groups[1].Single(choice => choice.Name == Texts.Of("gui.history.show.notSystem")).IsChosen = true;
        filter.Groups[2][1].IsChosen = true;

        Assert.Empty(filter.Rows);
        Assert.Equal(nothing, filter.Showing);

        // Emptying this search would bring nothing back, so that is not what is asked for.
        filter.SearchText = "spooler";
        Assert.Equal(nothing, filter.Showing);

        // With any time again it is the search that decides.
        filter.Groups[2][0].IsChosen = true;
        Assert.Single(filter.Rows);

        filter.SearchText = "nobody";
        Assert.Equal(Texts.Of("gui.history.search.nothing", "nobody"), filter.Showing);
    }

    [Fact]
    public void A_choice_from_a_menu_left_open_over_a_reading_does_what_it_says()
    {
        var filter = new HistoryFilter(HistoryLog.Ordinary().Changes, HistoryLog.Now);
        var held = filter.Groups[1].Single(choice => choice.Name == Texts.Of("gui.history.show.notSystem"));
        var gone = filter.Groups[2][1];

        filter.Renew([HistoryLog.ByPerson("Spooler", HistoryLog.Day(18, 10)), .. HistoryLog.Ordinary().Changes], HistoryLog.Now.AddDays(2));

        held.IsChosen = true;

        Assert.NotSame(held, filter.Groups[1][1]);
        Assert.True(filter.Groups[1][1].IsChosen);
        Assert.False(filter.Groups[1][0].IsChosen);
        Assert.DoesNotContain(filter.Rows, row => row.Entry == "BITS");

        // The last day has nothing in it now, so there is no such choice, and clicking the old one moves nothing.
        var shown = filter.Rows.ToList();

        gone.IsChosen = true;

        Assert.Equal(shown, filter.Rows);
    }

    private static string Counted(string key, int count) => Texts.Of("gui.history.show.counted", Texts.Of(key), count);
}
