using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bws.Core.Planning;

namespace Bws.Core.Assistants;

/// <summary>An app with an assistant in it that can start this program.</summary>
/// <param name="Word">How it is typed after <c>bws mcp config</c>.</param>
/// <param name="Name">What its maker calls it, the same in every language. Empty for any other app.</param>
public sealed record AssistantApp(string Word, string Name);

/// <summary>
/// What a person adds to an app so that it starts <c>bws mcp</c>. The app does that itself, from its own settings and
/// from whatever folder it likes, so the path is always a whole one.
///
/// The shapes and places were read from the documentation of each app on 2026-12-07, in the sibling project that
/// offers the same thing.
/// </summary>
public static class AssistantApps
{
    /// <summary>The name of the server in the settings of every app, so that a person finds it in any of them.</summary>
    public const string ServerName = "better-windows-services";

    /// <summary>The one word that starts the server.</summary>
    private const string Verb = "mcp";

    public static AssistantApp ClaudeDesktop { get; } = new("claude-desktop", "Claude Desktop");

    public static AssistantApp ClaudeCode { get; } = new("claude-code", "Claude Code");

    public static AssistantApp VsCode { get; } = new("vs-code", "VS Code");

    public static AssistantApp Codex { get; } = new("codex", "Codex / ChatGPT");

    public static AssistantApp GeminiCli { get; } = new("gemini-cli", "Gemini CLI");

    public static AssistantApp Other { get; } = new("other", string.Empty);

    public static IReadOnlyList<AssistantApp> All { get; } = [ClaudeDesktop, ClaudeCode, VsCode, Codex, GeminiCli, Other];

    public static AssistantApp? Named(string word) =>
        All.FirstOrDefault(app => string.Equals(app.Word, word, StringComparison.OrdinalIgnoreCase));

    /// <summary>What to paste.</summary>
    /// <param name="app">Into which app.</param>
    /// <param name="program">The whole path of <c>bws.exe</c>.</param>
    public static string Snippet(AssistantApp app, string program)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentException.ThrowIfNullOrEmpty(program);

        if (app == ClaudeCode)
        {
            // The two dashes in quotes: PowerShell takes bare ones as its own on the way into a script, and claude is
            // one when it was installed with npm. In quotes they are a plain word to PowerShell and cmd alike.
            return $"claude mcp add --transport stdio --scope user {ServerName} \"--\" {EquivalentCommand.Typed(program)} {Verb}";
        }

        if (app == Codex)
        {
            return string.Join(
                Environment.NewLine,
                $"[mcp_servers.{ServerName}]",
                $"command = {Quoted(program)}",
                $"args = [{Quoted(Verb)}]");
        }

        if (app == Other)
        {
            return string.Join(Environment.NewLine, $"command: {program}", $"args: {Verb}");
        }

        var entry = new JsonObject { ["command"] = program, ["args"] = new JsonArray(Verb) };

        if (app == VsCode)
        {
            // For mcp-config.json in the folder .copilot, which has "mcpServers" at its top. The "servers" many examples
            // show belongs to .vscode/mcp.json, and the documentation of VS Code says not to put anything new there
            // (its MCP configuration reference, read 2026-12-24).
            entry.Insert(0, "type", "stdio");
            entry["tools"] = new JsonArray("*");
        }

        return new JsonObject { ["mcpServers"] = new JsonObject { [ServerName] = entry } }.ToJsonString(Indented);
    }

    /// <summary>A text in quotes as TOML writes one. A JSON text is the same thing, apart from one character no path holds.</summary>
    private static string Quoted(string text) => JsonValue.Create(text).ToJsonString(Indented);

    /// <summary>Letters of every language stay letters: a person reads this and compares it with the path on the screen.</summary>
    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}
