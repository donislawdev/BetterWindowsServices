using System.Text.Json;
using Bws.Core.Assistants;
using Bws.Core.Planning;

namespace Bws.Cli.Mcp;

/// <summary>A change as an assistant asks for it: the arguments, which action each goes with, and what they add up to.</summary>
internal static class ChangeAsk
{
    internal const string Action = "action";
    internal const string Services = "services";
    private const string Dependents = "withDependents";
    private const string StartType = "startType";
    private const string AlsoStop = "alsoStop";
    private const string Failures = "failures";
    private const string ResetAfter = "resetAfter";
    private const string Program = "program";
    private const string Message = "message";
    private const string OnErrorStops = "onErrorStops";
    private const string Account = "account";
    private const string RestartAfter = "restartAfter";
    private const string RemoveLogonRight = "removeLogonRight";

    /// <summary>Which actions each argument goes with. An argument that is not here goes with every one.</summary>
    private static readonly Dictionary<string, ActionKind[]> GoesWith = new(StringComparer.Ordinal)
    {
        [Dependents] = [ActionKind.Stop, ActionKind.Restart, ActionKind.ForceStop, ActionKind.ForceRestart, ActionKind.SetAccount],
        [StartType] = [ActionKind.SetStartType],
        [AlsoStop] = [ActionKind.SetStartType],
        [Failures] = [ActionKind.SetRecovery],
        [ResetAfter] = [ActionKind.SetRecovery],
        [Program] = [ActionKind.SetRecovery],
        [Message] = [ActionKind.SetRecovery],
        [OnErrorStops] = [ActionKind.SetRecovery],
        [Account] = [ActionKind.SetAccount],
        [RestartAfter] = [ActionKind.SetAccount],
        [RemoveLogonRight] = [ActionKind.SetAccount]
    };

    internal static IReadOnlyList<AssistantField> Fields { get; } =
    [
        new AssistantField(Action, FieldKind.Text, Required: true) { Choices = [.. Enum.GetValues<ActionKind>().Select(Word)] },
        new AssistantField(Services, FieldKind.Texts, Required: true)
        {
            Range = (1, AssistantProposal.MostServices), Longest = AssistantProposal.LongestName, Names = true, Approved = true
        },
        new AssistantField(Dependents, FieldKind.Flag),
        new AssistantField(StartType, FieldKind.Text) { Choices = StartTypeWords.All },
        new AssistantField(AlsoStop, FieldKind.Flag),
        new AssistantField(Failures, FieldKind.Texts) { Range = (1, 10) },
        new AssistantField(ResetAfter, FieldKind.Text),
        new AssistantField(Program, FieldKind.Text) { Approved = true },
        new AssistantField(Message, FieldKind.Text) { Approved = true },
        new AssistantField(OnErrorStops, FieldKind.Flag),
        new AssistantField(Account, FieldKind.Text) { Longest = AssistantProposal.LongestName, Names = true, Approved = true },
        new AssistantField(RestartAfter, FieldKind.Flag),
        new AssistantField(RemoveLogonRight, FieldKind.Text) { Longest = AssistantProposal.LongestName, Names = true, Approved = true }
    ];

    /// <summary>An action as these tools spell it. Made from its name, so a new one is offered the day it exists.</summary>
    internal static string Word(ActionKind kind) => JsonNamingPolicy.CamelCase.ConvertName(kind.ToString());

    /// <summary>What was asked, put together from the arguments.</summary>
    internal static BulkAction Read(AssistantArguments given)
    {
        var word = given.Text(Action)!;
        var kind = Enum.GetValues<ActionKind>().Single(one => Word(one) == word);

        foreach (var name in given.Names)
        {
            if (GoesWith.TryGetValue(name, out var kinds) && !kinds.Contains(kind))
            {
                throw new ToolRefusedException(Texts.Of(
                    "cli.mcp.argument.otherAction", name, word, string.Join(", ", kinds.Select(Word))));
            }
        }

        StartSetting? to = kind != ActionKind.SetStartType ? null
            : StartTypeWords.Read(given.Text(StartType) ?? throw Missing(StartType))!.Value;

        if (given.Flag(AlsoStop) && to != StartSetting.Disabled)
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.change.alsoStopNeedsDisabled"));
        }

        if (kind == ActionKind.SetAccount && given.Flag(Dependents) && !given.Flag(RestartAfter))
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.change.dependentsNeedRestart"));
        }

        IReadOnlyList<string> services = [.. given.List(Services).Distinct(StringComparer.OrdinalIgnoreCase)];

        if (services.Count > 1 && AssistantProposal.TakesOne(kind))
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.change.onlyOne", word));
        }

        return new BulkAction(
            kind,
            services,
            given.Flag(Dependents),
            to,
            given.Flag(AlsoStop),
            kind == ActionKind.SetRecovery ? Recovery(given) : null,
            kind == ActionKind.SetAccount
                ? new AccountChange(given.Text(Account) ?? throw Missing(Account), given.Flag(RestartAfter), given.Text(RemoveLogonRight))
                : null);
    }

    private static ToolRefusedException Missing(string name) => new(Texts.Of("cli.mcp.argument.missing", name));

    /// <summary>
    /// The recovery that was asked for, read by the same words as <c>bws recovery</c>. The mistakes that command words
    /// around its switches get a sentence of their own here, because an assistant has no switches.
    /// </summary>
    private static RecoveryChange Recovery(AssistantArguments given)
    {
        if (given.Text(Program) is { } program && AssistantVeil.Marks(program))
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.change.programHome"));
        }

        var (change, mistake, word) = RecoveryAsks.Read(new RecoveryAsk(
            given.List(Failures),
            given.Text(ResetAfter),
            given.Text(Program),
            given.Text(Message),
            given.Has(OnErrorStops) ? given.Flag(OnErrorStops) ? RecoveryCommandWords.Yes : RecoveryCommandWords.No : null));

        var typed = McpText.Short(word ?? string.Empty, 120);

        return change ?? throw new ToolRefusedException(mistake switch
        {
            "cli.recovery.nothing" => Texts.Of("cli.mcp.change.recoveryNothing"),
            "cli.recovery.badReset" => Texts.Of("cli.mcp.change.recoveryReset", typed),
            "cli.recovery.noneWithReset" => Texts.Of("cli.mcp.change.recoveryNoneWithReset"),
            _ => Texts.Of(mistake!, typed)
        });
    }
}
