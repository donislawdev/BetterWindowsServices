using System.Reflection.PortableExecutable;

namespace Bws.Core.Tools;

/// <summary>
/// One requirement of Memory integrity a driver's file breaks, out of the three a file can show.
///
/// <b>Microsoft's list, not ours</b>: Driver Verifier's code integrity checks 0x2003, 0x2004 and 0x2005
/// (learn.microsoft.com, "Memory integrity and VBS code integrity checking"). Every other requirement on
/// that page is about what a driver does while it runs, and no reading of its file can see one.
/// </summary>
public enum DriverFault
{
    /// <summary>Parts of the file are not aligned to a memory page, so a page cannot be given one protection.</summary>
    SectionsNotAligned,

    /// <summary>A part that stays in memory can be both written and run.</summary>
    WritableCode,

    /// <summary>The table of functions the driver borrows from Windows sits in a part that runs.</summary>
    ImportsInCode
}

/// <summary>Why nothing can be said about a driver's file.</summary>
public enum UncheckedReason
{
    /// <summary>Windows refused to open or read it, and the number and sentence say why.</summary>
    CouldNotRead,

    /// <summary>It is not a program file at all, or a damaged one.</summary>
    NotAProgram,

    /// <summary>It is built for another processor, so this Windows does not load it whatever it holds.</summary>
    OtherProcessor,

    /// <summary>Its path leaves this machine or names no file, so it was not opened.</summary>
    NotLookedAt,

    /// <summary>Nobody could say which file the entry runs.</summary>
    NoFileNamed
}

/// <summary>
/// What the header of one driver's file says about Memory integrity - or why it says nothing.
///
/// <b>THE THREE RULES ARE MEASURED AGAINST MICROSOFT'S OWN SCANNER, NOT READ OFF THE PAGE</b>
/// (docs/PROJEKT-INTEGRALNOSC-PAMIECI-20261223.md section 2, 2026-12-23). Copies of one inbox driver, each
/// with one thing spoiled, were put before hvciscan on the throwaway machine, and it answered the way
/// these rules do on every one. Two answers were not on the page:
///
/// <list type="bullet">
///   <item>A part that is writable and runs is let through when it is thrown away after the start - the
///   <c>MemDiscardable</c> flag, whatever the part is called. Old driver kits mark the INIT part that way,
///   so without this 19 good drivers on the owner's machine would have been accused.</item>
///   <item>The import table is NOT let through on the same ground: discardable or not, it was named.</item>
/// </list>
///
/// <b>Read with the reader .NET carries</b>, <see cref="PEHeaders"/>, so there is no parser of ours to trust
/// with a file nobody here chose.
/// </summary>
public sealed record DriverHeader
{
    /// <summary>What a section has to be aligned to, and a multiple of - one page.</summary>
    private const uint Page = 0x1000;

    private DriverHeader(IReadOnlyList<DriverFault> faults)
    {
        Faults = faults;
    }

    /// <summary>What it breaks, in the order of the enumeration. Empty for a good file and for one not checked.</summary>
    public IReadOnlyList<DriverFault> Faults { get; }

    /// <summary>Why it was not checked, or nothing when it was.</summary>
    public UncheckedReason? Unchecked { get; private init; }

    /// <summary>The number Windows gave with a refusal, zero otherwise.</summary>
    public int ErrorCode { get; private init; }

    /// <summary>The sentence Windows gave with a refusal.</summary>
    public string? Refusal { get; private init; }

    /// <summary>There is no such file, so there is nothing for Windows to load.</summary>
    public bool Missing { get; private init; }

    /// <summary>The answer for a file that is not there.</summary>
    public static DriverHeader Gone { get; } = new([]) { Missing = true };

    /// <summary>The answer for a file that was read, with what it breaks - nothing for a good one.</summary>
    public static DriverHeader Judged(IReadOnlyList<DriverFault> faults) => new(faults);

    /// <summary>The answer for a file nothing can be said about.</summary>
    public static DriverHeader NotChecked(UncheckedReason reason, int errorCode = 0, string? refusal = null) =>
        new([]) { Unchecked = reason, ErrorCode = errorCode, Refusal = refusal };

    /// <summary>
    /// Reads one header.
    /// </summary>
    /// <param name="file">The file, from its first byte. A failure to read it is the caller's to answer.</param>
    /// <param name="ours">The processor this Windows runs on - a driver for another one is never loaded.</param>
    /// <exception cref="IOException">The file could not be read. A damaged file is an answer, not this.</exception>
    public static DriverHeader Of(Stream file, Machine ours)
    {
        ArgumentNullException.ThrowIfNull(file);

        PEHeaders headers;

        try
        {
            headers = new PEHeaders(file);
        }
        catch (BadImageFormatException)
        {
            return NotChecked(UncheckedReason.NotAProgram);
        }

        // An object file has sections and no optional header. It is not something Windows can load, and it
        // carries no alignment to judge.
        if (headers.PEHeader is not { } program)
        {
            return NotChecked(UncheckedReason.NotAProgram);
        }

        return program.Magic != PEMagic.PE32Plus || headers.CoffHeader.Machine != ours
            ? NotChecked(UncheckedReason.OtherProcessor)
            : Judged([.. Broken(program, headers.SectionHeaders)]);
    }

    private static IEnumerable<DriverFault> Broken(PEHeader program, IReadOnlyList<SectionHeader> parts)
    {
        // Unsigned, because the reader hands a field of four bytes over as an int, and an alignment with its
        // top bit set would come out negative and still divide evenly.
        var alignment = (uint)program.SectionAlignment;

        if (alignment == 0 || alignment % Page != 0)
        {
            yield return DriverFault.SectionsNotAligned;
        }

        if (parts.Any(part => Has(part, SectionCharacteristics.MemExecute | SectionCharacteristics.MemWrite)
                              && !Has(part, SectionCharacteristics.MemDiscardable)))
        {
            yield return DriverFault.WritableCode;
        }

        var imports = (uint)program.ImportAddressTableDirectory.RelativeVirtualAddress;

        if (imports != 0 && parts.Any(part => Has(part, SectionCharacteristics.MemExecute) && Holds(part, imports)))
        {
            yield return DriverFault.ImportsInCode;
        }
    }

    private static bool Has(SectionHeader part, SectionCharacteristics flags) =>
        (part.SectionCharacteristics & flags) == flags;

    /// <summary>
    /// Whether an address falls inside a part. A part that gives no size in memory takes the size it has in
    /// the file, which is what the loader does with one.
    /// </summary>
    private static bool Holds(SectionHeader part, uint address)
    {
        var size = part.VirtualSize == 0 ? part.SizeOfRawData : part.VirtualSize;
        ulong first = (uint)part.VirtualAddress;

        return address >= first && address < first + (uint)size;
    }
}
