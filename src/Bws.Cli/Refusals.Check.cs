using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// What is wrong with a check ask, before the manager is opened - since 2026-12-01, backlog 556 part (c). A
/// file of its own because the class stood near the length ceiling. Since 2026-12-07 also a saved search asked
/// for beside a query, on check and on list (part b).
/// </summary>
internal static partial class Refusals
{
    /// <summary>
    /// A saved search and a query on one line, or nothing - refused rather than combined, because either
    /// reading would quietly drop half of what was typed (decision D12). What the name stands for is read
    /// later, beside the query (SavedQueryLookup): it needs the preferences file, and nothing here reads one.
    /// </summary>
    private static int? AboutTheSaved(CommandLine options)
    {
        if (options.Saved is null || options.Query is null)
        {
            return null;
        }

        Console.Error.WriteLine(Texts.Of("cli.saved.andQuery"));

        return ExitCode.Usage;
    }

    /// <summary>
    /// What is wrong with a check ask, or nothing: a name and a query together, neither of them, or no
    /// <c>--expect</c>. The expectation itself is read after these, beside the query, because reading it is
    /// the query parser's work (CheckCommand.Expected). A saved search is a query here - it picks entries the
    /// way --query does.
    /// </summary>
    /// <remarks>
    /// <b>A name and a query together is refused rather than resolved.</b> Either reading - the name inside
    /// the query, or both checked - would quietly ignore half of a line somebody wrote, and a check that
    /// answers a narrower question than it was asked is the one kind of green this verb must never give.
    /// </remarks>
    private static int? AboutTheCheck(CommandLine options)
    {
        var key = (options.ServiceName.Length > 0, (options.Query ?? options.Saved) is not null) switch
        {
            (true, true) => "cli.check.nameAndQuery",
            (false, false) => "cli.check.nothingToCheck",
            _ when options.Expect is null => "cli.check.expectMissing",
            _ => null
        };

        if (key is null)
        {
            return null;
        }

        Console.Error.WriteLine(Texts.Of(key));

        return ExitCode.Usage;
    }

    /// <summary>
    /// What is wrong with a tag or note ask, or nothing - since 2026-12-01, backlog 556 part (a): no name, no tags,
    /// a note in more than one piece, text beside <c>--remove</c>, or a tag or note the file would not keep.
    /// Beside the check's answer because both are the asks that arrived that day.
    /// </summary>
    private static int? AboutTheNotes(CommandLine options)
    {
        var key = options.ServiceName.Length == 0
            ? "cli.notes.nameMissing." + OptionSurface.Spelling(options.Kind)
            : options.Notes.Mistake(options.Kind);

        if (key is null)
        {
            return null;
        }

        // The name as it has to be typed, because every one of these sentences ends on a command to copy,
        // and a name with a space in it would come apart there (the way cli.missingAccount does it).
        Console.Error.WriteLine(Texts.Of(key, EquivalentCommand.Typed(options.ServiceName)));

        return ExitCode.Usage;
    }
}
