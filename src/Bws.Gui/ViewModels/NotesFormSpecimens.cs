using System.Globalization;
using Bws.Core;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The tags and note form in the states the component catalogue shows it in (GUI rule 4) - backlog 556 part C.
/// Built from the form's own constructor and setters, the way the window builds it, so a state here cannot be one
/// the form never reaches.
/// </summary>
internal static class NotesFormSpecimens
{
    /// <summary>Tags and a note typed over an entry that had neither - the save button live.</summary>
    internal static NotesForm Edited()
    {
        var form = Over(Reading<IReadOnlyList<string>>.Absent(), Reading<string>.Absent(), elevated: true);

        form.TagsText = "prod, print, do-not-touch";
        form.NoteText = "Restart only after 22:00." + Environment.NewLine + "The print queue of the second floor depends on it.";

        return form;
    }

    /// <summary>An entry nobody tagged, nothing typed yet - the button off, and the line beside it saying why.</summary>
    internal static NotesForm Nothing() => Over(Reading<IReadOnlyList<string>>.Absent(), Reading<string>.Absent(), elevated: true);

    /// <summary>The file could not be read: the boxes locked and empty, and the sentence under the heading says why.</summary>
    internal static NotesForm Unreadable() => Over(
        Reading<IReadOnlyList<string>>.Denied(5, @"C:\ProgramData\BetterWindowsServices OthersCanChange"),
        Reading<string>.Denied(5, @"C:\ProgramData\BetterWindowsServices OthersCanChange"),
        elevated: true);

    /// <summary>A tag over the limit and a note holding a control character - both boxes red, both sentences under them.</summary>
    internal static NotesForm Mistyped()
    {
        var form = Over(Reading<IReadOnlyList<string>>.Present(["prod"]), Reading<string>.Absent(), elevated: true);

        form.TagsText = "prod, " + new string('x', 48);
        // The bell as a number rather than an escape, so no tool that writes this file can turn it into the character itself.
        form.NoteText = "A bell " + (char)7 + " in a note";

        return form;
    }

    /// <summary>A change being written: the button off while it is.</summary>
    internal static NotesForm Saving()
    {
        var form = Edited();
        form.Saving(busy: true);

        return form;
    }

    /// <summary>
    /// A window without administrator rights over the most an entry can carry: twenty tags of forty characters
    /// and the longest text the catalogue has - the boxes locked, the way to rights under the heading.
    /// </summary>
    internal static NotesForm Longest(string longText)
    {
        IReadOnlyList<string> tags =
            [.. Enumerable.Range(1, 20).Select(number => ("tag-" + number.ToString("00", CultureInfo.InvariantCulture) + "-").PadRight(40, 'w'))];

        return Over(Reading<IReadOnlyList<string>>.Present(tags), Reading<string>.Present(longText), elevated: false);
    }

    private static NotesForm Over(Reading<IReadOnlyList<string>> tags, Reading<string> note, bool elevated) =>
        new("Spooler", "Print Spooler", tags, note, elevated);
}
