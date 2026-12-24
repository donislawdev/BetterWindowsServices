using Bws.Core;
using Bws.Core.Querying;

namespace Bws.Cli;

/// <summary>
/// <c>bws show NAME</c>: everything there is to say about one entry.
///
/// <b>Every reading, without being asked, and that is the point of the verb.</b> Over the machine the
/// signatures cost about a second, over one entry they are one file - and "what breaks if I stop this" is
/// the question somebody typing <c>show</c> actually has, so who depends on it is read too.
/// </summary>
internal static class ShowCommand
{
    internal static (string? Data, int Exit) Run(CommandLine options, MachineRun machine)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(machine);

        var found = Whole(machine, options.ServiceName);
        machine.Stop();

        // The refusal first, because it is the answer, and what the reading has to admit after it, because
        // it qualifies it: without administrator rights this session may simply not have been shown the entry.
        if (found is null)
        {
            Console.Error.WriteLine(Texts.Of("cli.show.noSuchEntry", options.ServiceName));
            machine.Report();

            return (null, ExitCode.Usage);
        }

        // The same document the listing emits, on its own rather than inside an array of one: anything
        // already reading `bws list --json` needs nothing new to read this. --full has no meaning there -
        // the document carries every field in every state.
        var data = options.Json
            ? ListingJson.One(found)
            : EntryReport.Render(found, options.Full);

        machine.Report();

        return (data, ExitCode.Ok);
    }

    /// <summary>
    /// One entry with everything read into it, or null when nothing carries the name.
    ///
    /// Case-insensitively, because that is how the manager compares names, and by the internal name only. A
    /// display name is translated into the language of the machine, so accepting one here would make a runbook
    /// work on one Windows and not on another, quietly.
    /// </summary>
    internal static ScmEntry? Whole(MachineRun machine, string serviceName)
    {
        ArgumentNullException.ThrowIfNull(machine);

        var listed = machine.Entries.FirstOrDefault(entry =>
            string.Equals(entry.ServiceName, serviceName, StringComparison.OrdinalIgnoreCase));

        if (listed is null)
        {
            return null;
        }

        // Memory first and over the whole listing (MachineRun.Fill says why), and the entry picked out of the
        // list that already has it, so the readings never have to be sewn back together.
        var measured = machine.Fill(machine.Entries, ExtraRead.Memory)
            .First(entry => string.Equals(entry.ServiceName, listed.ServiceName, StringComparison.Ordinal));

        return machine.Fill([measured], ExtraRead.Signatures | ExtraRead.RequiredBy)[0];
    }
}
