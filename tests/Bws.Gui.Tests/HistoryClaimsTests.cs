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

        Assert.DoesNotContain(circular, line => line.Contains("lost nothing", StringComparison.Ordinal));
        Assert.DoesNotContain(Texts.Of("gui.history.log.autoBackup"), circular);
        Assert.Contains(Texts.Of("gui.history.log.autoBackup"), archived);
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

    private static string Counted(string key, int count) => Texts.Of("gui.history.show.counted", Texts.Of(key), count);
}
