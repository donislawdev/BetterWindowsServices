using System.Globalization;
using System.Text;

namespace Bws.Core.Tests;

/// <summary>Whether a person looking at a text can know everything that is in it.</summary>
public sealed class PrintableTests
{
    /// <summary>
    /// One character out of every way there is to be drawn as nothing. By number, so that this file carries none of them.
    /// </summary>
    [Theory]
    [InlineData(0x0000)] // A control character.
    [InlineData(0x200B)] // A space without a width.
    [InlineData(0x202E)] // Turns the text after it around.
    [InlineData(0x034F)] // An accent that joins and shows nothing.
    [InlineData(0x115F)] // Fillers: letters by category.
    [InlineData(0x1160)]
    [InlineData(0x3164)]
    [InlineData(0xFFA0)]
    [InlineData(0x17B5)]
    [InlineData(0x180F)]
    [InlineData(0xFE00)] // Selectors of another shape of the character before.
    [InlineData(0xFE0F)]
    [InlineData(0xE0041)] // A tag.
    [InlineData(0xE0100)]
    [InlineData(0xE01EF)]
    [InlineData(0xE000)] // Means something in one font only.
    public void What_nobody_sees_is_not_shown(int character)
    {
        Assert.False(Printable.Shows(new Rune(character)));
        Assert.False(Printable.ShowsAllOf("Spool" + char.ConvertFromUtf32(character) + "er"));
    }

    /// <summary>The neighbours of the ranges, an accent on its own, letters of other alphabets and a picture.</summary>
    [Theory]
    [InlineData(0x0020)]
    [InlineData(0x0301)]
    [InlineData(0x034E)]
    [InlineData(0x0350)]
    [InlineData(0x0142)]
    [InlineData(0x1161)]
    [InlineData(0x3163)]
    [InlineData(0x3165)]
    [InlineData(0xFE10)]
    [InlineData(0x65E5)]
    [InlineData(0x1F5A8)]
    public void What_a_person_sees_is_shown(int character) =>
        Assert.True(
            Printable.ShowsAllOf("Spool" + char.ConvertFromUtf32(character) + "er"),
            character.ToString("X4", CultureInfo.InvariantCulture));

    [Fact]
    public void Half_of_a_character_is_not_seen() => Assert.False(Printable.ShowsAllOf("Spooler" + (char)0xD83D));
}
