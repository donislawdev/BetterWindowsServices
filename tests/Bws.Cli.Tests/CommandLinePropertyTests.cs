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
/// Program.cs makes in a comment and nothing held until now: a start type is never missing where
/// the verb needs one, because a refusal has already turned that back.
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
    /// The verbs below are a list in this file, because the command line reads them in a switch that
    /// nothing can enumerate. This keeps the copy honest the only way it can be: a verb added to the
    /// tool and not here would leave a kind of command nobody draws, and that kind turns this red.
    /// </summary>
    [Fact]
    public void The_words_drawn_above_reach_every_kind_of_command()
    {
        // "snapshot" is a noun and reaches nothing alone - the two words after it are what it reaches.
        // "tool" reaches its list alone, and the list of fixes and one fix by the words after it.
        var reached = Verbs
            .Select(verb => CommandLine.Read([verb]).Kind)
            .Concat(new[] { "create", "diff" }.Select(word => CommandLine.Read(["snapshot", word]).Kind))
            .Append(CommandLine.Read(["tool", "fix"]).Kind)
            .Append(CommandLine.Read(["tool", "fix", "printer"]).Kind)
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

    /// <summary>What Program.cs goes on to rely on once nothing has answered or refused.</summary>
    private static bool WholeEnoughToRun(CommandLine read) =>
        read.NothingWrong
        && read.Kind != CommandKind.None
        && (!read.IsWrite || read.ServiceName.Length > 0)
        && ItsOwnWordsAreWhole(read);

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
    /// An expectation, and exactly one of a name and a query - Program.cs reads the expectation as there. A
    /// search saved under a name stands for a query (--saved, since 2026-12-07), as Refusals.Check counts it.
    /// </summary>
    private static bool CheckIsWhole(CommandLine read) =>
        read.Expect is not null && (read.ServiceName.Length > 0) != ((read.Query ?? read.Saved) is not null);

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

    private static readonly string[] Verbs =
        ["list", "show", "check", "stop", "start", "restart", "pause", "resume", "start-type", "recovery", "account", "kill", "history", "tag", "note", "license", "snapshot", "tool"];

    private static readonly Gen<string> Cased = Gen.OneOf(Verbs).SelectMany(verb =>
        Gen.OneOf(verb, verb.ToUpperInvariant(), char.ToUpperInvariant(verb[0]) + verb[1..]));

    private static readonly Gen<string> Value = Gen.Frequency(
        (3, Gen.OneOf([.. Enum.GetValues<StartSetting>().Select(setting => StartTypeWords.Of(setting) ?? "none")])),
        (3, Gen.OneOf("5", "0", "-1", "600", "601", "99999999999", "1.5", "abc", "", " ", "\t")),
        (2, Gen.OneOf("status:running", "!!!", "name:\"x", "\"\"", "name:spool*", "pid:>4")),
        (2, Gen.OneOf("Spooler", "AMD Crash Defender Service", "MSSQL$SQLEXPRESS", "-leading", "a.json", "create", "diff", "restore", "fix", "printer", "prnter")),
        (2, Gen.OneOf("restart:1m", "restart", "nothing", "nothing:5s", "none", "reboot:0", "program:99999999999d", "never", "1d", "yes", "maybe")),
        (2, Gen.OneOf(@".\BwsLabAcct", "LocalService", @"NT AUTHORITY\Local Service", "user@host", @"CONTOSO\gmsa$")));

    private static readonly Gen<string> Switch = Gen.Frequency(
        (8, Gen.OneOf([.. OptionSurface.Surface.Select(entry => entry.Option)])),
        (2, Gen.OneOf("--help", "-h", "--version", "--", "-", "--=", "-json", (char)0x2014 + "json", "--JSON")),
        (2, Gen.OneOf("--query=", "--expect=", "--saved=", "--note=","--timeout=", "--reset=", "--program=", "--on-error-stops=", "--remove-logon-right=")
            .SelectMany(option => Value.Select(value => option + value))),
        (1, Gen.OneOf([.. OptionSurface.Surface.Select(entry => entry.Option)]).Select(option => option[..^1])));

    private static readonly Gen<string> Word = Gen.Frequency(
        (4, Cased),
        (5, Switch),
        (5, Value),
        (1, Gen.String[Gen.Char[' ', '~'], 0, 12]));

    private static readonly Gen<string[]> Lines = Word.Array[0, 8];
}

/// <summary>
/// Tests that swap the console for a writer of their own, run with nothing beside them. The console
/// belongs to the whole process, so a test writing to it while another one listens would put its
/// words into somebody else's assertion.
/// </summary>
[CollectionDefinition(nameof(SharedConsole), DisableParallelization = true)]
public sealed class SharedConsole;
