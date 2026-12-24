using System.Text.Json.Nodes;
using Bws.Core.Assistants;

namespace Bws.Core.Tests;

/// <summary>What a person pastes into an app. The app reads it with a real reader of its format, so a test does too where there is one.</summary>
public sealed class AssistantAppsTests
{
    /// <summary>A folder with a letter outside ASCII in its name, written by its number like everywhere in this code.</summary>
    private static readonly string Folder = "Us" + (char)0x0142 + "ugi & co";

    private static readonly string Program = @"C:\Program Files\" + Folder + @"\bws.exe";

    [Theory]
    [InlineData("claude-desktop")]
    [InlineData("vs-code")]
    [InlineData("gemini-cli")]
    public void The_settings_written_as_json_start_the_server(string word)
    {
        var text = AssistantApps.Snippet(AssistantApps.Named(word)!, Program);
        var server = JsonNode.Parse(text)!["mcpServers"]![AssistantApps.ServerName]!;

        Assert.Equal(Program, (string?)server["command"]);
        Assert.Equal("""["mcp"]""", server["args"]!.ToJsonString());

        // A person compares it with the path they see, so the letters stay letters.
        Assert.Contains(Folder, text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_settings_of_the_others_are_in_their_own_form()
    {
        Assert.Equal(
            $"""
            [mcp_servers.better-windows-services]
            command = "C:\\Program Files\\{Folder}\\bws.exe"
            args = ["mcp"]
            """,
            AssistantApps.Snippet(AssistantApps.Codex, Program),
            ignoreLineEndingDifferences: true);

        Assert.Equal(
            """claude mcp add --transport stdio --scope user better-windows-services "--" "C:\Program Files\bws.exe" mcp""",
            AssistantApps.Snippet(AssistantApps.ClaudeCode, @"C:\Program Files\bws.exe"));

        Assert.Equal(
            """
            command: C:\bws.exe
            args: mcp
            """,
            AssistantApps.Snippet(AssistantApps.Other, @"C:\bws.exe"),
            ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void Every_app_is_found_by_its_word_and_nothing_else_is()
    {
        Assert.All(AssistantApps.All, app => Assert.Same(app, AssistantApps.Named(app.Word.ToUpperInvariant())));
        Assert.Null(AssistantApps.Named("notepad"));
        Assert.Equal(AssistantApps.All.Count, AssistantApps.All.Select(app => app.Word).Distinct(StringComparer.Ordinal).Count());
    }
}
