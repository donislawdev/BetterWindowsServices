using System.IO.Pipes;
using System.Text;
using System.Text.Json.Nodes;
using Bws.Cli.Mcp;

namespace Bws.Cli.Tests;

/// <summary>How a connection of <c>bws mcp</c> runs and ends: several calls at once, and an app that cancels, stops reading or goes away.</summary>
public sealed class McpConnectionTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_cancelled_call_is_told_to_stop_and_gets_no_answer()
    {
        using var began = new SemaphoreSlim(0);
        using var over = new SemaphoreSlim(0);
        var stopped = false;
        var host = new PretendHost
        {
            Work = (_, cancelled) =>
            {
                began.Release();
                stopped = cancelled.WaitHandle.WaitOne(TimeSpan.FromSeconds(20));
                over.Release();

                return ToolAnswer.Of("too late");
            }
        };

        using var app = new LiveTalk(host);
        app.Send(McpTalk.Ask("1", "tools/call", "\"name\":\"work\""));
        Assert.True(await began.WaitAsync(TimeSpan.FromSeconds(20), Token));

        // While it runs, its id is taken and everything else is answered.
        app.Send(McpTalk.Ask("1", "tools/list"));
        Assert.Equal(-32600, app.Next().Code());
        app.Send("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":1}}""");

        // Before the app closes its side, because that stops every call too.
        Assert.True(await over.WaitAsync(TimeSpan.FromSeconds(10), Token));
        Assert.True(stopped);
        app.Close();

        await app.Ended.WaitAsync(TimeSpan.FromSeconds(20), Token);
        Assert.Null(app.TryNext());
    }

    [Fact]
    public async Task Only_so_many_calls_run_at_once()
    {
        using var began = new SemaphoreSlim(0);
        using var open = new ManualResetEventSlim();
        var host = new PretendHost
        {
            Work = (_, cancelled) =>
            {
                began.Release();
                open.Wait(TimeSpan.FromSeconds(20), cancelled);

                return ToolAnswer.Of("done");
            }
        };

        using var app = new LiveTalk(host);

        for (var id = 1; id <= McpCalls.Most; id++)
        {
            app.Send(McpTalk.Ask(id.ToString(System.Globalization.CultureInfo.InvariantCulture), "tools/call", "\"name\":\"work\""));
            Assert.True(await began.WaitAsync(TimeSpan.FromSeconds(20), Token));
        }

        app.Send(McpTalk.Ask("99", "tools/call", "\"name\":\"work\""));
        Assert.Equal(-31001, app.Next().Code());

        open.Set();
        Assert.All(Enumerable.Range(0, McpCalls.Most), _ => Assert.Equal("done", app.Next().Said()));
        app.Close();
        await app.Ended.WaitAsync(TimeSpan.FromSeconds(20), Token);
    }

    [Fact]
    public void An_app_that_stops_reading_ends_the_connection_instead_of_hanging_it()
    {
        // A pipe nobody reads: its few kilobytes fill up, and the next write does not come back.
        using var out1 = new AnonymousPipeServerStream(PipeDirection.In);
        using var out2 = new AnonymousPipeClientStream(PipeDirection.Out, out1.ClientSafePipeHandle);
        using var from = new EndlessRequests();
        using var said = new MemoryStream();

        var serving = new Thread(() => McpTalk.Serve(new PretendHost(), new McpPipes(from, out2, said), room: 10)) { IsBackground = true };
        serving.Start();

        Assert.True(serving.Join(TimeSpan.FromSeconds(30)));
        Assert.Contains("stopped reading", Encoding.UTF8.GetString(said.ToArray()), StringComparison.Ordinal);
    }

    /// <summary>The thread that reads is still in a read when the server stops, and that read may end badly after it.</summary>
    [Fact]
    public void A_connection_that_breaks_after_the_server_stopped_breaks_nothing()
    {
        var stopped = new McpIntake(Stream.Null);
        stopped.Dispose();
        using var from = new Broken();

        stopped.Feed(from);

        Assert.True(from.Asked);
    }

    /// <summary>A pipe whose other end is gone.</summary>
    private sealed class Broken : ReadOnlyStream
    {
        internal bool Asked { get; private set; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            Asked = true;

            throw new IOException("The pipe is being closed.");
        }
    }

    /// <summary>The same valid request for as long as anybody reads.</summary>
    private sealed class EndlessRequests : ReadOnlyStream
    {
        private readonly byte[] _line = Encoding.UTF8.GetBytes(McpTalk.Ask("1", "tools/list") + "\n");
        private int _at;

        public override int Read(byte[] buffer, int offset, int count)
        {
            buffer[offset] = _line[_at];
            _at = (_at + 1) % _line.Length;

            return 1;
        }
    }

    /// <summary>What a stream that is only read has to say about everything else.</summary>
    private abstract class ReadOnlyStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    /// <summary>A conversation held line by line, over pipes like the ones an app starts the server with.</summary>
    private sealed class LiveTalk : IDisposable
    {
        private readonly AnonymousPipeServerStream _toServer = new(PipeDirection.Out);
        private readonly AnonymousPipeServerStream _fromServer = new(PipeDirection.In);
        private readonly StreamReader _answers;

        internal LiveTalk(IMcpHost host)
        {
            _answers = new StreamReader(_fromServer);
            Ended = Task.Run(() =>
            {
                using var from = new AnonymousPipeClientStream(PipeDirection.In, _toServer.ClientSafePipeHandle);
                using var to = new AnonymousPipeClientStream(PipeDirection.Out, _fromServer.ClientSafePipeHandle);
                using var said = new MemoryStream();
                McpTalk.Serve(host, new McpPipes(from, to, said) { AnswersWithin = TimeSpan.FromMilliseconds(150) });
            });
        }

        internal Task Ended { get; }

        internal void Send(string line) => _toServer.Write(Encoding.UTF8.GetBytes(line + "\n"));

        internal JsonObject Next() => TryNext() ?? throw new InvalidOperationException("The server closed without an answer.");

        internal JsonObject? TryNext() => _answers.ReadLine() is { } line ? JsonNode.Parse(line)!.AsObject() : null;

        internal void Close() => _toServer.Dispose();

        public void Dispose()
        {
            _toServer.Dispose();
            _answers.Dispose();
        }
    }
}
