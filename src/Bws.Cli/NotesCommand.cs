using Bws.Core;
using Bws.Core.Notes;
using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// <c>bws tag NAME TAG...</c>, <c>bws tag NAME --remove TAG...</c>, <c>bws note NAME TEXT</c> and
/// <c>bws note NAME --remove</c> - backlog 556 part (a), owner's decisions D2 and D4 of 2026-12-01.
///
/// <para>
/// <b>Its own type rather than a branch in Program</b>, which stands at the size ceiling - the way
/// <see cref="HistoryCommand"/> is. Program asks this for an answer and prints it like every other.
/// </para>
/// <para>
/// <b>Elevation is asked first, by this process, rather than discovered by the write.</b> Without it the
/// folder refuses - but how it refuses depends on whether it was made before the users of the machine
/// could read its list, and "the folder cannot be trusted" is the wrong thing to tell somebody whose only
/// problem is a prompt that is not elevated.
/// </para>
/// </summary>
internal static class NotesCommand
{
    /// <summary>
    /// The text for the data channel and the code to end on - or no text, when the run ends on something
    /// already said on the error channel.
    /// </summary>
    /// <param name="options">What was typed - the words were asked about in Refusals already.</param>
    /// <param name="entries">The listing, with the notes already in it (NotesPass).</param>
    /// <param name="home">The folder the file lives in - the administrators' folder, or a test's own.</param>
    /// <param name="elevated">Whether this process runs elevated.</param>
    internal static (string? Data, int Exit) Run(CommandLine options, IReadOnlyList<ScmEntry> entries, string home, bool elevated)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(entries);

        var found = entries.FirstOrDefault(entry =>
            string.Equals(entry.ServiceName, options.ServiceName, StringComparison.OrdinalIgnoreCase));

        if (found is null)
        {
            Console.Error.WriteLine(Texts.Of("cli.show.noSuchEntry", options.ServiceName));

            return (null, ExitCode.Usage);
        }

        if (!elevated)
        {
            Console.Error.WriteLine(Texts.Of("cli.notes.notElevated", OptionSurface.Spelling(options.Kind)));

            return (null, ExitCode.Runtime);
        }

        var asked = options.Notes;
        var tags = asked.Words.Select(ServiceNotes.Tidy).ToList();

        // The count of tags against what the entry has, read with the listing a moment ago. Two people
        // adding tags in the same second could pass one over the limit - the limit is there to keep one
        // entry from filling the file, and one tag over it does not.
        if (options.Kind == CommandKind.Tag && !asked.Remove
            && new ServiceNotes(found.Tags.ValueOr(null) ?? [], null).WhyNotTags(tags) is { } mistake)
        {
            Console.Error.WriteLine(Texts.Of("cli.notes.mistake." + mistake, EquivalentCommand.Typed(found.ServiceName)));

            return (null, ExitCode.Usage);
        }

        var written = NotesFile.Change(home, found.ServiceName, notes => (options.Kind, asked.Remove) switch
        {
            (CommandKind.Tag, false) => notes.WithTags(tags),
            (CommandKind.Tag, true) => notes.WithoutTags(tags),
            (_, false) => notes.WithNote(asked.Words[0]),
            _ => notes.WithNote(null)
        });

        if (written.Fault is { } fault)
        {
            Console.Error.WriteLine(Texts.Of("cli.notes.fault." + fault, NotesFile.PathIn(home), written.Detail));

            return (null, ExitCode.Runtime);
        }

        Admit(options, tags, written.Before!);

        return (Result(options.Kind, found.ServiceName, written.After!), ExitCode.Ok);
    }

    /// <summary>Tags asked to be removed that the entry did not have - said, because a typo would otherwise pass for done.</summary>
    private static void Admit(CommandLine options, IReadOnlyList<string> tags, ServiceNotes before)
    {
        var absent = tags.Where(tag => !before.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)).ToList();

        if (options.Kind == CommandKind.Tag && options.Notes.Remove && absent.Count > 0)
        {
            Console.Error.WriteLine(Texts.Of("cli.notes.notThere", options.ServiceName, Listed(absent)));
        }
    }

    /// <summary>What the entry carries now - the whole of it, so the line answers "what does it say now".</summary>
    private static string Result(CommandKind kind, string serviceName, ServiceNotes after) => (kind, after) switch
    {
        (CommandKind.Tag, { Tags.Count: > 0 }) => Texts.Of("cli.notes.tagsNow", serviceName, Listed(after.Tags)),
        (CommandKind.Tag, _) => Texts.Of("cli.notes.noTagsNow", serviceName),
        (_, { Note: { } note }) => Texts.Of("cli.notes.noteNow", serviceName, Printable.Of(note)),
        _ => Texts.Of("cli.notes.noNoteNow", serviceName)
    };

    private static string Listed(IEnumerable<string> tags) => string.Join(", ", tags.Select(Printable.Of));
}
