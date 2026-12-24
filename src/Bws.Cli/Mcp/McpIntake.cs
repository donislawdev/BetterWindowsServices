using System.Collections.Concurrent;

namespace Bws.Cli.Mcp;

/// <summary>
/// The lines an app sends, read on a thread of their own and handed over one at a time.
///
/// A thread, because a read of a pipe cannot be called back: the one that serves must be able to stop while no line
/// comes. A background one, because the process must be able to end while it waits. One line at a time, so an app that
/// sends faster than it is answered waits in its own pipe instead of filling the memory here.
/// </summary>
internal sealed class McpIntake : IDisposable
{
    private readonly BlockingCollection<McpLine> _next = new(boundedCapacity: 1);

    internal McpIntake(Stream from) =>
        new Thread(() => Feed(from)) { IsBackground = true, Name = "bws mcp reader" }.Start();

    /// <summary>The next line, or null when the app closed its side or stopped reading the answers.</summary>
    internal McpLine? Next(CancellationToken unread)
    {
        try
        {
            return _next.TryTake(out var line, Timeout.Infinite, unread) ? line : null;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    public void Dispose() => _next.Dispose();

    /// <summary>
    /// Everything the thread does. Nothing may come out of it: an exception nobody catches on a thread of this kind ends
    /// the process. A test calls it directly, because the test runner reports such an end and still counts a pass.
    /// </summary>
    internal void Feed(Stream from)
    {
        try
        {
            var lines = new McpLines(from);

            while (Read(lines) is { } line)
            {
                _next.Add(line);
            }

            _next.CompleteAdding();
        }
        catch (ObjectDisposedException)
        {
            // The server stopped listening while this thread was waiting for a line or to hand one over.
        }
    }

    /// <summary>The next line, or null when there is none - an app that goes away in the middle of one has closed its side too.</summary>
    private static McpLine? Read(McpLines lines)
    {
        try
        {
            return lines.Next();
        }
        catch (IOException)
        {
            return null;
        }
    }
}
