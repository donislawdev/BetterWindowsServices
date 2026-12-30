using System.Windows;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>
/// Every size of the window that grows with the words, worked out from how large somebody wants them. Margins do not
/// grow: larger words with the same air between them still read well, and the window keeps its room for content.
/// </summary>
internal static class LookSizes
{
    /// <summary>What a line of words takes, as a part of the size of its letters.</summary>
    private const double LineOfWords = 1.36;

    /// <summary>Pictures stop growing here. Beyond it they would outgrow the buttons they stand on.</summary>
    private const double LargestPicture = 1.5;

    internal static ResourceDictionary Of(LookChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        var text = choice.Text;
        var wide = Look.WideIn(choice.Theme);
        var zoom = new ScaleTransform(choice.Whole, choice.Whole);
        zoom.Freeze();

        // Half a unit is the finest step letters are set in, and anything between is drawn soft.
        double Words(double size) => Math.Round(size * text * 2) / 2;
        // What is left of a height beside its line of words stays as it is.
        double Tall(double height, double words) => Math.Round(height + ((Words(words) - words) * LineOfWords));
        double Picture(double size) => Math.Round(size * Math.Min(text, LargestPicture));
        double Wide(double width, double grows) => Math.Round(width + (grows * (text - 1)));

        return new ResourceDictionary
        {
            ["Zoom"] = zoom,

            ["TextSmall"] = Words(12),
            ["TextChip"] = Words(13),
            ["TextCode"] = Words(13),
            ["TextBody"] = Words(14),
            ["TextTitle"] = Words(16),
            ["TextPane"] = Words(18),
            ["TextPage"] = Words(24),

            ["HeightLine"] = Tall(22, 14),
            ["HeightChip"] = Tall(28, 13),
            ["HeightControl"] = Tall(32, 14),
            ["HeightRow"] = Tall(choice.Compact ? 24 : 32, 14),
            ["HeightHeading"] = Tall(34, 14),
            ["HeightNav"] = Tall(36, 14),
            // Three lines of what a service is for, and two units so that the third is not cut.
            ["HeightAbout"] = Math.Ceiling(Words(14) * 1.33 * 3) + 2,

            ["IconTiny"] = Picture(12),
            ["IconSmall"] = Picture(14),
            ["IconNormal"] = Picture(16),
            ["IconLarge"] = Picture(20),

            ["WidthNav"] = Math.Round(Wide(212, 120) * wide),
            ["WidthNavNarrow"] = 40 + Picture(16),
            ["WidthSearch"] = Wide(320, 110),
            ["WidthSuggestions"] = Wide(560, 180),
            ["WidthFilters"] = Wide(430, 160),
            ["WidthColumns"] = Wide(640, 260),
            ["WidthColumnChoice"] = Wide(196, 80),
            ["WidthReason"] = Wide(460, 200),
            ["WidthDetails"] = Wide(360, 180),
            ["WidthDetailsLeast"] = Wide(300, 300),
            ["WidthSheet"] = Wide(580, 220),
        };
    }
}
