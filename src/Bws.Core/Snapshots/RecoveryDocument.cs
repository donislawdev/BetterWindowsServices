using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bws.Core.Snapshots;

/// <summary>
/// An entry's recovery as the document writes it - every number exactly as the manager keeps it, so a
/// script can put it beside <c>sc qfailure</c> and a comparison sees any change at all.
///
/// <b>The reset period in seconds and the delays in milliseconds</b>, the units the manager stores them in
/// (<c>SERVICE_FAILURE_ACTIONSW</c>) and sc.exe prints them in. <b><c>INFINITE</c> is written as
/// 4294967295</b>, the value the manager holds for it, rather than as null: null in this document means a
/// field that was not read, and a count that starts again only when the machine does is an answer.
/// </summary>
/// <param name="Actions">Every item in the order of the list, an item that does nothing included.</param>
/// <param name="ResetPeriodSeconds">After how long without a failure the count starts from 1 again.</param>
/// <param name="Command">The program an item that runs one starts, word for word. Null when none is named.</param>
/// <param name="RebootMessage">The message before an item restarts the computer. Null when none is named.</param>
/// <param name="OnNonCrashFailures">Whether the list also answers a stop with an error, not only a crash.</param>
/// <remarks>
/// <b>The period and the flag are required when read</b>, like the delay of every item: a number left out of
/// a file would otherwise read as 0 or false, a value the file never held, and a comparison would report it
/// as the entry's. The program and the message may be absent, because absent is what none named means.
/// </remarks>
public sealed record RecoveryDocument(
    IReadOnlyList<RecoveryActionDocument> Actions,
    [property: JsonRequired] long ResetPeriodSeconds,
    string? Command,
    string? RebootMessage,
    [property: JsonRequired] bool OnNonCrashFailures)
{
    /// <summary><c>INFINITE</c> from winbase.h, the reset period of a count that never starts again.</summary>
    public const long NeverReset = uint.MaxValue;

    /// <summary>A reading in the document's form - null for every reading that holds no value.</summary>
    public static RecoveryDocument? Of(Reading<RecoverySettings> reading) => reading.IsPresent ? Of(reading.Value!) : null;

    /// <summary>One entry's recovery in the document's form.</summary>
    public static RecoveryDocument Of(RecoverySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var list = settings.List;

        return new(
            [.. list.Items.Select(item => new RecoveryActionDocument(item.Action.ToString(), (long)item.Delay.TotalMilliseconds))],
            list.ResetPeriod == Timeout.InfiniteTimeSpan ? NeverReset : (long)list.ResetPeriod.TotalSeconds,
            list.Command,
            list.RebootMessage,
            settings.OnNonCrashFailures);
    }

    private static readonly JsonSerializerOptions Reading = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// One side of a changed recovery read back into its values, or null when the text is not one - the
    /// same as <see cref="SignatureDocument.Read"/>, for the other field a snapshot holds as an object. The times in it are
    /// ones the manager can keep: a file with any other is refused where a snapshot is read.
    /// </summary>
    public static RecoveryDocument? Read(string? json)
    {
        if (json is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<RecoveryDocument>(json, Reading) is { Actions: not null } read
                && read.Actions.All(action => action is not null)
                    ? read
                    : null;
        }
        catch (JsonException)
        {
            // Null for the reason the signature's reader gives.
            return null;
        }
    }
}

/// <summary>
/// One item of a recovery list: what it does, in <see cref="RecoveryAction"/>'s words, and after how many
/// milliseconds. An undocumented kind is written as <c>Unnamed</c> without its number, so a change from one
/// undocumented kind to another is not seen - the price of not naming what Microsoft does not describe.
/// </summary>
public sealed record RecoveryActionDocument(string Action, [property: JsonRequired] long DelayMilliseconds);
