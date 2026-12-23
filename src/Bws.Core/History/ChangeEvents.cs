namespace Bws.Core.History;

/// <summary>
/// One event from the System log, as the XML Windows renders it, turned into what the change
/// history needs - with no call to Windows anywhere in here, so every shape can be tested from text.
///
/// <b>THE SHAPES ARE MEASURED, NOT ASSUMED</b> (docs/PROJEKT-DRUGA-POLOWA-AUDYTU-20261014.md section 9,
/// 2026-10-15). The event templates come from the provider's manifest
/// (<c>Get-WinEvent -ListProvider 'Service Control Manager'</c>): 7040 has param1 to param4 and 7045
/// has ServiceName, ImagePath, ServiceType, StartType and AccountName, every one a plain string. Read
/// on a Polish machine and an English one, a change made by a person and one made by SYSTEM:
///
/// <list type="bullet">
///   <item>7040: param1 is the display name, param2 and param3 the start type before and after - in
///   words - and param4 the internal name. The account is the SID in System/Security/@UserID, and it
///   is the person's own SID when a person made the change.</item>
///   <item>7045: ServiceName is the DISPLAY name. There is no internal name in the event at all.</item>
///   <item>104 from Microsoft-Windows-Eventlog: written for clearing ANY channel, with the channel's
///   name in UserData/LogFileCleared/Channel - so only one naming the log being read says that log
///   was cleared.</item>
/// </list>
/// </summary>
public static class ChangeEvents
{
    private const string Manager = "Service Control Manager";
    private const string EventLog = "Microsoft-Windows-Eventlog";
    private const int StartTypeChanged = 7040;
    private const int Installed = 7045;
    private const int LogCleared = 104;

    /// <summary>
    /// The change one event records, or null when the event is not a change this history reads.
    /// </summary>
    public static ServiceChange? Change(string xml)
    {
        var rendered = RenderedEvent.Of(xml);

        if (!string.Equals(rendered.Provider, Manager, StringComparison.Ordinal))
        {
            return null;
        }

        return rendered.Id switch
        {
            StartTypeChanged => new ServiceChange
            {
                At = rendered.At,
                Kind = ChangeKind.StartTypeChanged,
                ServiceName = rendered.Data("param4"),
                DisplayName = rendered.Data("param1"),
                By = rendered.By,
                Words = new WindowsWords(rendered.Data("param2"), rendered.Data("param3"), null, null)
            },

            Installed => new ServiceChange
            {
                At = rendered.At,
                Kind = ChangeKind.Installed,

                // Null on purpose rather than filled from the field that sounds like it. The field
                // called ServiceName holds the display name - see the type above.
                ServiceName = null,
                DisplayName = rendered.Data("ServiceName"),
                By = rendered.By,
                BinaryPath = rendered.Data("ImagePath"),
                Account = rendered.Data("AccountName"),
                Words = new WindowsWords(null, null, rendered.Data("ServiceType"), rendered.Data("StartType"))
            },

            _ => null
        };
    }

    /// <summary>
    /// Who cleared the log called <paramref name="channel"/>, when this event says so, and null for
    /// any other event - including the clearing of a different log.
    /// </summary>
    public static Clearing? ClearingOf(string xml, string channel)
    {
        var rendered = RenderedEvent.Of(xml);

        return string.Equals(rendered.Provider, EventLog, StringComparison.Ordinal)
               && rendered.Id == LogCleared
               && string.Equals(rendered.ClearedChannel, channel, StringComparison.OrdinalIgnoreCase)
            ? new Clearing(rendered.At, rendered.By)
            : null;
    }

    /// <summary>When any event was written, for how far back a log reaches.</summary>
    public static DateTimeOffset? TimeOf(string xml) => RenderedEvent.Of(xml).At;
}
