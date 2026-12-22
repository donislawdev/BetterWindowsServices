using Bws.Core.Querying;

namespace Bws.Cli;

/// <summary>
/// <c>bws list</c>: every entry the query selects, or every entry there is.
///
/// <b>The expensive readings are asked for rather than simply done.</b> Verifying signatures is about 12 s
/// of processor over 797 entries and 531 distinct files - 1.0-1.2 s of clock on sixteen processors and
/// 4.3-5.0 s on two, measured 2026-09-28 - against 136-144 ms for the listing itself.
///
/// <b>A query about them counts as asking.</b> Answering "signed:no" with an empty list because nobody had
/// looked would be a correct query returning what reads exactly like "there are none" - the one failure the
/// query language is arranged to avoid. Each family is its own switch, because they are nothing alike:
/// answering a question about memory by verifying every signature would cost a thousand times what was asked.
/// </summary>
internal static class ListCommand
{
    internal static (string? Data, int Exit) Run(CommandLine options, MachineRun machine, Query query)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(query);

        // Over every entry, before the filter: what the query asks about has to be there when it is judged.
        var entries = machine.Fill(machine.Entries, query.Needs | Asked(options));
        var result = query.Filter(entries);
        machine.Stop();

        var data = options.Json
            ? ListingJson.Render(result.Entries)
            : ListingTable.Render(result.Entries);

        machine.Report(result);

        return (data, ExitCode.Ok);
    }

    private static ExtraRead Asked(CommandLine options) =>
        (options.Signatures ? ExtraRead.Signatures : ExtraRead.None)
        | (options.Memory ? ExtraRead.Memory : ExtraRead.None)
        | (options.RequiredBy ? ExtraRead.RequiredBy : ExtraRead.None);
}
