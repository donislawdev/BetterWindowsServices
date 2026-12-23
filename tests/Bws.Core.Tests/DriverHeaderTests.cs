using System.Reflection.PortableExecutable;
using Bws.Core.Tools;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>
/// The three requirements of Memory integrity a driver's file can show, each on a file with exactly that one
/// thing spoiled - the same set put before Microsoft's own scanner on 2026-12-23, with the same answers.
///
/// <b>The good file is asserted beside every spoiled one</b>, because a check that accused everything would
/// pass all of the others.
/// </summary>
public sealed class DriverHeaderTests
{
    private const SectionCharacteristics Writable = SectionCharacteristics.MemWrite;
    private const SectionCharacteristics ThrownAway = SectionCharacteristics.MemDiscardable;

    [Fact]
    public void A_driver_that_meets_all_three_has_no_fault_and_was_checked()
    {
        var header = DriverImage.Good.Header();

        Assert.Empty(header.Faults);
        Assert.Null(header.Unchecked);
        Assert.False(header.Missing);
    }

    [Theory]
    [InlineData(0x80u, true)] // E1G6032E.sys on the throwaway machine, the one real driver ever named there.
    [InlineData(0x20u, true)]
    [InlineData(0x0u, true)]
    [InlineData(0x1800u, true)]
    [InlineData(0x80000080u, true)] // The top bit set, which the reader hands over as a negative number.
    [InlineData(0x1000u, false)]
    [InlineData(0x2000u, false)]
    [InlineData(0x80000000u, false)]
    public void Parts_that_do_not_start_on_whole_pages_are_the_first_fault(uint alignment, bool faulty)
    {
        var header = (DriverImage.Good with { Alignment = alignment }).Header();

        Assert.Equal(faulty ? [DriverFault.SectionsNotAligned] : [], header.Faults);
    }

    [Fact]
    public void Code_that_can_be_written_is_a_fault_unless_it_is_thrown_away_after_the_start()
    {
        // The INIT part old driver kits make is writable, runs and is thrown away - Microsoft's scanner lets it
        // through, and 19 good drivers on one machine have one.
        Assert.Equal([DriverFault.WritableCode], WithPart(DriverImage.Code | Writable).Header().Faults);
        Assert.Empty(WithPart(DriverImage.Code | Writable | ThrownAway).Header().Faults);
        Assert.Empty(WithPart(DriverImage.Data | Writable).Header().Faults);
    }

    [Theory]
    [InlineData(0x1010u, true)]
    [InlineData(0x1FFFu, true)]
    [InlineData(0x2000u, false)]
    [InlineData(0x0u, false)]
    public void Borrowed_functions_kept_inside_code_are_a_fault(uint importsAt, bool faulty)
    {
        var header = (DriverImage.Good with { ImportsAt = importsAt }).Header();

        Assert.Equal(faulty ? [DriverFault.ImportsInCode] : [], header.Faults);
    }

    [Fact]
    public void Being_thrown_away_after_the_start_does_not_excuse_borrowed_functions_in_code()
    {
        // Measured, and not what the exception above would suggest: the scanner named this one.
        var image = WithPart(DriverImage.Code | ThrownAway) with { ImportsAt = 0x3010 };

        Assert.Equal([DriverFault.ImportsInCode], image.Header().Faults);
    }

    [Fact]
    public void A_part_that_gives_no_size_in_memory_is_as_big_as_it_is_in_the_file()
    {
        var parts = new DriverPart[] { new(".text", 0x1000, 0, DriverImage.Code, SizeInFile: 0x400) };

        Assert.Equal([DriverFault.ImportsInCode], new DriverImage { Parts = parts, ImportsAt = 0x13FF }.Header().Faults);
        Assert.Empty(new DriverImage { Parts = parts, ImportsAt = 0x1400 }.Header().Faults);
    }

    [Fact]
    public void Everything_wrong_with_a_driver_is_named_in_one_order()
    {
        var image = new DriverImage
        {
            Alignment = 0x20,
            ImportsAt = 0x1010,
            Parts = [new(".text", 0x1000, 0x1000, DriverImage.Code | Writable)]
        };

        Assert.Equal(Enum.GetValues<DriverFault>(), image.Header().Faults);
    }

    [Theory]
    [InlineData(Machine.I386, PEMagic.PE32)]
    [InlineData(Machine.Arm64, PEMagic.PE32Plus)]
    [InlineData(Machine.I386, PEMagic.PE32Plus)]
    public void A_driver_for_another_processor_is_not_judged(Machine processor, PEMagic magic)
    {
        // Spoiled as well, so an answer that judged it anyway would show.
        var header = (DriverImage.Good with { Processor = processor, Magic = magic, Alignment = 0x20 }).Header();

        Assert.Equal(UncheckedReason.OtherProcessor, header.Unchecked);
        Assert.Empty(header.Faults);
    }

    [Fact]
    public void What_is_not_a_program_is_said_to_be_one_never_called_good()
    {
        byte[][] files =
        [
            [],
            [0x4D],
            "a driver that is really a letter"u8.ToArray(),
            new byte[4096],
            DriverImage.Good.Bytes()[..100],
            DriverImage.Good.Bytes()[..200]
        ];

        Assert.All(files, file => Assert.Equal(UncheckedReason.NotAProgram, Read(file).Unchecked));
    }

    /// <summary>
    /// A driver file nobody here chose, damaged in any way: judged or refused, and never an exception. The files
    /// come from whoever wrote a driver, and one of them ending the whole check would hide the other five hundred.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_damaged_driver_is_judged_or_refused_and_never_ends_the_check()
    {
        var good = DriverImage.Good.Bytes();
        var judged = 0;

        Gen.Select(Gen.Int[0, good.Length], Gen.Select(Gen.Int[0, good.Length - 1], Gen.Byte).Array[0, 6])
            .Searched(
                drawn =>
                {
                    var file = good.ToArray();

                    foreach (var (at, value) in drawn.Item2)
                    {
                        file[at] = value;
                    }

                    // Half of the files whole, so the damage reaches the rules and not only the reader's first look.
                    var header = Read(drawn.Item1 % 2 == 0 ? file : file[..drawn.Item1]);

                    Interlocked.Add(ref judged, header.Unchecked is null ? 1 : 0);

                    return header.Unchecked is null || header.Faults.Count == 0;
                },
                new(10_000));

        // A damage that always broke the file would have asked the rules nothing.
        Assert.True(judged > 0, "No damaged file got as far as the three requirements.");
    }

    private static DriverImage WithPart(SectionCharacteristics flags) => DriverImage.Good with
    {
        Parts = [.. DriverImage.Good.Parts, new("INIT", 0x3000, 0x1000, flags)]
    };

    private static DriverHeader Read(byte[] file)
    {
        using var stream = new MemoryStream(file);

        return DriverHeader.Of(stream, Machine.Amd64);
    }
}
