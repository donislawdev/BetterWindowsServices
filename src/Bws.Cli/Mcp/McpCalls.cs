using System.Text.Json.Nodes;
using Bws.Core;

namespace Bws.Cli.Mcp;

/// <summary>
/// The tool calls that are running, each on a thread of its own, so that a long reading never holds up a cancel or the
/// next question.
///
/// <b>An id stays taken until its answer is on its way</b>, not only worked out: until then the request is still
/// unanswered, and the protocol lets nobody use its id again.
/// </summary>
internal sealed class McpCalls(IMcpHost host, McpOutbox answers, McpLog log, TimeProvider time)
{
    /// <summary>
    /// How many run at once. Each one may read the whole service manager and open every file behind it, so this is
    /// about the computer the person is working on rather than about the server.
    /// </summary>
    internal const int Most = 4;

    private readonly Lock _gate = new();
    private readonly Dictionary<string, (CancellationTokenSource Stop, Task Work)> _running = new(StringComparer.Ordinal);

    internal bool Holds(string id)
    {
        lock (_gate)
        {
            return _running.ContainsKey(id);
        }
    }

    /// <summary>Starts a tool, or says why not.</summary>
    internal McpFault? Start(string id, JsonObject parameters, string version)
    {
        var name = McpMessage.TextOf(parameters["name"]) ?? string.Empty;

        if (!host.Tools.Any(tool => tool.Name == name))
        {
            return new McpFault(McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.unknownTool", McpText.Short(name, 60)));
        }

        if (parameters["arguments"] is not (null or JsonObject))
        {
            return new McpFault(McpCodes.InvalidParams, Texts.Of("cli.mcp.fault.argumentsNotObject"));
        }

        var arguments = parameters["arguments"] as JsonObject ?? [];
        parameters.Remove("arguments");

        lock (_gate)
        {
            if (_running.Count >= Most)
            {
                return new McpFault(McpCodes.Busy, Texts.Of("cli.mcp.fault.callsRunning", Most));
            }

            var stop = new CancellationTokenSource();

            // The work takes the same lock to leave the list, so it cannot leave before it is in.
            _running[id] = (stop, Task.Run(() => Run(id, name, arguments, version, stop), CancellationToken.None));
        }

        return null;
    }

    /// <summary>Tells one call to stop. False when there is no such call.</summary>
    internal bool Stop(string id)
    {
        lock (_gate)
        {
            if (!_running.TryGetValue(id, out var call))
            {
                return false;
            }

            call.Stop.Cancel();

            return true;
        }
    }

    internal void StopAll()
    {
        lock (_gate)
        {
            foreach (var (stop, _) in _running.Values)
            {
                stop.Cancel();
            }
        }
    }

    /// <summary>Waits for the calls that are running, no longer than <paramref name="within"/>.</summary>
    internal void Settle(TimeSpan within)
    {
        Task[] work;

        lock (_gate)
        {
            work = [.. _running.Values.Select(call => call.Work)];
        }

        Task.WaitAll(work, within);
    }

    private void Run(string id, string name, JsonObject arguments, string version, CancellationTokenSource stop)
    {
        try
        {
            var began = time.GetTimestamp();
            var (answer, broken) = Guarded(name, arguments, stop.Token);
            var took = (long)time.GetElapsedTime(began).TotalMilliseconds;

            // A cancelled call gets no answer at all, as the specification asks.
            if (stop.IsCancellationRequested)
            {
                log.Say(Texts.Of("cli.mcp.log.callCancelled", name, took));

                return;
            }

            if (answer is null)
            {
                log.Say(Texts.Of("cli.mcp.log.callFailed", name, string.Join(" ", broken)));
                Send(McpProtocol.Refusal(id, new McpFault(McpCodes.Internal, Texts.Of("cli.mcp.fault.toolFailed", name)), version: null));

                return;
            }

            log.Say(answer.Refused
                ? Texts.Of("cli.mcp.log.callRefused", name, McpText.Short(answer.Text, 160), took)
                : Texts.Of("cli.mcp.log.callAnswered", name, took));
            Send(McpProtocol.Answer(id, McpProtocol.Complete(Said(answer), version, McpDesk.Self(), keeps: false)));
        }
        finally
        {
            lock (_gate)
            {
                _running.Remove(id);
                stop.Dispose();
            }
        }
    }

    /// <summary>
    /// The answer as text. The protocol has a second place for the same answer as an object, and it is left out on
    /// purpose: an app may hand the assistant both, which doubles what each call costs, and the object would carry
    /// characters nobody can see exactly as they are.
    /// </summary>
    private static JsonObject Said(ToolAnswer answer)
    {
        var result = new JsonObject
        {
            ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = answer.Text })
        };

        if (answer.Refused)
        {
            result["isError"] = true;
        }

        return result;
    }

    /// <summary>Runs the tool so that a failure in it ends the call and not the connection.</summary>
    private (ToolAnswer? Answer, IReadOnlyList<string> Broken) Guarded(string name, JsonObject arguments, CancellationToken cancelled)
    {
        try
        {
            return (host.Call(name, arguments, cancelled), []);
        }
        catch (OperationCanceledException) when (cancelled.IsCancellationRequested)
        {
            return (null, []);
        }
#pragma warning disable CA1031 // One call failing must not take the connection and the other calls with it.
        catch (Exception failure)
        {
            return (null, Execution.RightsAdvice(Session.IsElevated(), failure) is { } advice
                ? [.. Causes.Of(failure), advice]
                : Causes.Of(failure));
        }
#pragma warning restore CA1031
    }

    private void Send(string line)
    {
        if (!answers.Put(line))
        {
            answers.GiveUp();
        }
    }
}
