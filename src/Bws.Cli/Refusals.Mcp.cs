using Bws.Core.Assistants;

namespace Bws.Cli;

/// <summary>What is refused about the word after <c>mcp allow</c> and <c>mcp config</c>.</summary>
internal static partial class Refusals
{
    private static int? AboutTheAssistants(CommandLine options)
    {
        var typed = options.Text.Mcp;

        // Without a name mcp config lists the apps, and mcp allow has nothing to do.
        var refused = (options.Kind, typed) switch
        {
            (CommandKind.McpAllow, null) =>
                Texts.Of("cli.mcp.allow.missing", string.Join(", ", AssistantReachWords.Allowable)),
            (CommandKind.McpAllow, { } word) when !AssistantReachWords.Allowable.Contains(word, StringComparer.OrdinalIgnoreCase) =>
                Texts.Of("cli.mcp.allow.unknown", word, string.Join(", ", AssistantReachWords.Allowable)),
            (CommandKind.McpConfig, { } app) when AssistantApps.Named(app) is null =>
                Texts.Of("cli.mcp.config.unknown", app, string.Join(", ", AssistantApps.All.Select(one => one.Word))),
            _ => null
        };

        if (refused is null)
        {
            return null;
        }

        Console.Error.WriteLine(refused);

        return ExitCode.Usage;
    }
}
