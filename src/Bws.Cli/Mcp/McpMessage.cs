using System.Text.Json;
using System.Text.Json.Nodes;
using Bws.Core;

namespace Bws.Cli.Mcp;

/// <summary>What one line from an assistant app is.</summary>
internal enum McpKind
{
    /// <summary>It carries an id and expects an answer.</summary>
    Request,

    /// <summary>It carries none and must not be answered.</summary>
    Notification,

    /// <summary>An answer to a question. This server asks none, so it is only noted.</summary>
    Response
}

/// <summary>
/// One message, read strictly. What is not a message of this protocol comes back as an <see cref="McpFault"/>, and the
/// id travels with it whenever it could be read, so the app learns which of its requests was the bad one.
/// </summary>
/// <param name="Kind">What it is.</param>
/// <param name="Id">
/// The id exactly as it was written, quotes and all, or null. Kept as text so that a whole number is never rounded on
/// its way back, and so that <c>1</c> and <c>"1"</c> stay two different requests.
/// </param>
/// <param name="Method">What it asks for.</param>
/// <param name="Params">What it asks it with. Empty where the message carried none.</param>
internal sealed record McpMessage(McpKind Kind, string? Id, string Method, JsonObject Params)
{
    /// <summary>The longest whole number an id may be. Longer than any counter, and short enough to echo.</summary>
    private const int LongestNumber = 20;

    /// <summary>The longest text an id may be. Nobody numbers requests in kilobytes, and this one is written into every answer.</summary>
    private const int LongestTextId = 256;

    /// <summary>Reads one line.</summary>
    internal static (McpMessage? Message, McpFault? Fault, string? Id) Read(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var (tree, unreadable) = StrictJson.Read(line);

        if (unreadable is not null)
        {
            return (null, new McpFault(McpCodes.Parse, Texts.Of("cli.mcp.fault.notJson", unreadable)), null);
        }

        // A list of messages was part of an older protocol and is not part of any version spoken here.
        if (tree is not JsonObject envelope)
        {
            return (null, new McpFault(McpCodes.InvalidRequest, Texts.Of("cli.mcp.fault.notAnObject")), null);
        }

        var id = IdOf(envelope["id"]);

        return Opened(envelope, id) is var (message, fault) && fault is not null ? (null, fault, id) : (message, null, id);
    }

    private static (McpMessage? Message, McpFault? Fault) Opened(JsonObject envelope, string? id)
    {
        if (TextOf(envelope["jsonrpc"]) != "2.0")
        {
            return (null, new McpFault(McpCodes.InvalidRequest, Texts.Of("cli.mcp.fault.version")));
        }

        if (!envelope.ContainsKey("method"))
        {
            return id is not null && (envelope.ContainsKey("result") || envelope.ContainsKey("error"))
                ? (new McpMessage(McpKind.Response, id, string.Empty, []), null)
                : (null, new McpFault(McpCodes.InvalidRequest, Texts.Of("cli.mcp.fault.noMethod")));
        }

        if (TextOf(envelope["method"]) is not { } method)
        {
            return (null, new McpFault(McpCodes.InvalidRequest, Texts.Of("cli.mcp.fault.methodNotText")));
        }

        // An id that is there and cannot be used is refused, never read as a notification: an app that sent one is
        // waiting for an answer.
        if (envelope.ContainsKey("id") && id is null)
        {
            return (null, new McpFault(McpCodes.InvalidRequest, Texts.Of("cli.mcp.fault.badId")));
        }

        if (envelope["params"] is not (null or JsonObject))
        {
            return (null, new McpFault(McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.paramsNotObject")));
        }

        return (new McpMessage(id is null ? McpKind.Notification : McpKind.Request, id, method, Taken(envelope)), null);
    }

    /// <summary>The parameters on their own, taken out of the envelope so that nothing keeps the whole line alive.</summary>
    private static JsonObject Taken(JsonObject envelope)
    {
        var held = envelope["params"] as JsonObject ?? [];
        envelope.Remove("params");

        return held;
    }

    /// <summary>
    /// A text value, or null for anything else. Asked of the value itself: a date somebody put into an answer says it is
    /// a text too, because it is written as one, and cannot be taken out as one.
    /// </summary>
    internal static string? TextOf(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    /// <summary>An id as it was written: a text of a sane length or a whole number. Null for everything else, <c>null</c> included.</summary>
    internal static string? IdOf(JsonNode? node)
    {
        if (node is not JsonValue value)
        {
            return null;
        }

        var written = value.ToJsonString();

        return value.GetValueKind() switch
        {
            JsonValueKind.String => written.Length <= LongestTextId ? written : null,
            JsonValueKind.Number => written.Length <= LongestNumber && !written.AsSpan().ContainsAny('.', 'e', 'E') ? written : null,
            _ => null
        };
    }
}

/// <summary>A refusal of the protocol itself. A tool that could not do its work is not one - <see cref="ToolAnswer"/>.</summary>
/// <param name="Code">One of <see cref="McpCodes"/>.</param>
/// <param name="Message">What is wrong, for whoever writes or debugs the app.</param>
/// <param name="Data">What the protocol puts beside it. Null for nearly every fault.</param>
internal sealed record McpFault(int Code, string Message, JsonObject? Data = null);

/// <summary>
/// The codes this server answers with. The first five are JSON-RPC's own. The sixth is the protocol's
/// (basic/index of the 2026-07-28 specification), and the last one is ours: the specification asks for codes of
/// one's own to lie outside the range JSON-RPC keeps, -32768 to -32000.
/// </summary>
internal static class McpCodes
{
    internal const int Parse = -32700;
    internal const int InvalidRequest = -32600;
    internal const int UnknownMethod = -32601;
    internal const int InvalidParams = -32602;
    internal const int Internal = -32603;
    internal const int UnsupportedVersion = -32022;
    internal const int Busy = -31001;
}
