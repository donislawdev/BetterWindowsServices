using System.IO;
using Bws.Core.Querying;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The saved searches in the preferences file the windows share - backlog 556 part b, decision D14: what one
/// window writes another keeps, a write the file refused is made by the next one, and what a save says is
/// judged against the list that reached the disk. Out of SavedSearchGuards on 2026-12-08, when the size ratchet
/// counted that file among the long ones - that one is about the sheet and the rows, this one about the file.
/// </summary>
public sealed class SavedSearchFileGuards
{
    /// <summary>The names of the saved searches on disk, as a new window reads them.</summary>
    internal static string[] Names(PreferencesFile file) => [.. new KeptColumns(file).SavedQueries.Select(one => one.Name)];

    /// <summary>
    /// Two windows open at once keep each other's saved searches - decision D14. Each saves one, the first
    /// writes something unrelated, the second deletes the first one's search, and the first closing does not
    /// bring it back. CANARY: the same file written the way every other list in it is written - the last
    /// window's whole word - fails the same check, so the check can tell a merge from an overwrite.
    /// </summary>
    [Fact]
    public void Two_windows_keep_each_others_saved_searches()
    {
        var file = WpfHost.Nowhere();
        var says = new Says();
        var first = new KeptColumns(file);
        var second = new KeptColumns(file);

        Assert.Equal(SaveAnswer.Saved, first.Save(new("Running", "status:running"), says));
        Assert.Equal(SaveAnswer.Saved, second.Save(new("Drivers", "type:driver"), says));

        first.TheFiltersWere(folded: true, says);
        Assert.Equal(["Running", "Drivers"], Names(file));

        Assert.True(second.Unsave("Running", says));
        first.TheFiltersWere(folded: false, says);
        Assert.Equal(["Drivers"], Names(file));
        Assert.Empty(says.Problem);

        Assert.Null(file.Write(ColumnLayouts.Default with { SavedQueries = [new("Running", "status:running")] }));
        Assert.NotEqual(["Drivers"], Names(file));
    }

    /// <summary>A save the file refused is said, stays in the window, and goes on disk with the next write.</summary>
    [Fact]
    public void A_save_the_file_refused_is_written_by_the_next_write()
    {
        var file = WpfHost.Nowhere();
        var says = new Says();
        var kept = new KeptColumns(file);

        kept.TheFiltersWere(folded: true, says);

        // Held open the way another program can hold it: readable, but not to be replaced.
        using (new FileStream(file.Where, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Equal(SaveAnswer.NotOnDisk, kept.Save(new("Running", "status:running"), says));
        }

        Assert.NotEmpty(says.Problem);
        Assert.Empty(Names(file));
        Assert.Equal("Running", Assert.Single(kept.SavedQueries).Name);

        kept.TheFiltersWere(folded: false, says);

        Assert.Equal(["Running"], Names(file));
    }

    /// <summary>
    /// What a save says is judged against the list that was written, not the one this window held - CodeRabbit on
    /// #149. Another window saved the name since: this replaced it. Another window deleted it: this added it.
    /// Another window filled the list: this was not kept, and the file holds what that window wrote. CANARY: before
    /// each save, this window's own list gives the other answer, so the check can tell the two lists apart.
    /// </summary>
    [Fact]
    public void A_save_says_what_happened_to_the_list_on_disk_whatever_this_window_held()
    {
        var file = WpfHost.Nowhere();
        var says = new Says();
        var first = new KeptColumns(file);
        var second = new KeptColumns(file);

        Assert.Equal(SaveAnswer.Saved, first.Save(new("Running", "status:running"), says));
        Assert.Null(SavedQueries.Named(second.SavedQueries, "running"));
        Assert.Equal(SaveAnswer.Replaced, second.Save(new("running", "status:running start:auto"), says));

        Assert.True(first.Unsave("Running", says));
        Assert.NotNull(SavedQueries.Named(second.SavedQueries, "Running"));
        Assert.Equal(SaveAnswer.Saved, second.Save(new("Running", "status:running"), says));

        Assert.Null(file.Write(ColumnLayouts.Default with
        {
            SavedQueries = [.. Enumerable.Range(0, SavedQueries.MostKept).Select(at => new SavedQuery($"Search {at}", "status:running"))]
        }));
        Assert.Equal(SaveAnswer.Full, second.Save(new("One more", "type:driver"), says));
        Assert.Equal(SavedQueries.MostKept, Names(file).Length);
        Assert.DoesNotContain("One more", Names(file));
        Assert.Null(SavedQueries.Named(second.SavedQueries, "One more"));
        Assert.Empty(says.Problem);
    }
}
