using Bws.Core;
using Bws.Core.Assistants;
using Bws.Core.Planning;
using CsCheck;

namespace Bws.Cli.Tests;

/// <summary>
/// Anything typed after <c>bws</c> ends before the service manager is opened in one of two ways: an
/// answer that says something, or a command whole enough to run - never an exception, and never a
/// mistake let through in silence.
///
/// <b>The same three steps Program.cs takes, in the same order, and nothing after them.</b> The
/// reader, the answers that need no machine (version, help, the licence), and the refusals. What a
/// run does next needs a machine and is not asked here. The claim about what passes is the one
/// PlanCommand.Asked relies on: a start type is never missing where the verb needs one, because a
/// refusal has already turned that back.
///
/// <b>Why help may win over a mistake.</b> Help and version are read before the line is judged, on
/// purpose (Immediate.cs) - so the property does not ask that every mistake is refused, only that
/// every ending says something: an exit code from the table, and a line on the channel it belongs on.
/// </summary>
[Collection(nameof(SharedConsole))]
public sealed class CommandLinePropertyTests
{
    [Fact]
    [Trait("search", "weekly")]
    public void Any_words_end_in_an_answer_that_says_something_or_a_command_whole_enough_to_run()
    {
        Lines.Searched(Ends, new(5_000) { Threads = 1, Print = words => $"[{string.Join(", ", words.Select(word => $"<{word}>"))}]" });
    }

    /// <summary>
    /// The words drawn are the ones the command line reads, out of its own table. A kind of command with no
    /// row there is a kind nobody can type, and it turns this red.
    /// </summary>
    [Fact]
    public void The_words_drawn_above_reach_every_kind_of_command()
    {
        // "snapshot" is a noun and reaches nothing alone - the two words after it are what it reaches.
        // "tool" reaches its list alone, and the rest by the words after it: the list of fixes, one fix, and the
        // tool that checks the drivers. "mcp" is a command alone, and the beginning of four others.
        var reached = Verbs.Words
            .Select(verb => CommandLine.Read([verb]).Kind)
            .Concat(new[] { "create", "diff" }.Select(word => CommandLine.Read(["snapshot", word]).Kind))
            .Append(CommandLine.Read(["tool", "fix"]).Kind)
            .Append(CommandLine.Read(["tool", "fix", "printer"]).Kind)
            .Append(CommandLine.Read(["tool", "memory-integrity"]).Kind)
            .Concat(Verbs.McpWords.Select(word => CommandLine.Read([Verbs.Mcp, word]).Kind))
            .ToHashSet();

        var missing = Enum.GetValues<CommandKind>().Where(kind => kind != CommandKind.None && !reached.Contains(kind)).ToArray();

        Assert.True(missing.Length == 0, $"No word drawn by the property reaches {string.Join(", ", missing)}.");
    }

    private static bool Ends(string[] words) =>
        WithTheConsoleCaught((output, error) =>
        {
            var read = CommandLine.Read(words);

            // Each ending on its own channel and nothing on the other: an answer is the output of the
            // run, a refusal is a diagnostic beside it, and a line that goes on to the manager has said
            // nothing yet. Review of #75: an ending that wrote to both would have passed.
            if (Immediate.Answer(read) is { } answered)
            {
                return answered == ExitCode.Ok && Said(output) && !Said(error);
            }

            return Refusals.Answer(read) is { } refused
                ? refused == ExitCode.Usage && Said(error) && !Said(output)
                : WholeEnoughToRun(read) && !Said(output) && !Said(error);
        });

    private static bool Said(StringWriter channel) => !string.IsNullOrWhiteSpace(channel.ToString());

    /// <summary>What the commands go on to rely on once nothing has answered or refused.</summary>
    private static bool WholeEnoughToRun(CommandLine read) =>
        read.NothingWrong
        && read.Kind != CommandKind.None
        && (!read.IsWrite || read.ServiceName.Length > 0)
        && ItsOwnWordsAreWhole(read)
        && WhatFollowsMcpIsWhole(read);

    /// <summary>The words a verb takes after the name, where it takes any - a start type, the actions, an account.</summary>
    private static bool ItsOwnWordsAreWhole(CommandLine read) => read.Kind switch
    {
        CommandKind.SetRecovery => RecoveryAsks.Change(read.Recovery) is not null,
        CommandKind.SetAccount => read.Account.Word.Length > 0,

        CommandKind.Check => CheckIsWhole(read),

        // A name, and words that make a whole ask - NotesCommand reads the first word as the note.
        CommandKind.Tag or CommandKind.Note => read.ServiceName.Length > 0 && read.Notes.Mistake(read.Kind) is null,
        _ => !WriteCommands.NeedsAStartType(read.Kind) || WriteCommands.Named(read.Setting.Word) is not null
    };

    /// <summary>
    /// An expectation, and exactly one of a name and a query - CheckCommand reads the expectation as there. A
    /// search saved under a name stands for a query (--saved, since 2026-12-07), as Refusals.Check counts it.
    /// </summary>
    private static bool CheckIsWhole(CommandLine read) =>
        read.Expect is not null && (read.ServiceName.Length > 0) != ((read.Query ?? read.Saved) is not null);

    /// <summary>A step there is, or an app there is. Only the app may be left out, which lists them.</summary>
    private static bool WhatFollowsMcpIsWhole(CommandLine read) => read.Kind switch
    {
        CommandKind.McpAllow => AssistantReachWords.Allowable.Contains(read.Text.Mcp, StringComparer.OrdinalIgnoreCase),
        CommandKind.McpConfig => read.Text.Mcp is not { } app || AssistantApps.Named(app) is not null,
        _ => true
    };

    private static bool WithTheConsoleCaught(Func<StringWriter, StringWriter, bool> check)
    {
        var (wasOut, wasError) = (Console.Out, Console.Error);
        using var output = new StringWriter();
        using var error = new StringWriter();

        Console.SetOut(output);
        Console.SetError(error);

        try
        {
            return check(output, error);
        }
        finally
        {
            Console.SetOut(wasOut);
            Console.SetError(wasError);
        }
    }

    private static readonly Gen<string> Cased = Gen.OneOf([.. Verbs.Words]).SelectMany(verb =>
        Gen.OneOf(verb, verb.ToUpperInvariant(), char.ToUpperInvariant(verb[0]) + verb[1..]));

    private static readonly Gen<string> Value = Gen.Frequency(
        (3, Gen.OneOf([.. Enum.GetValues<StartSetting>().Select(setting => StartTypeWords.Of(setting) ?? "none")])),
        (3, Gen.OneOf("5", "0", "-1", "600", "601", "99999999999", "1.5", "abc", "", " ", "\t")),
        (2, Gen.OneOf("status:running", "!!!", "name:\"x", "\"\"", "name:spool*", "pid:>4")),
        (2, Gen.OneOf("Spooler", "AMD Crash Defender Service", "MSSQL$SQLEXPRESS", "-leading", "a.json", "create", "diff", "restore", "fix", "printer", "prnter", "memory-integrity", "allow", "deny", "status", "config", "read", "risky", "claude-code")),
        (2, Gen.OneOf("restart:1m", "restart", "nothing", "nothing:5s", "none", "reboot:0", "program:99999999999d", "never", "1d", "2026-12-01", "yes", "maybe")),
        (2, Gen.OneOf(@".\BwsLabAcct", "LocalService", @"NT AUTHORITY\Local Service", "user@host", @"CONTOSO\gmsa$")));

    private static readonly Gen<string> Switch = Gen.Frequency(
        (8, Gen.OneOf([.. OptionSurface.Surface.Select(entry => entry.Option)])),
        (2, Gen.OneOf("--help", "-h", "--version", "--", "-", "--=", "-json", (char)0x2014 + "json", "--JSON")),
        (2, Gen.OneOf("--query=", "--expect=", "--saved=", "--since=", "--note=", "--timeout=", "--reset=", "--program=", "--on-error-stops=", "--remove-logon-right=")
            .SelectMany(option => Value.Select(value => option + value))),
        (1, Gen.OneOf([.. OptionSurface.Surface.Select(entry => entry.Option)]).Select(option => option[..^1])));

    private static readonly Gen<string> Word = Gen.Frequency(
        (4, Cased),
        (5, Switch),
        (5, Value),
        (1, Gen.String[Gen.Char[' ', '~'], 0, 12]));

    private static readonly Gen<string[]> Lines = Word.Array[0, 8];

    /// <summary>
    /// The recovery line a plan hands somebody to paste, typed back into this tool, writes the same recovery -
    /// any list of actions, any delay and period the manager can hold, any program and message. EquivalentCommand's
    /// property asks the same of every other verb and leaves this one out, because its ask is a list with five
    /// parts, each of which may be there or not.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void Any_recovery_the_plan_writes_out_comes_back_through_PowerShell_as_the_same_one()
    {
        Changes.Searched(
            change => Back(change, new PowerShellWords()) && Back(change, PowerShellWords.WindowsPowerShell()),
            new(10_000) { Print = change => $"{change} as <{EquivalentCommand.For(Ask(change))}>" });
    }

    private static bool Back(RecoveryChange change, PowerShellWords shell)
    {
        var read = CommandLine.Read([.. shell.Of(EquivalentCommand.For(Ask(change))).Skip(1)]);

        // An empty list of actions is typed as "none", and none takes no period beside it - the words leave the
        // period out, because a period over no actions counts nothing.
        var parts = change.Writes(RecoveryParts.Actions) && change.To.List.Items.Count == 0
            ? change.Parts & ~RecoveryParts.ResetPeriod
            : change.Parts;

        return read.NothingWrong
            && Refusals.Answer(read) is null
            && read.ServiceName == "Spooler"
            && RecoveryAsks.Change(read.Recovery) is { } back
            && back.Parts == parts
            && back.Agrees(change.To, back.To);
    }

    private static ServiceAction Ask(RecoveryChange change) => new(ActionKind.SetRecovery, "Spooler", Recovery: change);

    /// <summary>What a program's path or a message holds - printable, and heavy on what a shell reads as its own.</summary>
    private static readonly Gen<string?> Typed = Gen.Frequency(
        (1, Gen.Const((string?)null)),
        (1, Gen.OneOf("-report", "--message", "none", "=", "a=b", "\"C:\\Program Files\\x.exe\" -now", "ends\\").Select(text => (string?)text)),
        (4, Gen.String[Gen.OneOf([.. "abcXYZ019 .:/\\\"'`$%&|<>^()[]{};,=-!?*#@~"]), 1, 30].Select(text => (string?)text)));

    /// <summary>Whole units as well as odd ones, up to the 32 bits the manager holds a delay and a period in.</summary>
    private static readonly Gen<long> Count = Gen.Frequency(
        (4, Gen.OneOf(0L, 1, 500, 1_000, 60_000, 90_000, 3_600_000, 86_400_000, uint.MaxValue - 1)),
        (2, Gen.UInt.Select(value => Math.Min((long)value, uint.MaxValue - 1))));

    private static readonly Gen<RecoveryItem> Item =
        from action in Gen.OneOf(RecoveryAction.RestartService, RecoveryAction.RunProgram, RecoveryAction.RestartComputer, RecoveryAction.Nothing)
        from delay in Count
        select new RecoveryItem(action, TimeSpan.FromMilliseconds(delay));

    private static readonly Gen<RecoveryChange> Changes =
        from parts in Gen.Int[1, 31]
        from items in Item.List[0, 4]
        from period in Gen.Frequency((1, Gen.Const(Timeout.InfiniteTimeSpan)), (4, Count.Select(seconds => TimeSpan.FromSeconds(seconds))))
        from texts in Gen.Select(Typed, Typed)
        from errors in Gen.Bool
        select new RecoveryChange(
            (RecoveryParts)parts,
            new RecoverySettings(new RecoveryList(items, period) { Command = texts.Item1, RebootMessage = texts.Item2 }, errors));
}

/// <summary>
/// Tests that swap the console for a writer of their own, run with nothing beside them. The console
/// belongs to the whole process, so a test writing to it while another one listens would put its
/// words into somebody else's assertion.
/// </summary>
[CollectionDefinition(nameof(SharedConsole), DisableParallelization = true)]
public sealed class SharedConsole;
