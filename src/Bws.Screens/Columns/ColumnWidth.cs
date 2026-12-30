using System.Globalization;

namespace Bws.Screens;

/// <summary>
/// How wide a column is asked to be: a number of units, or a share of the room the others leave.
///
/// <b>Written the way 0.7.0 wrote it, "182" and "3*", because it is in the settings file of everybody who has one.</b>
/// That version kept what the table of WPF wrote, so a star stands for a share and a number may carry any fraction.
/// </summary>
internal readonly record struct ColumnWidth(double Value, bool IsShare)
{
    /// <summary>
    /// No column is asked to be wider than this. The file can be edited by hand, and a width of a million units is a
    /// list with one column and a bar of scrolling as thin as a hair.
    /// </summary>
    internal const double Widest = 10_000;

    /// <summary>What the settings file says, or nothing when it says no width at all.</summary>
    internal static ColumnWidth? Parsed(string? text)
    {
        var words = text?.Trim() ?? string.Empty;
        var share = words.EndsWith('*');
        var number = share ? words[..^1] : words;

        if (share && number.Length == 0)
        {
            return new ColumnWidth(1, IsShare: true);
        }

        return double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            && value is > 0 and <= Widest
            ? new ColumnWidth(value, share)
            : null;
    }

    public override string ToString() => Value.ToString("0.##", CultureInfo.InvariantCulture) + (IsShare ? "*" : string.Empty);
}

/// <summary>
/// How a column starts out, before anybody touches it.
/// </summary>
/// <param name="Least">Never narrower than this, in units at the size of words Windows gives.</param>
/// <param name="Share">Its part of the room that is left over. Nothing for one that holds a few known words.</param>
/// <param name="Most">Wider than this it would only hold empty room, and what is over goes to the others.</param>
/// <param name="Leaves">
/// Where there is no room for all: 1 leaves first, then 2. Nothing stays. What a column that left says also stands in
/// the details, so it is out of the way and not gone.
/// </param>
internal readonly record struct ColumnStart(double Least, double Share = 0, double Most = double.PositiveInfinity, int Leaves = 0);

/// <summary>
/// The width every column starts with. One table, because that is what somebody changes when a column turns out too
/// narrow, and a guard holds it to the table of columns.
/// </summary>
internal static class ColumnStarts
{
    /// <summary>One that nobody listed yet: room for a few words, and a share of the rest.</summary>
    private static readonly ColumnStart Ordinary = new(150, 1);

    private static readonly Dictionary<string, ColumnStart> Known = new(StringComparer.Ordinal)
    {
        ["displayName"] = new(206, 3, 420),
        ["status"] = new(102),
        ["startType"] = new(160),
        ["serviceName"] = new(128, 0.35, 230, 3),
        ["account"] = new(136, 0.35, 200, 2),
        ["description"] = new(240, 1.7, Leaves: 1),
        ["processId"] = new(84),
        ["memory"] = new(110),
        ["delayedAuto"] = new(120),
        ["binaryOnDisk"] = new(130),
        ["entryType"] = new(150),
        ["perUserRole"] = new(130),
        ["runsAgainstItsStartType"] = new(200),
        ["runsWhileDisabled"] = new(175),
        ["binaryPath"] = new(240, 3),
        ["binaryFile"] = new(240, 3),
        ["binaryHash"] = new(240, 4),
        ["signature"] = new(130),
        ["publisher"] = new(150, 2),
        ["fileVersion"] = new(130),
        ["loadOrderGroup"] = new(150, 1),
        ["errorControl"] = new(120),
        ["sidType"] = new(140),
        ["dependsOn"] = new(150, 2),
        ["requiredBy"] = new(150, 2),
        ["triggers"] = new(150, 2),
        ["requiredPrivileges"] = new(150, 2),
        ["securityDescriptor"] = new(240, 3),
        ["recovery"] = new(240, 3),
        ["recoveryReset"] = new(200),
        ["recoveryOnNonCrashFailures"] = new(200),
        ["recoveryCommand"] = new(150, 2),
        ["recoveryRebootMessage"] = new(150, 2),
        ["tags"] = new(130, 1),
        ["note"] = new(200, 2),
    };

    internal static IEnumerable<string> Ids => Known.Keys;

    internal static ColumnStart Of(Column column) => Known.GetValueOrDefault(column.Id, Ordinary);
}
