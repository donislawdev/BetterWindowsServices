namespace Bws.Architecture.Tests;

/// <summary>
/// FeedGuards on reading a program out of its release archive: headers that declare a size the program
/// does not have, and the bound packaging/build-feeds.ps1 asks of a header before it reads a byte.
/// </summary>
public sealed partial class FeedGuards
{
    /// <summary>
    /// The size an archive's headers declare for its program, where a change has it lie: far past what the
    /// script copies out of an archive, or less than the program it holds - stored, as these archives store
    /// it. What the .NET reader does with that lie changes with the runtime that runs the script - on .NET
    /// 10.0.16 it hands back the declared 1000 bytes and says nothing (tools/feeds/zip-bound-probe.cs) - so
    /// the script asks the header before it reads, and the sentence held is the script's own on every runtime.
    /// </summary>
    private static readonly Dictionary<string, uint> Declared = new(StringComparer.Ordinal)
    {
        ["declares-huge:cli"] = 0xF0000000,
        ["declares-less:cli"] = 1000,
    };

    /// <summary>
    /// The size of the program <see cref="OnTheBound"/> stores. The bound build-feeds.ps1 asks of a header -
    /// the declared size, a thousandth of it and 1024 bytes - grows by two at each thousand declared bytes,
    /// so not every stored size has a declared size whose bound it is. From 2025 to 3024 every one has,
    /// declared as 1000 to 1999, and a program of this size stored lands there.
    /// </summary>
    private const int ProgramOnTheBound = 2500;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void The_header_check_refuses_one_byte_past_its_bound_and_not_on_it(int past)
    {
        var dir = Case();
        try
        {
            var release = ReleaseFolder(dir, "none");
            var (zip, program) = OnTheBound(dir, release, past);
            var (stored, declared) = ReleaseArchive.Sizes(Path.Combine(release, zip), program);
            var (code, said) = BuildFeeds(Tag(), release, Path.Combine(dir, "out"));

            // Refused either way, because an archive that stores more than it declares is never ours. What
            // differs is which check refuses it: on the bound the header check lets it through and a later
            // one names it, in words that depend on the runtime, so only the header check's words are held.
            Assert.True(code == 1 && said.Contains(zip, StringComparison.Ordinal), $"{stored} bytes declared as {declared} exited {code} and said:{Environment.NewLine}{said}");
            if (past == 0)
            {
                Assert.DoesNotContain(" - it stores ", said, StringComparison.Ordinal);
            }
            else
            {
                Assert.Contains($"{zip} does not hold {program} the way its header declares it - it stores {stored} bytes, more than {declared} bytes take in any compression", said, StringComparison.Ordinal);
            }

            Assert.DoesNotContain(Left(dir), name => name != "release");
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    /// <summary>
    /// Writes the command line's archive of a built release folder again, holding a program of
    /// <see cref="ProgramOnTheBound"/> bytes whose headers declare the size whose bound the stored bytes are,
    /// less <paramref name="past"/>. The size is taken from the archive rather than from the file, so the
    /// bound sits where it is asked to whatever the writer adds to a stored entry.
    /// </summary>
    private static (string Zip, string Program) OnTheBound(string dir, string release, int past)
    {
        var (_, zip, program) = Programs().Single(p => p.Half == "cli");
        var path = Path.Combine(release, zip);
        var sized = Path.Combine(dir, "program-of-a-chosen-size");
        File.WriteAllBytes(sized, new byte[ProgramOnTheBound]);
        ReleaseArchive.Write(path, [(program, sized), Licence(program)]);
        File.Delete(sized);
        ReleaseArchive.Declare(path, program, DeclaredWithBound(ReleaseArchive.Sizes(path, program).Stored - past));
        WriteSums(release);
        return (zip, program);
    }

    /// <summary>
    /// The declared size whose bound in build-feeds.ps1 - the size, a thousandth of it and 1024 bytes - is
    /// exactly <paramref name="bound"/>. Written out here rather than read from the script, so that a change
    /// to the script's arithmetic is one this guard sees.
    /// </summary>
    private static uint DeclaredWithBound(long bound)
    {
        for (var size = 0L; size <= bound; size++)
        {
            if (size + (size / 1000) + 1024 == bound)
            {
                return checked((uint)size);
            }
        }

        throw new InvalidOperationException($"No declared size has a bound of exactly {bound} bytes, so ProgramOnTheBound has to move.");
    }
}
