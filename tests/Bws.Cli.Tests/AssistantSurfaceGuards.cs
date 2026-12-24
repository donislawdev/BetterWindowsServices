using Bws.Cli.Mcp;
using Bws.Core.Assistants;

namespace Bws.Cli.Tests;

/// <summary>
/// What assistants are offered, held against everything the program can do.
///
/// <b>A command or a switch added later turns this red until somebody decides about assistants too</b>: either a tool
/// covers it, or it is written here why none does. Without it the server would fall behind the program one feature at a
/// time, and nothing would say so.
/// </summary>
public sealed class AssistantSurfaceGuards : IDisposable
{
    private readonly PretendComputer _computer = new();

    /// <summary>Which tool does what a command does. A sentence with a space in it is the reason why none does.</summary>
    private static readonly Dictionary<CommandKind, string> Commands = new()
    {
        [CommandKind.List] = "find_services",
        [CommandKind.Show] = "get_service",
        [CommandKind.Check] = "check_services",
        [CommandKind.Stop] = "propose_change",
        [CommandKind.Start] = "propose_change",
        [CommandKind.Restart] = "propose_change",
        [CommandKind.Pause] = "propose_change",
        [CommandKind.Resume] = "propose_change",
        [CommandKind.SetStartType] = "propose_change",
        [CommandKind.SetRecovery] = "propose_change",
        [CommandKind.SetAccount] = "propose_change",
        [CommandKind.Kill] = "propose_change",
        [CommandKind.SnapshotCreate] = "take_snapshot",
        [CommandKind.SnapshotDiff] = "compare_snapshot",
        [CommandKind.History] = "change_history",
        [CommandKind.Tag] = "The tags are the words of the person about their computer. An assistant reads them and does not write them.",
        [CommandKind.Note] = "The notes are the words of the person about their computer. An assistant reads them and does not write them.",
        [CommandKind.Tool] = "A list of what the tools of this server already say about themselves.",
        [CommandKind.Fixes] = "list_quick_fixes",
        [CommandKind.Fix] = "propose_change",
        [CommandKind.MemoryIntegrity] = "check_memory_integrity",
        [CommandKind.Mcp] = "The server itself.",
        [CommandKind.McpAllow] = "Only the person decides how far assistants go.",
        [CommandKind.McpDeny] = "Only the person decides how far assistants go.",
        [CommandKind.McpStatus] = "get_status",
        [CommandKind.McpConfig] = "What a person adds to an app. The app that asks is connected already.",
        [CommandKind.License] = "It says nothing about the computer, and an assistant has nothing to do with it."
    };

    /// <summary>Where a switch went: a tool and its argument, or the reason why it has none.</summary>
    private static readonly Dictionary<string, string> Switches = new(StringComparer.Ordinal)
    {
        ["--query"] = "find_services.query",
        ["--saved"] = "A saved search is the person's shortcut for a query, and an assistant writes the query.",
        ["--expect"] = "check_services.expect",
        ["--live"] = "compare_snapshot.later",
        ["--signatures"] = "find_services.fields",
        ["--memory"] = "find_services.fields",
        ["--required-by"] = "find_services.fields",
        ["--follow-network"] = "Never for an assistant: a path on another computer would send the person's credentials there.",
        ["--json"] = "Every answer is JSON.",
        ["--timing"] = "The server writes how long a call took into its log.",
        ["--dry-run"] = "plan_change.action",
        ["--dependents"] = "propose_change.withDependents",
        ["--timeout"] = "The window carries the change out, and the person says there how long to wait.",
        ["--force"] = "Skips asking politely before ending a process. The person can, an assistant has no reason to.",
        ["--restart"] = "propose_change.restartAfter",
        ["--stop"] = "propose_change.alsoStop",
        ["--reset"] = "propose_change.resetAfter",
        ["--program"] = "propose_change.program",
        ["--message"] = "propose_change.message",
        ["--on-error-stops"] = "propose_change.onErrorStops",
        ["--password-stdin"] = "No password goes through an assistant. The person types it in the window.",
        ["--remove-logon-right"] = "propose_change.removeLogonRight",
        ["--note"] = "take_snapshot.note",
        ["--since"] = "change_history.since",
        ["--full"] = "Long answers come in pages instead of being cut.",
        ["--exit-code"] = "An answer has no exit code. It says the same in words.",
        ["--remove"] = "Goes with tag and note, which an assistant does not write.",
        ["--components"] = "Goes with license."
    };

    /// <summary>
    /// Every tool with its arguments, as an app and its assistant know them. <b>A public contract</b>: the name of a
    /// tool or an argument stands in the settings and the prompts of other people, so one is added and none is renamed.
    /// </summary>
    private const string Contract = """
        get_status() off
        change_history(name: Text, since: Text, offset: Whole, limit: Whole) read
        check_memory_integrity(offset: Whole, limit: Whole) read
        list_quick_fixes() read
        describe_query() read
        find_services(query: Text, fields: Texts, offset: Whole, limit: Whole) read
        get_service(name!: Text) read
        check_services(name: Text, query: Text, expect!: Text, offset: Whole, limit: Whole) read
        list_snapshots() read
        compare_snapshot(earlier!: Text, later: Text, offset: Whole, limit: Whole) read
        take_snapshot(note: Text) change
        plan_change(action!: Text, services!: Texts, withDependents: Flag, startType: Text, alsoStop: Flag, failures: Texts, resetAfter: Text, program: Text, message: Text, onErrorStops: Flag, account: Text, restartAfter: Flag, removeLogonRight: Text) read
        propose_change(action!: Text, services!: Texts, withDependents: Flag, startType: Text, alsoStop: Flag, failures: Texts, resetAfter: Text, program: Text, message: Text, onErrorStops: Flag, account: Text, restartAfter: Flag, removeLogonRight: Text) change
        """;

    public void Dispose() => _computer.Dispose();

    [Fact]
    public void Every_command_has_a_tool_or_a_reason_why_not()
    {
        var kinds = Enum.GetValues<CommandKind>().Where(kind => kind != CommandKind.None).ToArray();

        Assert.True(
            kinds.All(Commands.ContainsKey),
            "Decide what assistants get to do with these, and write it here: " + string.Join(", ", kinds.Where(kind => !Commands.ContainsKey(kind))));
        Assert.All(Commands.Values.Where(IsATool), tool => Assert.Contains(tool, _computer.Host.Needs.Keys));
    }

    [Fact]
    public void Every_switch_has_an_argument_or_a_reason_why_not()
    {
        var options = OptionSurface.Surface.Select(entry => entry.Option).ToArray();

        Assert.Equal([], options.Except(Switches.Keys, StringComparer.Ordinal));
        Assert.Equal([], Switches.Keys.Except(options, StringComparer.Ordinal));

        foreach (var place in Switches.Values.Where(IsATool))
        {
            var (tool, argument) = (place.Split('.')[0], place.Split('.')[1]);
            var takes = _computer.Host.Tools.Single(one => one.Name == tool).Input["properties"]!.AsObject();

            Assert.True(takes.ContainsKey(argument), $"{tool} has no argument {argument}.");
        }
    }

    [Fact]
    public void The_tools_and_their_arguments_are_the_ones_other_people_already_use()
    {
        var offered = AllTools().Select(tool =>
            $"{tool.Name}({string.Join(", ", tool.Fields.Select(field => $"{field.Name}{(field.Required ? "!" : "")}: {field.Kind}"))}) {AssistantReachWords.Of(tool.Needs)}");

        Assert.Equal(Contract.ReplaceLineEndings("\n").Split('\n'), offered);
    }

    /// <summary>
    /// The person types a password in the window and nowhere else. An assistant keeps what it hears, and so does the
    /// company behind it.
    /// </summary>
    [Fact]
    public void No_argument_of_any_tool_is_for_a_password() => Assert.DoesNotContain(
        AllTools().SelectMany(tool => tool.Fields),
        field => new[] { "pass", "secret", "credential", "token", "pin" }.Any(word => field.Name.Contains(word, StringComparison.OrdinalIgnoreCase)));

    /// <summary>Only the tool that opens the window is not read only, besides the one that writes a new file.</summary>
    [Fact]
    public void A_tool_that_only_reads_says_so_to_the_app() => Assert.Equal(
        ["take_snapshot", "propose_change"],
        _computer.Host.Tools.Where(tool => !tool.ReadOnly).Select(tool => tool.Name));

    /// <summary>A missing text comes back as its key, and an assistant would read that as a description.</summary>
    [Fact]
    public void Everything_an_assistant_reads_is_written()
    {
        var listed = string.Join(
            '\n',
            _computer.Host.Tools.Select(tool => tool.Listed().ToJsonString())
                .Concat(_computer.Host.Prompts.Select(prompt => prompt.Listed().ToJsonString()))
                .Append(_computer.Host.Instructions)
                .Concat(Enum.GetValues<AssistantReach>().Select(reach => Texts.Of("cli.mcp.reach." + AssistantReachWords.Of(reach))))
                .Concat(Enum.GetValues<AssistantReach>().Select(reach => Texts.Of("cli.mcp.status." + AssistantReachWords.Of(reach))))
                .Concat(Enum.GetValues<AssistantRisk>().Select(risk => Texts.Of("cli.mcp.risk." + risk, "Spooler")))
                .Concat(Enum.GetValues<FieldKind>().Select(kind => Texts.Of("cli.mcp.argument.kind." + kind, "name")))
                .Concat(AssistantApps.All.Select(app => Texts.Of("cli.mcp.connect." + app.Word))));

        Assert.DoesNotContain("cli.", listed, StringComparison.Ordinal);
        Assert.All(_computer.Host.Tools, tool => Assert.InRange(tool.Description.Length, 40, 600));
    }

    [Fact]
    public void Every_ready_conversation_fills_in_its_blanks_and_names_tools_that_exist()
    {
        foreach (var prompt in _computer.Host.Prompts)
        {
            var blanks = prompt.Blanks.ToDictionary(blank => blank.Name, _ => "Print Spooler", StringComparer.Ordinal);
            var (said, fault) = _computer.Host.Say(prompt, blanks);

            Assert.Null(fault);
            Assert.DoesNotContain("{", said, StringComparison.Ordinal);
            Assert.DoesNotContain("cli.", said, StringComparison.Ordinal);

            foreach (var word in said!.Split(' ', '.', ',').Where(word => word.Contains('_', StringComparison.Ordinal)))
            {
                Assert.Contains(word, _computer.Host.Needs.Keys);
            }

            Assert.NotNull(_computer.Host.Say(prompt, new Dictionary<string, string>(blanks) { ["other"] = "x" }).Fault);
        }
    }

    /// <summary>The proof that the two guards above can turn red: a place that does not exist is not taken for a reason.</summary>
    [Theory]
    [InlineData("find_services", true)]
    [InlineData("find_services.query", true)]
    [InlineData("Goes with license.", false)]
    public void A_reason_is_told_from_a_tool(string place, bool tool) => Assert.Equal(tool, IsATool(place));

    private static bool IsATool(string place) => !place.Contains(' ', StringComparison.Ordinal);

    private IReadOnlyList<AssistantTool> AllTools() =>
    [
        .. ComputerTools.All(_computer.World), .. ServiceTools.All(_computer.World),
        .. SnapshotTools.All(_computer.World), .. ChangeTools.All(_computer.World)
    ];
}
