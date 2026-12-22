using Bws.Core;
using Bws.Core.Querying;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The families a listing does not read, read only where they were asked for - for the list (Readings) and for a check
/// (<see cref="Checking"/>), one order and one place.
/// </summary>
internal static class ExtraPasses
{
    /// <summary>
    /// The entries with the wanted families read into them.
    ///
    /// <b>SPLIT ON 2026-09-05, AND THE NUMBER IS THE WHOLE ARGUMENT.</b> One expression filled
    /// both, on the reasoning that a window which has decided to pay for one has no reason to
    /// decide again about the other. The two costs are not comparable: the file reading is
    /// measured at 7.5 s of processor and 18 MB over about 810 entries, and asking 110 processes
    /// what they are using is under a millisecond. So "no reason to decide again" meant the cheap
    /// answer could only ever be had at the expensive one's price - and the tick is suppressed for
    /// the whole of it, so the list stops moving too.
    ///
    /// <b>That was affordable while only a typed member could ask.</b> It stopped being
    /// affordable the moment a shown column could: turning on the memory column would have frozen
    /// the list for nine seconds to fetch a number that costs nothing, every time the layout was
    /// restored and on every F5 after.
    ///
    /// <b>Order matters and is not alphabetical.</b> The signature pass resolves the binary and
    /// writes three fields into new records, and the memory pass takes whatever list it is handed
    /// - so signatures first means one rebuild rather than two when both are wanted. Memory must
    /// be handed the WHOLE listing by whoever calls: it counts who shares a process.
    /// </summary>
    /// <remarks>
    /// Without an inspector or a reader - a window built for a test - that family stays unread, which every reader of
    /// it already has to say.
    /// </remarks>
    internal static IReadOnlyList<ScmEntry> Fill(
        IReadOnlyList<ScmEntry> entries, ExtraRead wanted, IScmCatalog catalog, IBinaryInspector? inspector, IProcessMemoryReader? reader)
    {
        var filled = entries;

        if (wanted.HasFlag(ExtraRead.Signatures) && inspector is not null)
        {
            filled = SecondPass.Fill(filled, inspector);
        }

        if (wanted.HasFlag(ExtraRead.Memory) && reader is not null)
        {
            filled = MemoryPass.Fill(filled, reader);
        }

        // THE THIRD FAMILY, 2026-09-06, and it sits between the other two in price: 19-40 ms over
        // 797 entries since it asks several at once (2026-09-29, 155-167 ms one at a time before),
        // against under a millisecond for memory and about twelve seconds of processor for
        // signatures (2026-09-28). Last because it is the only one that goes back to the manager,
        // so a run that wants all three has already finished with the files and the processes by
        // the time it starts asking about services.
        if (wanted.HasFlag(ExtraRead.RequiredBy))
        {
            filled = RequiredByPass.Fill(filled, catalog);
        }

        return filled;
    }
}
