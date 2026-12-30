using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Screens;

/// <summary>What is picked in the list, and what can be said of it before anything is asked of Windows.</summary>
internal sealed class PickedServices
{
    internal PickedServices(IReadOnlyList<EntryRow> rows, Ties ties)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(ties);

        (Rows, Ties) = (rows, ties);
        Selection = Selection.Of(rows);

        var running = rows
            .SelectMany(row => row.Instances.Prepend(row))
            .Where(row => row.Entry is { IsDriver: false, Status: not EntryStatus.Stopped })
            .ToList();
        var kept = running.ConvertAll(ties.InTheWay);
        Running = running.Count;
        MayStop = kept.Count(other => other is null);
        InTheWay = running.Count == 1 ? kept[0] : null;
        InTheWayOfItself = InTheWay is { } itself && itself == running[0];
    }

    internal static PickedServices None { get; } = new([], Ties.None);

    internal IReadOnlyList<EntryRow> Rows { get; }

    internal Ties Ties { get; }

    internal Selection Selection { get; }

    internal int Running { get; }

    /// <summary>How many of the running ones Windows lets be stopped.</summary>
    internal int MayStop { get; }

    /// <summary>What keeps the only running one from being stopped.</summary>
    internal EntryRow? InTheWay { get; }

    internal bool InTheWayOfItself { get; }

    /// <summary>The startup type they all have, or nothing where they differ or it could not be read.</summary>
    internal StartSetting? Setting
    {
        get
        {
            var settings = Rows.Where(row => !row.Entry.IsDriver).Select(row => SettingOf(row.Entry)).Distinct().Take(2).ToList();

            return settings.Count == 1 ? settings[0] : null;
        }
    }

    private static StartSetting? SettingOf(ScmEntry entry) => entry.StartType.ValueOr(default) switch
    {
        StartType.Automatic when entry.StartType.IsPresent => entry.DelayedAuto is { IsPresent: true, Value: true } ? StartSetting.AutomaticDelayed : StartSetting.Automatic,
        StartType.Manual when entry.StartType.IsPresent => StartSetting.Manual,
        StartType.Disabled when entry.StartType.IsPresent => StartSetting.Disabled,
        _ => null
    };
}
