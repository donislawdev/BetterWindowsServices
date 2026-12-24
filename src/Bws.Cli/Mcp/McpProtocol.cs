using System.Text.Json.Nodes;
using Bws.Core;

namespace Bws.Cli.Mcp;

/// <summary>
/// The Model Context Protocol as far as this server speaks it, written here rather than taken from a package.
///
/// <b>Why no package.</b> The official C# one brings Microsoft.Extensions.AI.Abstractions and logging with it, checked
/// 2026-12-24 at version 2.5.0, for a protocol that is one JSON object a line and seven methods. <c>ADR-15</c> asks a
/// dependency to earn its place in a program people run as administrator, and this one does not.
///
/// <b>Two eras on one connection.</b> Since 2026-07-28 every request says by itself which version it speaks, and there
/// is no opening handshake. The versions before it open with <c>initialize</c>. Apps of both kinds are in use, and the
/// specification describes how one server answers both (basic/versioning): a request that carries its version is
/// answered in it, and a connection that opened with <c>initialize</c> keeps the version agreed there.
/// </summary>
internal static class McpProtocol
{
    /// <summary>The versions where every request carries its own.</summary>
    internal static IReadOnlyList<string> Modern { get; } = ["2026-07-28"];

    /// <summary>The versions agreed once, by <c>initialize</c>. The first one is offered to an app that asks for another.</summary>
    internal static IReadOnlyList<string> Legacy { get; } = ["2025-11-25", "2025-06-18"];

    internal static IReadOnlyList<string> Supported { get; } = [.. Modern, .. Legacy];

    /// <summary>The one version whose errors carry an id of null where the request had none that could be read.</summary>
    private const string NullIdVersion = "2025-06-18";

    internal const string MetaVersion = "io.modelcontextprotocol/protocolVersion";
    internal const string MetaCapabilities = "io.modelcontextprotocol/clientCapabilities";
    internal const string MetaClient = "io.modelcontextprotocol/clientInfo";
    private const string MetaServer = "io.modelcontextprotocol/serverInfo";

    /// <summary>
    /// How long an app may keep the lists. They are part of the program, so they change only when it is replaced, and an
    /// app starts it again for that.
    /// </summary>
    private const int KeepMilliseconds = 5 * 60 * 1000;

    /// <summary>Whether a request says which version it speaks.</summary>
    internal static bool SaysItsVersion(JsonObject parameters) =>
        parameters["_meta"] is JsonObject meta && meta[MetaVersion] is not null;

    /// <summary>The version of a request that carries its own, or why it cannot be answered.</summary>
    internal static (string? Version, McpFault? Fault) Stated(JsonObject parameters)
    {
        if (parameters["_meta"] is not JsonObject meta)
        {
            return (null, new McpFault(
                McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.noMeta", MetaVersion, MetaCapabilities)));
        }

        if (McpMessage.TextOf(meta[MetaVersion]) is not { } version)
        {
            return (null, new McpFault(McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.metaVersion", MetaVersion)));
        }

        if (!Modern.Contains(version, StringComparer.Ordinal))
        {
            return (null, new McpFault(
                McpCodes.UnsupportedVersion,
                Texts.Of("cli.mcp.fault.unsupportedVersion"),
                new JsonObject { ["supported"] = List(Supported), ["requested"] = McpText.Short(version, 64) }));
        }

        return meta[MetaCapabilities] is JsonObject
            ? (version, null)
            : (null, new McpFault(McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.metaCapabilities", MetaCapabilities)));
    }

    /// <summary>The version an <c>initialize</c> settles on: the one asked for, or the newest this server has.</summary>
    internal static (string? Version, McpFault? Fault) Agreed(JsonObject parameters) =>
        McpMessage.TextOf(parameters["protocolVersion"]) is not { } asked
            ? (null, new McpFault(McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.initializeVersion")))
            : (Legacy.Contains(asked, StringComparer.Ordinal) ? asked : Legacy[0], null);

    /// <summary>What the 2026-07-28 version asks of every result, added to one. A result of an older version is left as it is.</summary>
    /// <param name="result">The result.</param>
    /// <param name="version">The version it is written in.</param>
    /// <param name="server">This server's name and version.</param>
    /// <param name="keeps">Whether the app may keep it for a while instead of asking again.</param>
    internal static JsonObject Complete(JsonObject result, string version, JsonObject server, bool keeps)
    {
        if (!Modern.Contains(version, StringComparer.Ordinal))
        {
            return result;
        }

        result["resultType"] = "complete";

        if (keeps)
        {
            result["ttlMs"] = KeepMilliseconds;
            result["cacheScope"] = "private";
        }

        result["_meta"] = new JsonObject { [MetaServer] = server };

        return result;
    }

    /// <summary>The answer to a request, as one line.</summary>
    internal static string Answer(string id, JsonObject result) => Line(id, "result", result);

    /// <summary>A refusal, as one line.</summary>
    /// <param name="id">The id of the request. Null when it could not be read.</param>
    /// <param name="fault">What was wrong.</param>
    /// <param name="version">The version agreed by <c>initialize</c>, or null.</param>
    internal static string Refusal(string? id, McpFault fault, string? version)
    {
        var error = new JsonObject { ["code"] = fault.Code, ["message"] = fault.Message };

        if (fault.Data is { } data)
        {
            error["data"] = data;
        }

        return Line(id ?? (version == NullIdVersion ? "null" : null), "error", error);
    }

    /// <summary>
    /// Puts the id back exactly as it was written, around a body written as JSON. The id was read by
    /// <see cref="McpMessage.IdOf"/>, so it is a JSON text or a whole number and nothing else.
    /// </summary>
    private static string Line(string? id, string member, JsonObject body)
    {
        var envelope = new JsonObject { ["jsonrpc"] = "2.0" };

        if (id is not null)
        {
            envelope["id"] = JsonNode.Parse(id);
        }

        envelope[member] = body;

        return AsciiJson.OneLine(envelope);
    }

    internal static JsonArray List(IEnumerable<string> texts) => [.. texts.Select(text => JsonValue.Create(text))];
}

/// <summary>Text from the other side, made fit for a log line or a message.</summary>
internal static class McpText
{
    /// <summary>At most <paramref name="longest"/> characters, with nothing in them a terminal would act on.</summary>
    internal static string Short(string text, int longest)
    {
        ArgumentNullException.ThrowIfNull(text);

        var shown = Printable.Of(text);

        if (shown.Length <= longest)
        {
            return shown;
        }

        // Never between the two halves of one character.
        var cut = char.IsHighSurrogate(shown[longest - 1]) ? longest - 1 : longest;

        return shown[..cut] + "...";
    }
}
