using System.Text;
using Bws.Core;
using Bws.Core.Planning;
using Bws.Core.Querying;

namespace Bws.Cli;

/// <summary>
/// <c>--saved NAME</c>: the query a search saved in the window stands for, read out of the account's preferences
/// file before the manager is opened - since 2026-12-07, backlog 556 part (b), owner's decisions D11 and D12.
///
/// <para>
/// <b>Read through the core, the way the window reads it</b> (PreferencesDocument and SavedQueries), so the file is
/// one thing to both: the same megabyte ceiling, the same strict decoder, the same schemas, and the same rule
/// about which elements of the list count. Nothing here writes, and nothing here moves an unreadable file aside -
/// that is the window's to do, and a command line that tidied somebody's profile would be a write nobody asked for.
/// </para>
/// <para>
/// <b>Two codes, and which is which is D12.</b> A name that is not there, and a saved query this build cannot
/// read, are mistakes in what was asked for - 2, like a query typed wrong. A file that cannot be opened, is not
/// text, is too big, is not one of ours or comes from a newer build, and an account with no profile folder, are
/// a command that could not be carried out - 1, with the file named, because that is what a person goes to look at.
/// </para>
/// </summary>
internal static class SavedQueryLookup
{
    /// <summary>
    /// The query to run - the one typed, or the one the saved name stands for - or the code to end on, with
    /// what went wrong already said on the error channel.
    /// </summary>
    internal static int? Read(CommandLine options, out string? query)
    {
        ArgumentNullException.ThrowIfNull(options);

        var found = Look(options, PreferencesDocument.InTheProfile());

        foreach (var line in found.Said)
        {
            Console.Error.WriteLine(line);
        }

        query = found.Query;

        return found.Refused;
    }

    /// <summary>
    /// What the line asks for, with the preferences file looked for in this folder - the seam a test uses, the
    /// way the window's PreferencesFile takes a folder. An empty folder is an account Windows names none for.
    /// </summary>
    internal static SavedLookup Look(CommandLine options, string folder)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(folder);

        if (options.Saved is not { } name)
        {
            return new SavedLookup(options.Query, Refused: null, Said: []);
        }

        if (folder.Length == 0)
        {
            return Failed(Texts.Of("cli.saved.noProfile"));
        }

        var path = Path.Combine(folder, PreferencesDocument.Name);

        if (Kept(path, out var kept) is { } unread)
        {
            return unread;
        }

        if (SavedQueries.Named(kept, name) is not { } saved)
        {
            return Unknown(name, kept, path);
        }

        var parsed = QueryParser.Parse(saved.Query);

        if (!parsed.IsValid)
        {
            // Said which search it is and what it holds, because the person did not type this query and may
            // not remember it - and the mistakes below it read exactly as a typed query's would.
            return new SavedLookup(
                Query: null,
                Refused: ExitCode.Usage,
                Said: [Texts.Of("cli.saved.doesNotRead", EquivalentCommand.Typed(saved.Name), saved.Query), .. parsed.Problems.Select(QueryMessages.Of)]);
        }

        return new SavedLookup(saved.Query, Refused: null, Said: []);
    }

    /// <summary>
    /// The saved searches in the file, or the answer for a file that could not be read. A file that is not there
    /// holds none - the ordinary state of an account that never saved one, answered as a name not found.
    /// </summary>
    private static SavedLookup? Kept(string path, out IReadOnlyList<SavedQuery> kept)
    {
        kept = [];
        string? text;

        try
        {
            text = PreferencesDocument.ReadText(path);
        }
        catch (IOException problem)
        {
            // ABSENT IS DECIDED BY THE OPEN THAT FAILED, NOT BY A QUESTION ASKED BEFORE IT. File.Exists answers
            // false for a folder standing at the path and for a folder this account may not look into, which
            // turned both into "no saved searches" with code 2 - CodeRabbit on #149. Only a file or folder that is
            // not there is the account that never saved one. Anything else at the path is code 1, named.
            return problem is FileNotFoundException or DirectoryNotFoundException
                ? null
                : Failed(Texts.Of("cli.saved.unread", path, problem.Message));
        }
        catch (UnauthorizedAccessException problem)
        {
            return Failed(Texts.Of("cli.saved.unread", path, problem.Message));
        }
        catch (DecoderFallbackException problem)
        {
            return Failed(Texts.Of("cli.saved.unread", path, problem.Message));
        }

        if (text is null)
        {
            return Failed(Texts.Of("cli.saved.tooBig", path, PreferencesDocument.Biggest / 1024));
        }

        var tree = PreferencesDocument.Open(text);

        if (tree.OtherSchemaVersion is { } other)
        {
            return Failed(Texts.Of(
                "cli.saved.otherSchema", path, other, PreferencesDocument.OldestSchemaVersionRead, PreferencesDocument.CurrentSchemaVersion));
        }

        if (tree.Root is not { } root)
        {
            return Failed(Texts.Of("cli.saved.unread", path, tree.Unreadable ?? string.Empty));
        }

        kept = SavedQueries.From(root[SavedQueries.Key]);

        return null;
    }

    /// <summary>
    /// A name that is not saved: the nearest one when one is close, else every name there is - and always whose
    /// they are. <b>The account is the thing most often wrong</b>: a monitoring agent running as SYSTEM reads
    /// SYSTEM's profile, not the profile of the person who saved the search in the window.
    /// </summary>
    private static SavedLookup Unknown(string name, IReadOnlyList<SavedQuery> kept, string path)
    {
        var names = kept.Select(search => search.Name).ToList();
        var typed = EquivalentCommand.Typed(name);

        var first = names.Count == 0
            ? Texts.Of("cli.saved.noneKept", typed)
            : Suggestions.Nearest(name, names) is { } nearest
                ? Texts.Of("cli.saved.unknownDidYouMean", typed, EquivalentCommand.Typed(nearest))
                : Texts.Of("cli.saved.unknown", typed, string.Join(", ", names.Select(EquivalentCommand.Typed)));

        return new SavedLookup(Query: null, Refused: ExitCode.Usage, Said: [first, Texts.Of("cli.saved.whose", path)]);
    }

    private static SavedLookup Failed(string sentence) => new(Query: null, Refused: ExitCode.Runtime, Said: [sentence]);
}

/// <summary>What <see cref="SavedQueryLookup.Look"/> found.</summary>
/// <param name="Query">The query to run. Null when there is none to run, or when <paramref name="Refused"/> says why not.</param>
/// <param name="Refused">The code to end on, or null when the command goes on.</param>
/// <param name="Said">What to say on the error channel, in order - empty when the command goes on.</param>
internal sealed record SavedLookup(string? Query, int? Refused, IReadOnlyList<string> Said);
