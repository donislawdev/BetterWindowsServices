using System.Collections.Concurrent;
using System.Text;

namespace Bws.Cli.Mcp;

/// <summary>One line as it arrived: its text, or why there is none.</summary>
/// <param name="Text">The line, without its end.</param>
/// <param name="Fault">Why it was not read. Null when it was.</param>
internal sealed record McpLine(string Text, McpFault? Fault);

/// <summary>
/// Reads a stream line by line without ever holding more than one line of <see cref="Longest"/> bytes.
///
/// <b>Not a StreamReader, for two reasons.</b> It would hold a line of any length, and a line is as long as whoever
/// writes it decides. And it puts a replacement character where the bytes are not text, so a name broken on the way
/// would arrive as a different name rather than as a refusal.
/// </summary>
internal sealed class McpLines(Stream from)
{
    /// <summary>
    /// The longest line read, in bytes. The longest honest one is a plan over a few hundred services, which is a few
    /// kilobytes, so this refuses what is not a message rather than a message that is large.
    /// </summary>
    internal const int Longest = 1024 * 1024;

    private static readonly UTF8Encoding StrictText = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly byte[] _chunk = new byte[16 * 1024];
    private int _at;
    private int _filled;

    /// <summary>The next line, or null at the end. A last line without an end is a line too.</summary>
    internal McpLine? Next()
    {
        using var held = new MemoryStream();
        var tooLong = false;
        var any = false;

        while (Fill())
        {
            any = true;

            var rest = _chunk.AsSpan(_at, _filled - _at);
            var end = rest.IndexOf((byte)'\n');
            var part = end < 0 ? rest : rest[..end];

            // The rest of a line that is too long is read and dropped, so the line after it is read as itself.
            tooLong = tooLong || held.Length + part.Length > Longest;

            if (!tooLong)
            {
                held.Write(part);
            }

            _at += end < 0 ? rest.Length : end + 1;

            if (end >= 0)
            {
                return Read(held, tooLong);
            }
        }

        return any ? Read(held, tooLong) : null;
    }

    private bool Fill()
    {
        if (_at < _filled)
        {
            return true;
        }

        _at = 0;
        _filled = from.Read(_chunk);

        return _filled > 0;
    }

    private static McpLine Read(MemoryStream held, bool tooLong)
    {
        if (tooLong)
        {
            return new McpLine(string.Empty, new McpFault(McpCodes.InvalidRequest, Texts.Of("cli.mcp.fault.tooLong", Longest)));
        }

        try
        {
            return new McpLine(StrictText.GetString(held.GetBuffer(), 0, (int)held.Length), null);
        }
        catch (DecoderFallbackException)
        {
            return new McpLine(string.Empty, new McpFault(McpCodes.Parse, Texts.Of("cli.mcp.fault.notUtf8")));
        }
    }
}

/// <summary>
/// The lines waiting to go out, and the one thread that writes them.
///
/// <b>Nothing here ever waits for the app on the other side.</b> An app that stops reading fills the pipe, and a write
/// to a full pipe does not come back. Written from the thread that reads the requests, that would be a server which
/// answers nobody and cannot be told to stop. Here the queue fills, <see cref="Put"/> says so, and the connection ends.
/// </summary>
internal sealed class McpOutbox : IDisposable
{
    private readonly BlockingCollection<byte[]> _waiting;
    private readonly CancellationTokenSource _unread = new();
    private readonly Thread _writer;

    /// <param name="to">Where the lines go.</param>
    /// <param name="room">How many may wait before the far side counts as not reading.</param>
    internal McpOutbox(Stream to, int room)
    {
        _waiting = new BlockingCollection<byte[]>(room);

        // A thread of its own and a background one: a write that never comes back must not keep the process alive.
        _writer = new Thread(() => Write(to)) { IsBackground = true, Name = "bws mcp writer" };
        _writer.Start();
    }

    /// <summary>Raised once the far side is not reading any more: its end is closed, or it left too much waiting.</summary>
    internal CancellationToken Unread => _unread.Token;

    /// <summary>Queues a line. False when there is no room or the queue is closed.</summary>
    internal bool Put(string line) => WhileOpen(() => _waiting.TryAdd(Encoding.UTF8.GetBytes(line + "\n")));

    /// <summary>Says that the far side is not reading.</summary>
    internal void GiveUp() => WhileOpen(() =>
    {
        _unread.Cancel();

        return true;
    });

    private static bool WhileOpen(Func<bool> work)
    {
        try
        {
            return work();
        }
        catch (InvalidOperationException)
        {
            // Closed: the server is on its way out, and a call that finished late has nobody left to tell.
            return false;
        }
    }

    /// <summary>Takes no more lines and gives the ones waiting a moment to go out.</summary>
    internal void End(TimeSpan within)
    {
        _waiting.CompleteAdding();
        _writer.Join(within);
    }

    public void Dispose()
    {
        // The writer may still sit in a write that never comes back, so what it holds is left to the process.
        if (_writer.Join(TimeSpan.Zero))
        {
            _waiting.Dispose();
            _unread.Dispose();
        }
    }

    private void Write(Stream to)
    {
        try
        {
            // Until there are no more: a line that waits is still owed to an app that reads.
            foreach (var line in _waiting.GetConsumingEnumerable(CancellationToken.None))
            {
                to.Write(line);
                to.Flush();
            }
        }
        catch (Exception closed) when (closed is IOException or ObjectDisposedException)
        {
            GiveUp();
        }
    }
}

/// <summary>
/// What the server says about itself while it works, on the error channel, where assistant apps keep it as a log. The
/// protocol leaves that channel free for exactly this (transports/stdio).
///
/// <b>Lines may be lost and the loss is counted</b>, because an app is free to ignore this channel, and a server that
/// waited for it to be read would stop answering.
/// </summary>
internal sealed class McpLog(McpOutbox to, Func<DateTimeOffset> now)
{
    /// <summary>How many lines may wait for an app that is not reading its log.</summary>
    internal const int Room = 1000;

    private int _lost;

    internal void Say(string what)
    {
        var lost = Interlocked.Exchange(ref _lost, 0);

        if (lost > 0 && !to.Put(Stamped(lost == 1 ? Texts.Of("cli.mcp.log.lost.one", lost) : Texts.Of("cli.mcp.log.lost.many", lost))))
        {
            Interlocked.Add(ref _lost, lost);
        }

        if (!to.Put(Stamped(what)))
        {
            Interlocked.Increment(ref _lost);
        }
    }

    private string Stamped(string what) =>
        now().ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + " bws mcp: " + what;
}
