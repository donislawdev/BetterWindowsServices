using Bws.Core.Planning;
using CsCheck;

namespace Bws.Cli.Tests;

/// <summary>
/// The line a plan hands somebody to paste, typed back into this tool, is the same ask - for any
/// name the service manager lets an entry have.
///
/// EquivalentCommandBridgeGuards asks this of eight names somebody thought of (stability report
/// W-12). A name is chosen by whoever wrote the installer, and the manager refuses only two
/// characters in it - the slash and the backslash - so the names worth asking about are exactly
/// the ones nobody thinks of.
///
/// <b>The ask is compared by rendering it again.</b> The words are read by the reader that reads a
/// real command line, turned into an ask by the command that builds the plan, and written out once more:
/// the same line means every switch and the value survived as well as the name. And the line has to
/// pass every refusal this tool makes before it opens the manager, because a line refused on paste is
/// the failure this exists to catch.
/// </summary>
public sealed class EquivalentCommandPropertyTests
{
    [Fact]
    [Trait("search", "weekly")]
    public void Any_name_typed_the_way_the_plan_writes_it_reaches_this_tool_through_PowerShell_as_the_same_ask()
    {
        Asks.Searched(
            asked => !EquivalentCommand.Renders(asked.Action) || SameAsk(asked, new PowerShellWords().Of(Line(asked))),
            new(20_000) { Print = Said });
    }

    [Fact]
    [Trait("search", "weekly")]
    public void Any_name_the_plan_writes_for_cmd_too_reaches_this_tool_through_the_Windows_parser_as_the_same_ask()
    {
        Asks.Searched(
            asked => !EquivalentCommand.Renders(asked.Action)
                || EquivalentCommand.Typed(asked.Action.ServiceName).StartsWith('\'')
                || SameAsk(asked, WindowsArguments.Of(Line(asked))),
            new(20_000) { Print = Said });
    }

    /// <summary>
    /// A refusal that ends on an example has to end on one that works, whatever the entry is called. Until 2026-12-29
    /// the name stood in the middle of the sentence, so for a name with a dash in front the example was refused too.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void Any_example_a_refusal_ends_on_is_a_line_this_tool_takes_about_the_same_name()
    {
        Gen.Select(Gen.OneOf([.. Examples.Keys]), Names).Searched(
            asked => Taken(asked.Item2, Examples.For(asked.Item1, asked.Item2)),
            new(20_000) { Print = asked => $"{asked.Item1}: <{Examples.For(asked.Item1, asked.Item2)}>" });
    }

    /// <summary>The shape these examples had, refused for a name that begins with a dash - so the property above can fail.</summary>
    [Fact]
    public void An_example_with_such_a_name_in_the_middle_is_seen_as_refused()
    {
        Assert.False(Taken("-odd", "bws start-type -odd manual --dry-run"));
        Assert.True(Taken("odd", "bws start-type odd manual --dry-run"));
        Assert.Equal("bws start-type --stop --timeout 90 --dry-run -- -odd disabled", Examples.For("cli.timeoutNeedsStop", "-odd"));
        Assert.Equal("bws start-type odd disabled --stop --timeout 90 --dry-run", Examples.For("cli.timeoutNeedsStop", "odd"));
    }

    private static bool Taken(string name, string example)
    {
        var words = new PowerShellWords().Of(example);
        var read = CommandLine.Read([.. words.Skip(1)]);

        return words[0] == "bws" && read.ServiceName == name && read.NothingWrong && Refusals.Answer(read) is null;
    }

    /// <summary>
    /// Characters the manager allows in a name, weighted towards the ones a name is usually made
    /// of. Printable only, because each name is a key under Services and a key name is printable.
    /// </summary>
    private static readonly Gen<char> NameCharacter = Gen.Frequency(
        (12, Gen.OneOf([.. "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789._-"])),
        (3, Gen.Const(' ')),
        (3, Gen.OneOf([.. "$`%\"'&|<>^!()[]{}@#;,=+~?*"])),
        (2, Gen.OneOf((char)0x2018, (char)0x2019, (char)0x201A, (char)0x201B, (char)0x201C, (char)0x201D, (char)0x201E)),
        (2, Gen.OneOf((char)0x0105, (char)0x00DF, (char)0x03A9, (char)0x4E2D, (char)0x00E9, (char)0x00A0, (char)0x2013)));

    private static readonly Gen<string> Names = Gen.Frequency(
        (10, Gen.String[NameCharacter, 1, 24]),
        (2, Gen.String[NameCharacter, 0, 12].Select(name => "-" + name)),
        (1, Gen.String[NameCharacter, 200, 256]));

    /// <summary>
    /// Every ask the plan can be asked to render, with two rules taken from the product rather than
    /// left to chance - each one an ask this tool refuses everywhere, so nobody can make it, and the
    /// first two runs of this property drew one each and saw it refused, which is the refusal working.
    ///
    /// Stopping as well rides only on a start type of disabled: the command line refuses --stop on any
    /// other type (Refusals, cli.stopNeedsDisabled) and the window offers it on disabled alone
    /// (PlanDoors.cs). And an ending forced straight away never takes the dependants with it: the
    /// command line refuses --force beside --dependents (Refusals.AboutTheForcing), the core refuses the
    /// same shape (ForcedStop), and the window never asks for the forcing at all.
    /// </summary>
    private static readonly Gen<(ServiceAction Action, int Seconds)> Asks =
        from kind in Gen.OneOf(Enum.GetValues<ActionKind>())
        from name in Names
        from dependents in Gen.Bool
        from to in Gen.OneOf(Enum.GetValues<StartSetting>())
        from immediate in Gen.Bool
        from alsoStop in Gen.Bool
        from seconds in Gen.Int[1, int.MaxValue]
        select (new ServiceAction(
            kind,
            name,
            dependents && !(immediate && kind is ActionKind.ForceStop or ActionKind.ForceRestart),
            kind == ActionKind.SetStartType ? to : null,
            immediate,
            alsoStop && kind == ActionKind.SetStartType && to == StartSetting.Disabled), seconds);

    private static string Line((ServiceAction Action, int Seconds) asked) =>
        EquivalentCommand.For(asked.Action, TimeSpan.FromSeconds(asked.Seconds));

    /// <summary>What the reader has to come away with: the seconds drawn, and the usual minute on the one ask here that waits for nothing.</summary>
    private static TimeSpan Waited((ServiceAction Action, int Seconds) asked) =>
        asked.Action is { Kind: ActionKind.SetStartType, AlsoStop: false } ? StepCeiling.Default : TimeSpan.FromSeconds(asked.Seconds);

    private static bool SameAsk((ServiceAction Action, int Seconds) asked, IReadOnlyList<string> words)
    {
        var line = Line(asked);
        var read = CommandLine.Read([.. words.Skip(1)]);

        return words.Count > 0
            && words[0] == "bws"
            && read.ServiceName == asked.Action.ServiceName
            && read.Timeout == Waited(asked)
            && read.NothingWrong
            && Refusals.Answer(read) is null
            && EquivalentCommand.For(PlanCommand.Asked(read), read.Timeout) == line;
    }

    private static string Said((ServiceAction Action, int Seconds) asked) =>
        $"{asked.Action} and {asked.Seconds} s rendered <{(EquivalentCommand.Renders(asked.Action) ? Line(asked) : "nothing")}> - name in code points: "
        + string.Join(' ', asked.Action.ServiceName.Select(character => ((int)character).ToString("X4", System.Globalization.CultureInfo.InvariantCulture)));
}
