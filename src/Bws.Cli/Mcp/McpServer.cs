using System.Text.Json.Nodes;

namespace Bws.Cli.Mcp;

/// <summary>
/// One connection with an assistant app: reads its messages one by one, answers the short ones itself and hands every
/// tool call to <see cref="McpCalls"/>.
///
/// <b>Everything here runs on the thread that called <see cref="Serve"/></b>, so what the connection knows - the version
/// agreed, who is on the other side, how fast it asks - needs no lock.
/// </summary>
internal sealed class McpServer
{
    /// <summary>How long they get after being told to stop.</summary>
    private static readonly TimeSpan StopsWithin = TimeSpan.FromSeconds(5);

    /// <summary>How long the last lines get to leave.</summary>
    private static readonly TimeSpan LeavesWithin = TimeSpan.FromSeconds(1);

    /// <summary>
    /// How long calls still running get to finish by themselves once the app has closed its side. Short, because an app
    /// that is closing waits for this process to end.
    /// </summary>
    internal TimeSpan AnswersWithin { get; init; } = TimeSpan.FromMilliseconds(150);

    private readonly McpDesk _desk;
    private readonly McpOutbox _out;
    private readonly McpLog _log;
    private readonly McpCalls _calls;
    private readonly McpPace _pace;

    private string? _agreed;
    private string? _client;

    /// <summary>Whether the last request came too fast. The log says so once, and not for every one that follows.</summary>
    private bool _throttled;

    internal McpServer(IMcpHost host, McpOutbox answers, McpLog log, TimeProvider time)
    {
        _desk = new McpDesk(host);
        _out = answers;
        _log = log;
        _pace = new McpPace(time);
        _calls = new McpCalls(host, answers, log, time);
    }

    /// <summary>Answers until the app closes its side or stops reading.</summary>
    internal void Serve(Stream from)
    {
        using var incoming = new McpIntake(from);

        while (incoming.Next(_out.Unread) is { } line)
        {
            Take(line);
        }

        if (_out.Unread.IsCancellationRequested)
        {
            _log.Say(Texts.Of("cli.mcp.log.notReading"));
        }
        else
        {
            _calls.Settle(AnswersWithin);
        }

        _calls.StopAll();
        _calls.Settle(StopsWithin);
        _log.Say(Texts.Of("cli.mcp.log.closed"));
        _out.End(LeavesWithin);
    }

    private void Take(McpLine line)
    {
        if (line.Fault is { } unread)
        {
            Refuse(null, unread);

            return;
        }

        if (string.IsNullOrWhiteSpace(line.Text))
        {
            return;
        }

        var (message, fault, id) = McpMessage.Read(line.Text);

        if (message is null)
        {
            Refuse(id, fault!);

            return;
        }

        switch (message.Kind)
        {
            case McpKind.Response:
                _log.Say(Texts.Of("cli.mcp.log.strayAnswer"));
                break;
            case McpKind.Notification:
                Noted(message);
                break;
            default:
                Asked(message);
                break;
        }
    }

    /// <summary>A line that is not a message. It costs a turn like a request does, or a flood of rubbish would be answered in full.</summary>
    private void Refuse(string? id, McpFault fault)
    {
        if (!Spend())
        {
            return;
        }

        _log.Say(Texts.Of("cli.mcp.log.refusedMessage", McpText.Short(fault.Message, 160)));
        Send(McpProtocol.Refusal(id, fault, _agreed));
    }

    private void Noted(McpMessage message)
    {
        if (message.Method == "notifications/cancelled"
            && McpMessage.IdOf(message.Params["requestId"]) is { } id
            && _calls.Stop(id))
        {
            _log.Say(Texts.Of("cli.mcp.log.cancelled"));
        }
    }

    private void Asked(McpMessage message)
    {
        var fault = Spend()
            ? Served(message)
            : new McpFault(McpCodes.Busy, Texts.Of("cli.mcp.fault.tooMany"));

        if (fault is null)
        {
            return;
        }

        if (!_throttled)
        {
            _log.Say(Texts.Of("cli.mcp.log.refused", McpText.Short(message.Method, 60), McpText.Short(fault.Message, 160)));
        }

        Send(McpProtocol.Refusal(message.Id, fault, version: null));
    }

    private McpFault? Served(McpMessage message)
    {
        var id = message.Id!;

        if (_calls.Holds(id))
        {
            return new McpFault(McpCodes.InvalidRequest, Texts.Of("cli.mcp.fault.idInUse"));
        }

        // The one request an older app may send before it has agreed on anything.
        if (message.Method == "ping" && !McpProtocol.SaysItsVersion(message.Params))
        {
            Send(McpProtocol.Answer(id, []));

            return null;
        }

        var (version, fault) = Version(message);

        if (version is null)
        {
            return fault;
        }

        Meet(message.Params);

        if (message.Method == "tools/call")
        {
            return _calls.Start(id, message.Params, version);
        }

        var (result, keeps, wrong) = _desk.Answer(message, version);

        if (result is null)
        {
            return wrong;
        }

        _agreed = message.Method == "initialize" ? version : _agreed;

        _log.Say(Texts.Of("cli.mcp.log.answered", message.Method));
        Send(McpProtocol.Answer(id, McpProtocol.Complete(result, version, McpDesk.Self(), keeps)));

        return null;
    }

    private (string? Version, McpFault? Fault) Version(McpMessage message) =>
        message.Method == "initialize" ? McpProtocol.Agreed(message.Params)
        : _agreed is null || McpProtocol.SaysItsVersion(message.Params) ? McpProtocol.Stated(message.Params)
        : (_agreed, null);

    /// <summary>Notes who is on the other side, once, for whoever reads the log.</summary>
    private void Meet(JsonObject parameters)
    {
        var info = parameters["clientInfo"] ?? (parameters["_meta"] as JsonObject)?[McpProtocol.MetaClient];

        if (info is not JsonObject client || McpMessage.TextOf(client["name"]) is not { } name)
        {
            return;
        }

        var said = McpText.Short(name + " " + McpMessage.TextOf(client["version"]), 80).TrimEnd();

        if (said != _client)
        {
            _client = said;
            _log.Say(Texts.Of("cli.mcp.log.client", said));
        }
    }

    /// <summary>Whether this request may be served now.</summary>
    private bool Spend()
    {
        var room = _pace.Spend();

        if (!room && !_throttled)
        {
            _log.Say(Texts.Of("cli.mcp.log.tooMany"));
        }

        _throttled = !room;

        return room;
    }

    private void Send(string line)
    {
        if (!_out.Put(line))
        {
            _out.GiveUp();
        }
    }
}
