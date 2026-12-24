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

    private void Feed(Stream from)
    {
        try
        {
            var lines = new McpLines(from);

            while (lines.Next() is { } line)
            {
                _next.Add(line);
            }

            _next.CompleteAdding();
        }
        catch (IOException)
        {
            // The app went away in the middle of a line, which is one more way of closing its side.
            _next.CompleteAdding();
        }
        catch (ObjectDisposedException)
        {
            // The server stopped listening while this thread was waiting to hand a line over.
        }
    }
}
