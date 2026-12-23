namespace Bws.Architecture.Tests;

/// <summary>
/// The six numbers the file ratchet holds, and the record of why each stands where it does.
///
/// <b>LINES OF CODE SINCE 2026-09-23, AND EVERY NUMBER HERE STARTED AGAIN THAT DAY.</b> Until then
/// these were raw lines - comments and blank lines included - and this file carried four hundred
/// lines of their history, from 807 on 2026-08-02 down to 488. That history describes numbers that
/// no longer exist, so it is not kept beside these ones. It is in this file's git history as of
/// commit 4353527, which is where to read how each seam was found.
///
/// <b>Four lessons from that history still hold, and they are the reason this file looks the way
/// it does:</b>
///
///   1. Every step down was forced by the ceiling, never done for tidiness, and every split followed
///      a seam that was already there once somebody was made to look for one. That is the whole
///      argument for a ceiling.
///   2. Sessions shortened a fresh comment to fit under the number at least three times - and the
///      theme's values file was "cured" three times in one session by deleting its own reasoning.
///      That is what counting only lines of code ends.
///   3. A ceiling left above the file it holds was let through by a hundred lines of slack at least
///      five times, each time caught only by a mutation run in the full gate. That is what pinning
///      the number exactly ends: the test now says so on the next run, and names the new number.
///   4. "Set it once, at the end" was written three times and broken anyway, because it is hard to
///      know when the end has arrived. With exact pinning the question stops mattering - the number
///      is whatever the tree measures when the change is committed.
///
/// The ceilings are the largest file in each pool on 2026-09-23. The counts are how many files stood
/// within 70% of that ceiling - <see cref="ShapeCeilings.NearShare"/> - which replaced a fixed five
/// hundred lines, so the band follows its ceiling down instead of going quiet under it.
/// </summary>
internal static class SizeCeilings
{
    /// <summary>
    /// 270 lines of code, Gui/ViewModels/Suggesting.cs, since 2026-12-23 - when the bar of actions and the two heavy
    /// asks left Catalogue.Views.cs, 275 until then. PlanBuilder.cs stands at 265.
    /// </summary>
    internal const int LongestShippedFile = 270;

    /// <summary>
    /// Fourteen at 189 or more (70% of 270 is 189): Suggesting, PlanBuilder, Catalogue.Views, Columns,
    /// QueryFields, PlanRunner, WindowsBinaryInspector, WindowsScmControl, ForcedStop, ColumnLayout, ListColumns,
    /// QueryValueReader, MainViewModel and the command line's Refusals. Twelve until 2026-12-23, when the ceiling came
    /// down five and the last two, at 192 and 190 and no longer than before, were inside the band that followed it.
    /// Fifteen until 2026-12-22, when the command line's Program became one class per command,
    /// its reader two small ones, and the plan sheet's Planned stopped listing what has moved - all three left the
    /// band. Seven until 2026-11-25, when the
    /// ceiling came down ten lines and the band followed it - no file grew, and the owner's decision that day was
    /// to count what the band now holds (`docs/PROJEKT-LUKI-SERVICES-MSC-20261123.md` section 8, P5). Fourteen
    /// until 2026-12-01, when the ceiling came down three more and Planned.cs, at 194 and untouched, was inside
    /// the band that followed it - the same case, counted the same way.
    /// </summary>
    internal const int ShippedFilesNearLongest = 14;

    /// <summary>
    /// 176 lines of markup, Themes/Controls.xaml, since 2026-09-29 - PlanView.xaml stood on 178 and
    /// came down to 174 when W6 moved the look of its two sections of commands and its body into
    /// Themes/Plan.xaml. Themes/Catalogue.xaml is 168 and OverviewView.xaml 149.
    /// </summary>
    internal const int LongestShippedMarkupFile = 176;

    /// <summary>
    /// Four at 124 or more (70% of 176 is 123.2): Controls, PlanView, Catalogue and OverviewView.
    /// PlanFooter.xaml stands one line under, at 123.
    /// </summary>
    internal const int MarkupFilesNearLongest = 4;

    /// <summary>
    /// 406 lines of code, Gui.Tests/MainViewModelTests.cs. Held to the same rule as the product on
    /// purpose: a test file nobody can read is a test file nobody checks.
    ///
    /// 407 until 2026-09-23, when the unused-member rule switched on that day found a forwarder
    /// at the bottom of the file that no test called.
    /// </summary>
    internal const int LongestTestFile = 406;

    /// <summary>
    /// Four at 285 or more: MainViewModelTests, Fakes/Specimens, QueryMatchingTests, CatalogueGuards.
    /// The reader behind the shape guards stood third at 358 on the day it was written, and was split
    /// in two the same hour rather than counted - one job per file.
    /// </summary>
    internal const int TestFilesNearLongest = 4;
}
