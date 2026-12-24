using Bws.Core;
using Bws.Core.Assistants;

namespace Bws.Cli.Mcp;

/// <summary>
/// <c>bws mcp</c> and the four words after it: the server an app with an assistant starts, and the commands with which
/// a person says how far assistants may go, looks at it, and connects an app.
/// </summary>
internal static class McpCommand
{
    /// <summary>How many answers may wait for the app to read them before the connection is given up.</summary>
    private const int Waiting = 256;

    /// <summary>The code to end on, or null when the command is another one.</summary>
    internal static int? Answer(CommandLine options)
    {
        switch (options.Kind)
        {
            case CommandKind.Mcp when !Console.IsInputRedirected:
                // Started by hand in a terminal. Nobody types this protocol, and a cursor that waits for it says nothing.
                Output.Data(Texts.Of("cli.mcp.byHand"));
                break;

            case CommandKind.Mcp:
                Serve();
                break;

            case CommandKind.McpAllow:
                return Allow(PreferencesDocument.InTheProfile(), AssistantReachWords.Named(options.Text.Mcp!)!.Value);

            case CommandKind.McpDeny:
                return Allow(PreferencesDocument.InTheProfile(), AssistantReach.Off);

            case CommandKind.McpStatus:
                Output.Data(Status(AssistantAccess.Read(PreferencesDocument.InTheProfile())));
                break;

            case CommandKind.McpConfig:
                Output.Data(options.Text.Mcp is { } app ? Connection(AssistantApps.Named(app)!, Environment.ProcessPath!) : Apps());
                break;

            default:
                return null;
        }

        return ExitCode.Ok;
    }

    private static void Serve()
    {
        using var asked = Console.OpenStandardInput();
        using var answered = Output.TakeOver();
        using var said = Console.OpenStandardError();
        using var answers = new McpOutbox(answered, Waiting);
        using var lines = new McpOutbox(said, McpLog.Room);
        var log = new McpLog(lines, () => DateTimeOffset.Now);

        log.Say(Texts.Of("cli.mcp.log.started", Release.Number));
        new McpServer(new AssistantHost(AssistantWorld.Real()), answers, log, TimeProvider.System).Serve(asked);
        lines.End(TimeSpan.FromSeconds(1));
    }

    /// <summary>Keeps the choice and says it back. An account without a profile folder has nowhere to keep one.</summary>
    internal static int Allow(string folder, AssistantReach reach)
    {
        if (folder.Length == 0)
        {
            Console.Error.WriteLine(Texts.Of("cli.mcp.allow.noProfile"));

            return ExitCode.Runtime;
        }

        AssistantAccess.Write(folder, reach);
        Output.Data(Status(AssistantAccess.Read(folder)));

        return ExitCode.Ok;
    }

    /// <summary>What assistants may do now, in the words of the person rather than of the assistant.</summary>
    internal static string Status(AssistantAccessReading access)
    {
        var said = Texts.Of("cli.mcp.status." + AssistantReachWords.Of(access.Reach));

        return access.Fault is { } fault ? said + Environment.NewLine + Texts.Of("cli.mcp.status.fault", fault) : said;
    }

    internal static string Connection(AssistantApp app, string program) => string.Join(
        Environment.NewLine, Texts.Of("cli.mcp.connect." + app.Word), string.Empty, AssistantApps.Snippet(app, program));

    private static string Apps()
    {
        var widest = AssistantApps.All.Max(app => app.Word.Length);

        return string.Join(
            Environment.NewLine,
            [
                Texts.Of("cli.mcp.apps.heading"),
                string.Empty,
                .. AssistantApps.All.Select(app =>
                    "  " + app.Word.PadRight(widest) + "   " + (app.Name.Length > 0 ? app.Name : Texts.Of("cli.mcp.apps.other"))),
                string.Empty,
                Texts.Of("cli.mcp.apps.next")
            ]);
    }
}
