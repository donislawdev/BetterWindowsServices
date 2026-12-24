using System.Text.Json.Nodes;

namespace Bws.Cli.Mcp;

/// <summary>The answers that need no work: who this server is, what it offers, and its ready conversations.</summary>
internal sealed class McpDesk(IMcpHost host)
{
    /// <summary>This server's own name, as every answer of the newest version carries it.</summary>
    internal static JsonObject Self() => new()
    {
        ["name"] = "better-windows-services",
        ["title"] = "Better Windows Services",
        ["version"] = Release.Number
    };

    /// <summary>
    /// The answer to a request that needs no work, and whether the app may keep it.
    ///
    /// <b>None of it depends on what the person allows.</b> All of it is text of the program and nothing of this
    /// computer, and an app refused this early gives up without a word: the sibling project measured Claude Code
    /// 2.1.354 showing "failed" and nothing else (2026-12-22), so nobody learned what to turn on. The tools say it.
    /// </summary>
    internal (JsonObject? Result, bool Keeps, McpFault? Fault) Answer(McpMessage message, string version)
    {
        switch (message.Method)
        {
            case "initialize":
                return (Introduced(new JsonObject { ["protocolVersion"] = version, ["serverInfo"] = Self() }), false, null);

            case "server/discover":
                return (Introduced(new JsonObject { ["supportedVersions"] = McpProtocol.List(McpProtocol.Supported) }), true, null);

            case "tools/list" or "prompts/list" when message.Params["cursor"] is not null:
                return (null, false, new McpFault(McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.cursor")));

            case "tools/list":
                return (new JsonObject { ["tools"] = new JsonArray([.. host.Tools.Select(tool => tool.Listed())]) }, true, null);

            case "prompts/list":
                return (new JsonObject { ["prompts"] = new JsonArray([.. host.Prompts.Select(prompt => prompt.Listed())]) }, true, null);

            case "prompts/get":
                var (said, fault) = Said(message.Params);

                return (said, false, fault);

            default:
                return (null, false, new McpFault(
                    McpCodes.UnknownMethod, Texts.Of("cli.mcp.fault.unknownMethod", McpText.Short(message.Method, 60))));
        }
    }

    private JsonObject Introduced(JsonObject result)
    {
        result["capabilities"] = new JsonObject
        {
            ["tools"] = new JsonObject { ["listChanged"] = false },
            ["prompts"] = new JsonObject { ["listChanged"] = false }
        };
        result["instructions"] = host.Instructions;

        return result;
    }

    private (JsonObject? Result, McpFault? Fault) Said(JsonObject parameters)
    {
        var name = McpMessage.TextOf(parameters["name"]) ?? string.Empty;

        if (host.Prompts.FirstOrDefault(one => one.Name == name) is not { } prompt)
        {
            return (null, new McpFault(McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.unknownPrompt", McpText.Short(name, 60))));
        }

        var blanks = new Dictionary<string, string>(StringComparer.Ordinal);

        if (parameters["arguments"] is { } given)
        {
            if (given is not JsonObject filled || filled.Any(one => McpMessage.TextOf(one.Value) is null))
            {
                return (null, new McpFault(McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.promptArguments")));
            }

            foreach (var (blank, text) in filled)
            {
                blanks[blank] = text!.GetValue<string>();
            }
        }

        var (said, fault) = host.Say(prompt, blanks);

        return said is null
            ? (null, new McpFault(McpCodes.InvalidParams, fault ?? string.Empty))
            : (new JsonObject
            {
                ["description"] = prompt.Description,
                ["messages"] = new JsonArray(new JsonObject
                {
                    ["role"] = "user",
                    ["content"] = new JsonObject { ["type"] = "text", ["text"] = said }
                })
            }, null);
    }
}
