using Bws.Core.Planning;
using Bws.Core.Tools;

namespace Bws.Cli;

/// <summary>
/// Everything wrong with what somebody typed, answered before the service manager is opened.
///
/// <b>Split out of Program.cs on 2026-08-25 when the size ratchet asked that file for a seam, which
/// is the second time it has asked and the second time the seam was already described by a comment
/// in it.</b> <see cref="Immediate"/> was the first. The subject here is one sentence: none of these
/// answers needs a machine, a query or a plan - they are all about the words, and they all end the
/// run with the code this tool reserves for what somebody typed wrongly.
///
/// <b>THE ORDER OF THE CHECKS IS PART OF WHAT THEY MEAN, AND IT IS NOT ALPHABETICAL.</b> A half
/// typed subcommand is asked about before an unknown option, because "snapshot" on its own would
/// otherwise be reported as an option nobody knows - and it is neither an option nor unknown. Each
/// one moved here in the order it stood, and moving one is a change to an answer rather than a tidy
/// up.
///
/// <b>Not one of these opens a handle or reads an entry</b>, which is the property that makes the
/// whole block worth having in front of the expensive work. Refusing a typo after eight hundred
/// entries have been read is a whole cold reading spent to say "you made a typo" - 136-144 ms here
/// and 215-234 ms on an eight-processor machine, measured 2026-09-28.
/// </summary>
internal static partial class Refusals
{
    /// <summary>
    /// Answers if there is something wrong to answer, and says nothing otherwise.
    /// </summary>
    /// <returns>The code to end on, or null when nothing about the words is wrong.</returns>

    // Long, and long WITH a list of unrelated mistakes, each three lines and a paragraph - splitting
    // the list would put the order above into two files where nothing holds it. It needed a
    // suppression while method length was counted in raw lines. Counted in lines of code it is one
    // under the method length ceiling, so it stands under it with no exemption. One more line puts
    // it ON the ceiling, which is still allowed - the second one crosses it, and that is the line
    // that asks for the seam. Backlog 24 is where the wider question lives.
    internal static int? Answer(CommandLine options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.BadVerb is not null)
        {
            // Named as a command rather than an option, and offered the nearest one. "Unknown option:
            // lst" was wrong twice over: lst is not an option, and the answer helped with nothing.
            //
            // A TOOL TYPED AS IF IT WERE A COMMAND - `bws fix printer` - is offered the line it lives
            // under, since 2026-10-20. Every tool sits under one word (owner's decision T-c), and the
            // ideas report wrote `bws fix`, so this is the mistake somebody reading it will make.
            var nearest = ToolCatalog.Named(options.BadVerb) is { } tool
                ? Verbs.Spelling(CommandKind.Tool) + " " + tool.Name
                : Suggestions.Nearest(options.BadVerb, Verbs.Words);

            Console.Error.WriteLine(nearest is null
                ? Texts.Of("cli.unknownCommand", options.BadVerb, string.Join(", ", Verbs.Words))
                : Texts.Of("cli.unknownCommandDidYouMean", options.BadVerb, nearest));

            Console.Error.WriteLine(Texts.Of("cli.usage"));
            return ExitCode.Usage;
        }

        if (options.BadSubcommand is not null)
        {
            // Ahead of the unknown-option check, because "snapshot" on its own would otherwise be
            // reported as an option nobody knows - and it is neither an option nor unknown.
            //
            // Two sentences rather than one, because the two cases are different and one wording
            // has to lie about one of them. Snapshot on its own is a command that is half typed.
            // Snapshot followed by a word we do not know is a command that does not exist. Which
            // noun it was, and so which sentence, is NotASubcommand's.
            Console.Error.WriteLine(NotASubcommand(options.Kind, options.BadSubcommand));
            Console.Error.WriteLine(Texts.Of("cli.usage"));
            return ExitCode.Usage;
        }

        if (options.Rejected.Count > 0)
        {
            // Diagnostics go to the error channel even when the run fails. The data channel stays
            // clean so a failed run never drops a stray line into somebody's pipe.
            Console.Error.WriteLine(Texts.Of("cli.unknownOption", string.Join(", ", options.Rejected)));
            Console.Error.WriteLine(Texts.Of("cli.usage"));
            return ExitCode.Usage;
        }

        if (options.Repeated.Count > 0)
        {
            // Accepted twice and honoured once is the same silence as accepted and ignored, which
            // this tool refuses everywhere else. The last one used to win without a word.
            Console.Error.WriteLine(Texts.Of("cli.optionGivenTwice", string.Join(", ", options.Repeated)));

            return ExitCode.Usage;
        }

        if (options.Incomplete.Count > 0)
        {
            // A different mistake from an unknown option, and it used to be reported as one -
            // sending somebody to hunt for a typo in a word they had spelled correctly.
            Console.Error.WriteLine(Texts.Of("cli.optionNeedsValue", string.Join(", ", options.Incomplete)));
            Console.Error.WriteLine(Texts.Of("cli.usage"));
            return ExitCode.Usage;
        }

        if (options.Kind == CommandKind.None)
        {
            Console.Error.WriteLine(Texts.Of("cli.usage"));
            return ExitCode.Usage;
        }

        if (options.Extra.Count > 0)
        {
            // AFTER THE VERB IS KNOWN, AND THAT IS WHY IT SITS HERE RATHER THAN BESIDE THE UNKNOWN
            // OPTION ABOVE. The sentence is about how many names THIS command has room for, so it
            // cannot be said until there is a command - and an unknown option stays the first
            // answer because it is the sharper mistake of the two.
            Console.Error.WriteLine(Texts.Of(
                "cli.wordsNotTaken",
                Verbs.Spelling(options.Kind),
                Texts.Of(Verbs.TakesWhat(options.Kind)),
                string.Join(", ", options.Extra)));

            Console.Error.WriteLine(Texts.Of("cli.usage"));
            return ExitCode.Usage;
        }

        if (options.Misplaced.Count > 0)
        {
            // An option that exists but not here. Refused rather than ignored: a switch that
            // quietly does nothing turns a runbook line into something that looks right and behaves
            // differently, and nobody finds out until it matters.
            foreach (var option in options.Misplaced)
            {
                Console.Error.WriteLine(Texts.Of(
                    "cli.optionNotForCommand",
                    option,
                    Verbs.Spelling(options.Kind),
                    string.Join(", ", OptionSurface.Accepts(option))));
            }

            return ExitCode.Usage;
        }

        return AboutTheAsk(options);
    }

    /// <summary>
    /// The sentence for a noun followed by a word it does not have: snapshot, tool, or tool fix.
    ///
    /// <b>The noun is read from the kind</b>, which is what CommandLine.BadSubcommand says it carries:
    /// <see cref="CommandKind.Tool"/> after <c>tool</c>, <see cref="CommandKind.Fixes"/> after
    /// <c>tool fix</c>, and nothing yet after snapshot. The two tool nouns offer the nearest name the way
    /// a mistyped command does, because a fix is a word somebody types from memory.
    /// </summary>
    private static string NotASubcommand(CommandKind noun, string typed)
    {
        if (noun == CommandKind.Tool)
        {
            var tools = ToolCatalog.All.Select(tool => tool.Name).ToList();

            return Suggestions.Nearest(typed, tools) is { } tool
                ? Texts.Of("cli.tool.unknownDidYouMean", typed, tool)
                : Texts.Of("cli.tool.unknown", typed, string.Join(", ", tools));
        }

        if (noun == CommandKind.Fixes)
        {
            var fixes = QuickFixes.All.Select(fix => fix.Name).ToList();

            return Suggestions.Nearest(typed, fixes) is { } fix
                ? Texts.Of("cli.fix.unknownDidYouMean", typed, fix)
                : Texts.Of("cli.fix.unknown", typed, string.Join(", ", fixes));
        }

        if (noun == CommandKind.Mcp)
        {
            return Suggestions.Nearest(typed, Verbs.McpWords) is { } word
                ? Texts.Of("cli.mcp.unknownWordDidYouMean", typed, word)
                : Texts.Of("cli.mcp.unknownWord", typed, string.Join(", ", Verbs.McpWords));
        }

        var available = string.Join(", ", Verbs.Subcommands);

        return typed.Length == 0
            ? Texts.Of("cli.subcommandMissing", available)
            : Texts.Of("cli.unknownSubcommand", typed, available);
    }

    /// <summary>
    /// What is wrong with the words a write verb needs beside it.
    ///
    /// <b>Its own method because these are the only checks here that know which verb they are
    /// looking at.</b> Everything above is about the shape of the line - an option nobody knows, a
    /// value nobody gave - and could be asked of any command. These are about arguments a
    /// particular verb needs: a NAME and a TYPE for the write verbs, a name for <c>show</c>, and
    /// two sides for <c>snapshot diff</c>.
    ///
    /// <b>It stopped being only about write verbs on 2026-08-26</b>, when the two read verbs that
    /// were asking the same kind of question inside <c>Program</c> moved here - after the manager
    /// had been read, which is exactly what this class is in front of it to avoid.
    /// </summary>
    private static int? AboutTheAsk(CommandLine options)
    {
        if (options.IsWrite && options.ServiceName.Length == 0)
        {
            // SPELLED THE WAY IT IS TYPED, and it used to be the name of the action value
            // lower-cased. That worked for exactly as long as every verb was one word: the fourth
            // is SetStartType, which reads "setstarttype" - a word nobody can type, going out in
            // the sentence that teaches somebody how to type it. The same mistake
            // Verbs.Spelling exists for, met again one file over.
            //
            // Two keys, because the example has to be a line that works. The shared sentence ends
            // "bws {0} Spooler --dry-run", which for this verb is itself an incomplete command - so
            // answering a missing name would have handed somebody their next mistake.
            Console.Error.WriteLine(Texts.Of(MissingName(options.Kind), Verbs.Spelling(options.Kind)));

            return ExitCode.Usage;
        }

        // THESE TWO STOOD INSIDE THEIR OWN BRANCHES IN Program UNTIL 2026-08-26, WHICH MEANT THEY
        // WERE ASKED AFTER THE MACHINE HAD BEEN READ. That is the one property this whole class
        // exists for: nothing here opens a handle, so a typo is answered before eight hundred
        // entries are enumerated. Both of these commands read the manager first and then said
        // "you left out an argument" - a whole cold reading of the manager spent to report a
        // missing word.
        //
        // Nothing about the answers changed. Same two sentences, same code, and the order they are
        // asked in is the order they stood in.
        if (options.Kind == CommandKind.Show && options.ServiceName.Length == 0)
        {
            // The name is required, and its absence is a usage mistake rather than an empty answer -
            // Verbs.TakesAName carries the whole of that argument.
            Console.Error.WriteLine(Texts.Of("cli.show.nameMissing"));

            return ExitCode.Usage;
        }

        if (options.Kind == CommandKind.SnapshotDiff)
        {
            // Two files, or one file and the machine. Never one file on its own: that would have
            // to be guessed into meaning something, and the only thing it could mean is the
            // expensive one. --live says it in a word, which is how E1 writes it.
            if (options.Path.Length == 0 || (options.Against.Length == 0 && !options.Live))
            {
                Console.Error.WriteLine(Texts.Of("cli.diff.needsTwoSides"));

                return ExitCode.Usage;
            }

            if (options.Live && options.Against.Length > 0)
            {
                // Three sides to a comparison with two. Refused rather than resolved by picking
                // one, because either choice would silently ignore something the person typed.
                Console.Error.WriteLine(Texts.Of("cli.diff.liveTakesOneFile"));

                return ExitCode.Usage;
            }
        }

        if (AboutTheForcing(options) is { } forced)
        {
            return forced;
        }

        if (AboutTheValues(options) is { } code)
        {
            return code;
        }

        if (options.BadTimeout is not null)
        {
            Console.Error.WriteLine(Texts.Of("cli.badTimeout", options.BadTimeout));
            return ExitCode.Usage;
        }

        return null;
    }

    /// <summary>
    /// What is wrong with a kill ask, or nothing.
    ///
    /// <b>--force skips every stop in front of the ending, the cascade's too</b>, so beside --dependents
    /// it promised dependants stopped and then ended the process under them - the preview and the run
    /// disagreeing, which is rule 5 of the untouchable list (stability report W-4, 2026-09-29). Refused
    /// here with both ways out, before anything is read. The core refuses the same shape loudly behind
    /// this. Its own method because AboutTheAsk stands close to the complexity ceiling.
    /// </summary>
    private static int? AboutTheForcing(CommandLine options)
    {
        if (options.Kind != CommandKind.Kill || !options.Force || !options.Dependents)
        {
            return null;
        }

        Console.Error.WriteLine(Texts.Of("cli.forceWithDependents", options.ServiceName));

        return ExitCode.Usage;
    }

    /// <summary>
    /// The sentence for a write verb given no name - one whose example is a line that works, so the two verbs
    /// carrying a value beside the name get examples carrying one.
    /// </summary>
    private static string MissingName(CommandKind kind) => kind switch
    {
        CommandKind.SetStartType => "cli.missingServiceName.startType",
        CommandKind.SetRecovery => "cli.missingServiceName.recovery",
        CommandKind.SetAccount => "cli.missingServiceName.account",
        _ => "cli.missingServiceName"
    };


    /// <summary>
    /// What is wrong with the values a verb carries, or nothing - the start type word, the recovery items and
    /// switches (since 2026-11-24), the account (since 2026-11-30), and since 2026-12-01 what a check carries:
    /// what to check and what to expect of it. Every other verb carries none.
    /// </summary>
    /// <remarks>
    /// One arm per verb since check arrived, where it was a chain of ifs - each verb's answer is its own
    /// method, and the verb is the whole of what picks it.
    /// </remarks>
    private static int? AboutTheValues(CommandLine options) => options.Kind switch
    {
        CommandKind.List => AboutTheSaved(options),
        CommandKind.Check => AboutTheSaved(options) ?? AboutTheCheck(options),
        CommandKind.SetAccount => AboutTheAccount(options),
        CommandKind.SetRecovery => AboutTheRecovery(options),
        CommandKind.Tag or CommandKind.Note => AboutTheNotes(options),
        CommandKind.McpAllow or CommandKind.McpConfig => AboutTheAssistants(options),
        _ when WriteCommands.NeedsAStartType(options.Kind) => AboutTheSetting(options.ServiceName, options.Setting),
        _ => null
    };

    /// <summary>What is wrong with a recovery ask, or nothing - RecoveryAsks says what and in which words.</summary>
    private static int? AboutTheRecovery(CommandLine options)
    {
        if (RecoveryAsks.Mistake(options.Recovery, options.ServiceName) is not { } mistake)
        {
            return null;
        }

        Console.Error.WriteLine(mistake);

        return ExitCode.Usage;
    }

    /// <summary>
    /// What is wrong with a start-type ask, or nothing.
    ///
    /// <b>Out of AboutTheAsk on 2026-09-24, when --stop brought a third refusal</b> - the first
    /// method here stands a line under the length ceiling, and the three answers are one subject:
    /// the value this verb carries and what may ride on it.
    /// </summary>
    private static int? AboutTheSetting(string serviceName, StartTypeAsk asked)
    {
        // Named as its own mistake rather than folded into "unknown option", because a value
        // left off is not a word nobody knows. That distinction has been paid for twice in this
        // tool already - once for a switch given without its value, once for a subcommand half
        // typed - and this is the third shape of it.
        if (asked.Word.Length == 0)
        {
            // The name the way it would have to be typed, because the sentence offers a line to type
            // (stability report W-12) - the same rule as every other line this tool hands out.
            Console.Error.WriteLine(Texts.Of(
                "cli.missingStartType", EquivalentCommand.Typed(serviceName), string.Join(", ", StartTypeWords.All)));

            return ExitCode.Usage;
        }

        var setting = WriteCommands.Named(asked.Word);

        if (setting is null)
        {
            // Says the word they wrote rather than "that is not a start type". Somebody who
            // typed "automatik" has read their own line twice by now, and the sentence that
            // repeats it back to them is the one that ends the search.
            Console.Error.WriteLine(Texts.Of(
                "cli.badStartType", asked.Word, string.Join(", ", StartTypeWords.All)));

            return ExitCode.Usage;
        }

        // --stop RIDES ON "disabled" AND NOTHING ELSE. It is offered by the plan under the one
        // sentence that says a disabled entry keeps running, and beside any other setting it would
        // be a second ask nobody was shown - "make it automatic and stop it" - which the core
        // refuses to plan. Turned back here with the word they wrote, before anything is read.
        if (asked.AlsoStop && setting != StartSetting.Disabled)
        {
            Console.Error.WriteLine(Texts.Of("cli.stopNeedsDisabled", asked.Word));

            return ExitCode.Usage;
        }

        // A limit with nothing to wait for. The setting is written the moment the manager answers, so the number
        // would be read by nobody - and a runbook carrying it would look as if it did something.
        if (asked.NamesALimit && !asked.AlsoStop)
        {
            Console.Error.WriteLine(Texts.Of("cli.timeoutNeedsStop", EquivalentCommand.Typed(serviceName)));

            return ExitCode.Usage;
        }

        return null;
    }
}
