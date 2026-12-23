using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.EventLog;

namespace Bws.Core.History;

/// <summary>
/// One of Windows' event logs, by the name of its channel: what its file says about itself, and the
/// events a query picks out of it, each rendered as XML.
///
/// <b>Out of the change history's reader since 2026-12-23</b>, when a second log had to be read - what
/// Memory integrity refused is written into Code Integrity's own channel, not into System. Nothing here
/// knows what an event means: that belongs to whoever asked, and is parsed from the text alone.
///
/// <b>A query handle may only be used on the thread that made it</b> (the documentation of EvtQuery), so
/// each call here runs start to finish on the thread that made it.
/// </summary>
/// <param name="name">The channel, as Event Viewer spells it. Every sentence about a failure names it.</param>
internal sealed class EventChannel(string name)
{
    /// <summary>How many event handles one EvtNext hands over. Measured: 102 events read in 4 ms.</summary>
    private const int Batch = 64;

    internal LogFacts Facts()
    {
        using var log = PInvoke.EvtOpenLog(null, name, (uint)EVT_OPEN_LOG_FLAGS.EvtOpenChannelPath);

        if (log.IsInvalid)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not open the {name} event log.");
        }

        var size = Property(log, EVT_LOG_PROPERTY_ID.EvtLogFileSize, EVT_VARIANT_TYPE.EvtVarTypeUInt64).UInt64Val;
        var full = Property(log, EVT_LOG_PROPERTY_ID.EvtLogFull, EVT_VARIANT_TYPE.EvtVarTypeBoolean).BooleanVal;

        using var channel = Configuration();

        if (!ChannelProperty(channel, EVT_CHANNEL_CONFIG_PROPERTY_ID.EvtChannelLoggingConfigMaxSize, out var maximum))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not read the size limit of the {name} event log.");
        }

        Expect(maximum, EVT_VARIANT_TYPE.EvtVarTypeUInt64, "size limit");

        return new LogFacts(size, maximum.UInt64Val, full, Mode(channel));
    }

    /// <summary>
    /// Whether Windows writes to this log at all. The System log cannot be switched off, and the others can.
    /// </summary>
    internal bool Enabled()
    {
        using var channel = Configuration();

        return Configured(channel, EVT_CHANNEL_CONFIG_PROPERTY_ID.EvtChannelConfigEnabled, "on or off");
    }

    private EvtCloseSafeHandle Configuration()
    {
        var channel = PInvoke.EvtOpenChannelConfig(null, name, 0);

        return channel.IsInvalid
            ? throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not read how the {name} event log is configured.")
            : channel;
    }

    /// <summary>
    /// What the channel does at its size limit - H02, 2026-10-27. Microsoft's channel schema: retention true
    /// is a sequential log, false a circular one, and autoBackup may only be true with retention, when the
    /// full file is put aside as an archive. Autobackup without retention is not a shape Windows accepts, so
    /// such an answer is read as what retention alone says - circular.
    /// </summary>
    private LogMode Mode(SafeHandle channel)
    {
        var retention = Configured(channel, EVT_CHANNEL_CONFIG_PROPERTY_ID.EvtChannelLoggingConfigRetention, "retention");
        var autoBackup = Configured(channel, EVT_CHANNEL_CONFIG_PROPERTY_ID.EvtChannelLoggingConfigAutoBackup, "automatic backup");

        return !retention ? LogMode.Circular
            : autoBackup ? LogMode.AutoBackup
            : LogMode.Retain;
    }

    private bool Configured(SafeHandle channel, EVT_CHANNEL_CONFIG_PROPERTY_ID property, string what)
    {
        if (!ChannelProperty(channel, property, out var value))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not read the {what} setting of the {name} event log.");
        }

        Expect(value, EVT_VARIANT_TYPE.EvtVarTypeBoolean, what);

        return value.BooleanVal;
    }

    /// <summary>
    /// One property of the channel's configuration, written straight into a variant on the stack.
    ///
    /// CsWin32 0.3.363 generated an overload that took the variant by reference, and 0.3.367 generates
    /// only the pointer and the size, because a variant may point past itself into the buffer it was
    /// written to. A local on the stack does not move, so nothing needs pinning. The room is one variant,
    /// as it was then: every property asked for here is a number or a boolean, which the variant holds
    /// itself, and a property that wanted more would fail with ERROR_INSUFFICIENT_BUFFER and be refused
    /// by the caller rather than read short. The last error is still this call's when the caller reads it.
    /// </summary>
    private static unsafe bool ChannelProperty(SafeHandle channel, EVT_CHANNEL_CONFIG_PROPERTY_ID property, out EVT_VARIANT value)
    {
        var answer = default(EVT_VARIANT);
        var read = PInvoke.EvtGetChannelConfigProperty(channel, property, 0, (uint)sizeof(EVT_VARIANT), &answer, out _);

        value = answer;

        return read;
    }

    private EVT_VARIANT Property(SafeHandle log, EVT_LOG_PROPERTY_ID property, EVT_VARIANT_TYPE type)
    {
        if (!PInvoke.EvtGetLogInfo(log, property, out EVT_VARIANT value, out _))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not read {property} of the {name} event log.");
        }

        Expect(value, type, property.ToString());

        return value;
    }

    /// <summary>
    /// A property of a kind other than the one asked for is refused rather than read through the
    /// wrong member of the union - which would hand back a size made of a boolean's bytes.
    /// </summary>
    private void Expect(EVT_VARIANT value, EVT_VARIANT_TYPE type, string what)
    {
        if (value.Type != (uint)type)
        {
            throw new InvalidDataException(
                $"The {name} event log answered its {what} as variant type {value.Type}, not {type}.");
        }
    }

    /// <summary>
    /// The events a query matches, newest or oldest first, each rendered as XML and handed to
    /// <paramref name="parse"/> at once - the text of one event is all that is held at a time.
    /// </summary>
    internal List<T> Rendered<T>(string query, bool newestFirst, int limit, Func<string, T> parse)
    {
        var direction = newestFirst ? EVT_QUERY_FLAGS.EvtQueryReverseDirection : EVT_QUERY_FLAGS.EvtQueryForwardDirection;

        using var results = PInvoke.EvtQuery(null, name, query, (uint)EVT_QUERY_FLAGS.EvtQueryChannelPath | (uint)direction);

        if (results.IsInvalid)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not query the {name} event log.");
        }

        var found = new List<T>();
        var handles = new nint[Batch];
        var renderer = new Renderer(name);

        while (found.Count < limit && Next(results, handles) is var returned && returned > 0)
        {
            // Every handle owned before any is rendered, so one that fails cannot leave the rest
            // of the batch open.
            var events = handles.Take((int)returned).Select(handle => new EvtCloseSafeHandle(handle, ownsHandle: true)).ToArray();

            try
            {
                found.AddRange(events.Take(limit - found.Count).Select(one => parse(renderer.Xml(one))));
            }
            finally
            {
                Array.ForEach(events, one => one.Dispose());
            }
        }

        return found;
    }

    /// <summary>
    /// The next batch of event handles, and how many - zero at the end of the results.
    ///
    /// Asked through the return value first, and the last error only on a failure - the rule
    /// WindowsScmCatalog.Enumerate sets out, because a call that worked leaves whatever the previous
    /// one put there. The end of the results is a failure with its own number.
    /// </summary>
    private uint Next(SafeHandle results, nint[] handles)
    {
        uint returned = 0;

        // How many handles to hand over is the length of the span - the generated overload passes it
        // as the count. The number here is the TIMEOUT, INFINITE, named so it cannot be read as a
        // count of events (it was, in the review of #70).
        if (PInvoke.EvtNext(results, handles, Timeout: uint.MaxValue, Flags: 0, ref returned))
        {
            return returned;
        }

        var error = Marshal.GetLastWin32Error();

        return error == (int)WIN32_ERROR.ERROR_NO_MORE_ITEMS
            ? 0u
            : throw new Win32Exception(error, $"Could not read the {name} event log.");
    }

    /// <summary>
    /// Renders events as XML into a buffer it keeps between them, grown when one needs more room.
    /// </summary>
    private sealed class Renderer(string name)
    {
        private byte[] _buffer = new byte[16 * 1024];

        internal unsafe string Xml(SafeHandle one)
        {
            while (true)
            {
                bool rendered;
                uint used;

                // Pinned for the call alone. Rendered as XML the answer is text, with nothing in it that
                // points back into the buffer, so the array may move again once the call returns. CsWin32
                // 0.3.363 took a span here and 0.3.367 takes only the pointer and the size.
                fixed (byte* pinned = _buffer)
                {
                    rendered = PInvoke.EvtRender(
                        null, one, (uint)EVT_RENDER_FLAGS.EvtRenderEventXml, (uint)_buffer.Length, pinned, out used, out _);
                }

                if (rendered)
                {
                    return Encoding.Unicode.GetString(_buffer, 0, (int)used).TrimEnd('\0');
                }

                var error = Marshal.GetLastWin32Error();

                if (error != (int)WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER)
                {
                    throw new Win32Exception(error, $"Could not render an event from the {name} event log.");
                }

                // Never past what one event can render to - RenderedEvent.LargestRendering says why that
                // is a bound and not a guess. Asked in the review of #70: the room an event asks for is
                // a number from the log, and this would have handed it to the allocator unread.
                if (used > RenderedEvent.LargestRendering)
                {
                    throw new InvalidDataException(
                        $"An event in the {name} log asks for {used} bytes to render, more than one event can hold.");
                }

                // The call says how much room it wanted. Grown and kept for the events after this one.
                _buffer = new byte[used];
            }
        }
    }
}
