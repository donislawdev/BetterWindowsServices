using Bws.Cli;
using Bws.Cli.Mcp;
using Bws.Core;
using Bws.Core.Querying;

// Read what was typed, refuse what makes no sense, run one command, print one answer. What each command
// does is in a class of its own, and Commands says which one answers.

// THE WHOLE PROGRAM IS INSIDE THIS, AND UNTIL 2026-08-03 THE FIRST THIRTY LINES WERE NOT.
//
// The catch at the bottom describes itself as the entry point's, which is the right place for a
// broad one - and it started after the arguments had been read, after help and version had been
// answered, and after the query had been parsed. Those three are exactly the places that handle
// what a person typed, so the one part of the run most likely to meet something unexpected was
// the part with nothing behind it.
//
// MEASURED 2026-08-03: `bws list --query "name:*a*a..."` with about a thousand repetitions ended
// with an unhandled exception, a stack trace, and exit code 0xE0434352 - a number that is not in
// the table of exit codes and that no script can be expected to know. The parser has since been
// fixed to report that as a problem, which is the real repair, and this is the net underneath it:
// the next surprise in the same region ends with a sentence and code 1 rather than a crash.
//
// The line in the regression surface of docs/04 reading "every ending has a code from the table -
// PARTIAL, an unforeseen failure still falls into code 1" was not true here. It is now.
try
{
    var options = CommandLine.Read(args);

    // Version and help first, because neither depends on a verb, on options making sense, or on
    // the tool being able to reach the service manager. Why they answer the way they do lives in
    // Immediate, together with what this tool used to do instead.
    if (Immediate.Answer(options) is { } answered)
    {
        return answered;
    }

    // EVERYTHING WRONG WITH WHAT SOMEBODY TYPED, IN ONE PLACE AND BEFORE THE MANAGER IS OPENED.
    // Ten checks in an order that carries meaning, none of which needs a machine - the reasoning
    // for each is beside it in Refusals, where they moved on 2026-08-25 when the size ratchet
    // asked this file for a seam a second time. Immediate above was the first.
    if (Refusals.Answer(options) is { } mistyped)
    {
        return mistyped;
    }

    // Before anything is read or written, so the line stands above whatever the command says. After
    // help, version and a mistyped command, because none of those does anything worth warning about.
    Execution.AdmitRuntimeSettings();

    // The assistant server and what is said about it. It answers for itself: the server until the app closes it, and
    // the others without the service manager.
    if (McpCommand.Answer(options) is { } served)
    {
        return served;
    }

    // A saved search is a query too, read out of the account's preferences file, and before the manager for
    // the reason below. SavedQueryLookup says which of its answers is 1 and which is 2.
    if (SavedQueryLookup.Read(options, out var query) is { } unsaved)
    {
        return unsaved;
    }

    // Read the query before touching the system. A typo costs nothing this way, and the
    // alternative is enumerating hundreds of entries in order to throw them away.
    var parsed = QueryParser.Parse(query);

    if (!parsed.IsValid)
    {
        foreach (var problem in parsed.Problems)
        {
            Console.Error.WriteLine(QueryMessages.Of(problem));
        }

        // A query with a mistake in it filters nothing and says what is wrong. In a window
        // that means the listing stays as it was, and here it means no listing at all: a
        // terminal writes into pipes, and answering a typo with the unfiltered listing would
        // hand every entry to whatever comes next in the pipeline.
        return ExitCode.Usage;
    }

    // What a check expects, read here for the reason the query is: a typo in it costs nothing yet. Null on
    // every other verb.
    var expected = CheckCommand.Expected(options, out var unexpected);

    if (unexpected is { } badExpectation)
    {
        return badExpectation;
    }

    // Every command hands its text back, and exactly one place puts text on the data channel. Not tidiness:
    // it is what makes "could anything else have reached standard output" answerable by looking, and a guard
    // in the architecture tests holds it to one. No text means the command ended on something it already
    // said on the error channel.
    var (data, exit) = Commands.Run(options, parsed.Query!, expected);

    if (data is not null)
    {
        Output.Data(data);
    }

    return exit;
}
#pragma warning disable CA1031
// The entry point of a command line tool is the one place a broad catch is right.
// It does not swallow anything: the message goes to the error channel and the process
// ends with a failing code. The alternative is a stack trace in the user's face, which
// tells them less and looks like a crash.
//
// Where the others are, and why, is a list in BroadCatchGuards rather than a number here.
// This sentence used to carry the count and it rotted three times - "exactly two", then
// five, then six - which is what a number in a comment does, since nothing counts it. Now
// something does, and a broad catch appearing anywhere new fails a test instead of joining
// a tally nobody maintains.
catch (Exception failure)
{
    // The whole chain, not just the top message. A wrapper such as
    // TypeInitializationException says only "something threw", and the sentence that
    // actually explains the failure sits underneath it. Printing one line and dropping
    // the rest is the quiet kind of silence rule 8 forbids.
    //
    // THROUGH Causes SINCE 2026-09-03, AND THE LOOP THAT STOOD HERE LOOKED COMPLETE -
    // backlog 307. It walked InnerException, which is the whole chain for an ordinary
    // exception and one branch of a tree for an AggregateException. The listing and the
    // second pass both read several entries at once, which is exactly the shape that fails
    // several times at once and hands back one exception holding all of them - so the
    // failure this tool is most likely to meet is the one this loop read least of.
    foreach (var cause in Causes.Of(failure))
    {
        Console.Error.WriteLine(cause);
    }

    if (Execution.RightsAdvice(Session.IsElevated(), failure) is { } advice)
    {
        Console.Error.WriteLine(advice);
    }

    return ExitCode.Runtime;
}
#pragma warning restore CA1031
