using System.Text.Json;

namespace Bws.Site.Tests;

/// <summary>
/// The files that sit BESIDE the generator, asked whether they are what site.json says they are.
///
/// <b>Why these are not in GeneratorTests.</b> Every test in that file damages something on
/// purpose and asks the build whether it notices - it is about the generator. These three build
/// nothing. They read two binaries and a block of JSON off disk and compare them with what every
/// published page claims about them, which is a different question with a different failure mode:
/// nothing here is ever wrong at build time, it is wrong for a stranger looking at a browser tab
/// or at a link somebody pasted.
///
/// <b>They were in that file until 2026-09-22</b>, when it reached 504 lines and
/// <c>SizeRatchetGuards.Not_more_files_are_long_than_were_long</c> went red - a third test file
/// over five hundred where the ratchet was set at two. The ratchet was not raised. This is the
/// seam it pointed at.
/// </summary>
public sealed class AssetGuards
{
    /// <summary>
    /// The site's favicon is the program's icon, byte for byte.
    ///
    /// <b>Two copies of an icon is two icons that will differ, and this pair already did.</b>
    /// <c>src/Bws.Gui/Bws.Gui.csproj</c> says exactly that in a comment, which is why both shipped
    /// programs point at one file - but <c>site/assets/favicon.ico</c> is a hand made copy of that
    /// file and nothing compared them. On 2026-09-22 the bean was redrawn half again as large and
    /// the site would have kept serving the old small one in browser tabs, looking like a
    /// different product from the one in the taskbar. Nothing in the build would have said a word.
    ///
    /// <b>Why a copy at all, rather than the generator reading src/.</b> The Pages workflow builds
    /// from the repository and the generator is told not to reach into <c>src/</c> for anything
    /// but the two files it parses - the site's assets are the site's. The copy is the price, and
    /// this test is what makes the price payable. <c>tools/icon/icon.py</c> writes
    /// both.
    /// </summary>
    [Fact]
    public void The_sites_favicon_is_the_programs_icon()
    {
        var root = Repository.Root();
        var shipped = File.ReadAllBytes(Path.Combine(root, "src", "bws.ico"));
        var served = File.ReadAllBytes(Path.Combine(root, "site", "assets", "favicon.ico"));

        Assert.True(
            shipped.AsSpan().SequenceEqual(served),
            $"site/assets/favicon.ico is {served.Length} bytes and src/bws.ico is {shipped.Length}, "
            + "and they have to be the same file. The site would otherwise serve a different "
            + "drawing from the one in the taskbar. Copy src/bws.ico over it.");
    }

    /// <summary>
    /// The social card on disk is the size every page claims it is.
    ///
    /// <b>The card is the one image on this site that nobody ever looks at.</b> It appears only in
    /// somebody else's chat window, after the link has already been sent. Every page writes
    /// <c>og:image:width</c> and <c>og:image:height</c> out of site.json, and a card drawn at
    /// another size makes all twenty two pages tell a client the wrong thing - which some clients
    /// use to reserve space before the image arrives.
    ///
    /// Read out of the PNG header rather than with an image library: bytes 16 to 24 of a PNG are
    /// the width and the height of IHDR, big endian, and they are in the first chunk by
    /// definition of the format.
    /// </summary>
    [Fact]
    public void The_social_card_is_the_size_every_page_says_it_is()
    {
        var root = Repository.Root();
        var declared = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "site", "site.json")))
            .RootElement.GetProperty("social_image");
        var relative = declared.GetProperty("path").GetString()!.TrimStart('/');
        var file = Path.Combine(root, "site", relative.Replace('/', Path.DirectorySeparatorChar));

        Assert.True(File.Exists(file), $"site.json points social_image at '{relative}' and there is no file there.");

        var bytes = File.ReadAllBytes(file);
        Assert.True(bytes.Length > 24, $"{relative} is {bytes.Length} bytes, which is not a PNG.");
        Assert.True(bytes[0] == 0x89 && bytes[1] == 0x50, $"{relative} does not start with the PNG signature.");

        var width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        var height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];

        Assert.True(
            width == declared.GetProperty("width").GetInt32() && height == declared.GetProperty("height").GetInt32(),
            $"{relative} is {width} by {height} and site.json tells every page it is "
            + $"{declared.GetProperty("width").GetInt32()} by {declared.GetProperty("height").GetInt32()}. "
            + "Redraw it with tools/site/social-card.py --write, which refuses a size site.json does not declare.");
    }
}
