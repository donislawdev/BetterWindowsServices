using System.Reflection.PortableExecutable;
using Bws.Core.Tools;

// Linked into every test project that needs a driver, for the reason Searching.cs gives, and System.IO is written
// out in full for the reason it gives as well.
namespace Bws.Tests;

/// <summary>
/// The header of a driver file, written byte by byte from the values a test cares about.
///
/// <b>No body.</b> The check reads headers alone, so the parts named here hold nothing - and a good one of
/// these is a file no Windows would run, which is what makes it safe to have in a test.
/// </summary>
internal sealed record DriverImage
{
    internal const SectionCharacteristics Code =
        SectionCharacteristics.ContainsCode | SectionCharacteristics.MemExecute | SectionCharacteristics.MemRead;

    internal const SectionCharacteristics Data =
        SectionCharacteristics.ContainsInitializedData | SectionCharacteristics.MemRead;

    /// <summary>One that meets every requirement: whole pages, code nobody writes, borrowed functions kept in data.</summary>
    internal static DriverImage Good { get; } = new();

    internal Machine Processor { get; init; } = Machine.Amd64;

    internal PEMagic Magic { get; init; } = PEMagic.PE32Plus;

    internal uint Alignment { get; init; } = 0x1000;

    /// <summary>Where the table of borrowed functions starts, zero for a driver without one.</summary>
    internal uint ImportsAt { get; init; } = 0x2010;

    internal DriverPart[] Parts { get; init; } =
    [
        new(".text", 0x1000, 0x1000, Code),
        new(".rdata", 0x2000, 0x1000, Data)
    ];

    /// <summary>What the check says about it, read the way every file is.</summary>
    internal DriverHeader Header()
    {
        using var stream = new System.IO.MemoryStream(Bytes());

        return DriverHeader.Of(stream, Machine.Amd64);
    }

    /// <summary>The file itself.</summary>
    internal byte[] Bytes()
    {
        const int Optional = 240;

        using var file = new System.IO.MemoryStream();
        using var writer = new System.IO.BinaryWriter(file);

        writer.Write((ushort)0x5A4D);
        writer.Write(new byte[58]);
        writer.Write(64);
        writer.Write(0x00004550);

        writer.Write((ushort)Processor);
        writer.Write((ushort)Parts.Length);
        writer.Write(new byte[12]);
        writer.Write((ushort)Optional);
        writer.Write((ushort)Characteristics.ExecutableImage);

        var start = file.Position;

        writer.Write((ushort)Magic);
        writer.Write(new byte[30]);
        writer.Write(Alignment);
        writer.Write(0x200u);
        writer.Write(new byte[(int)(start + 108 - file.Position)]);
        writer.Write(16);

        // The thirteenth of the sixteen places the header points at is the table of borrowed functions.
        writer.Write(new byte[12 * 8]);
        writer.Write(ImportsAt);
        writer.Write(ImportsAt == 0 ? 0 : 0x80);
        writer.Write(new byte[(int)(start + Optional - file.Position)]);

        foreach (var part in Parts)
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes(part.Name.PadRight(8, '\0')));
            writer.Write(part.Size);
            writer.Write(part.At);
            writer.Write(part.SizeInFile);
            writer.Write(new byte[16]);
            writer.Write((uint)part.Flags);
        }

        return file.ToArray();
    }
}

/// <summary>One part of a driver file: its name, where it lands in memory, how big it is there, and what may be done with it.</summary>
internal sealed record DriverPart(string Name, uint At, uint Size, SectionCharacteristics Flags, uint SizeInFile = 0x200);
