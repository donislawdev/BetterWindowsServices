using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>
/// One kind of letters of the list: the face, its size and the line they stand on.
///
/// <b>It lays the letters itself where it can.</b> The text engine of WPF does the same work over again for every cell
/// that comes into sight, and it was the most expensive part of scrolling. For letters that stand one after another it
/// is enough to know how wide each is, which the font says once.
/// </summary>
internal sealed class RowLetters
{
    /// <summary>
    /// Up to here - Latin, Greek and Cyrillic - a letter is one sign that stands on its own, except for an accent written
    /// after its letter (<see cref="StandsAlone"/>). Beyond it letters join or come from another font, and the text engine
    /// is asked.
    /// </summary>
    private const char LastThatStandsAlone = (char)0x052F;

    private const char FirstAccent = (char)0x0300;

    private const char Dots = (char)0x2026;

    private readonly Typeface _face;
    private readonly GlyphTypeface? _letters;
    private readonly TextFormattingMode _placed;
    private readonly double _size;
    private readonly double _scale;

    /// <param name="face">The name of the face in the theme.</param>
    /// <param name="size">How large the letters are.</param>
    /// <param name="height">How high the row is they stand in.</param>
    /// <param name="scale">Pixels of the screen in a unit.</param>
    /// <param name="baseline">The line other letters of the row stand on, or nothing to find it.</param>
    internal RowLetters(string face, double size, double height, double scale, double? baseline = null)
    {
        // Letters of one width come out heavier than the words beside them, so they take their light cut where there is one.
        var weight = face == "FaceFixed" ? FontWeights.Light : FontWeights.Normal;
        _face = new Typeface(Look.Face(face), FontStyles.Normal, weight, FontStretches.Normal);
        _letters = _face.TryGetGlyphTypeface(out var letters) ? letters : null;
        _placed = Look.Letters(scale);
        (_size, _scale) = (size, scale);

        var (tall, above) = _letters is null
            ? (Laid("X", Brushes.Black).Height, Laid("X", Brushes.Black).Baseline)
            : (_letters.Height * size, _letters.Baseline * size);
        Baseline = baseline ?? Math.Round((((height - tall) / 2) + above) * scale) / scale;
    }

    internal double Baseline { get; }

    internal double Width(string words) => Math.Ceiling(Laid(words, Brushes.Black).Width);

    /// <summary>Draws the words, and three dots where they do not fit.</summary>
    internal void Draw(DrawingContext at, string words, Brush brush, double from, double room)
    {
        if (words.Length == 0 || room <= 0)
        {
            return;
        }

        // WPF draws letters on whole pixels only for text it laid out itself. A row costs about a third more this way,
        // and only on a screen at 100 %, which has the fewest pixels to draw.
        if (_placed == TextFormattingMode.Ideal && OneAfterAnother(words, room) is var (glyphs, widths) && _letters is not null)
        {
            at.DrawGlyphRun(brush, new GlyphRun(
                _letters, 0, isSideways: false, _size, (float)_scale, glyphs, new Point(from, Baseline), widths, null, null, null, null, null, null));

            return;
        }

        var text = Laid(words, brush);
        (text.MaxTextWidth, text.MaxLineCount, text.Trimming) = (room, 1, TextTrimming.CharacterEllipsis);
        at.DrawText(text, new Point(from, Baseline - (Math.Round(text.Baseline * _scale) / _scale)));
    }

    /// <summary>The signs of these words and how wide each is, or nothing where one of them needs the text engine.</summary>
    private (List<ushort> Glyphs, List<double> Widths)? OneAfterAnother(string words, double room)
    {
        if (_letters is null || !_letters.CharacterToGlyphMap.TryGetValue(Dots, out var dots))
        {
            return null;
        }

        var glyphs = new List<ushort>(Math.Min(words.Length, 96));
        var widths = new List<double>(Math.Min(words.Length, 96));
        var dotsWide = _letters.AdvanceWidths[dots] * _size;
        var taken = 0.0;
        var fits = 0;

        foreach (var letter in words)
        {
            if (!StandsAlone(letter) || !_letters.CharacterToGlyphMap.TryGetValue(letter, out var glyph))
            {
                return null;
            }

            var wide = _letters.AdvanceWidths[glyph] * _size;

            if (taken + wide > room)
            {
                glyphs.RemoveRange(fits, glyphs.Count - fits);
                widths.RemoveRange(fits, widths.Count - fits);
                glyphs.Add(dots);
                widths.Add(dotsWide);

                break;
            }

            glyphs.Add(glyph);
            widths.Add(wide);
            taken += wide;

            // Up to here there is still room for the dots, should the next letter not fit.
            if (taken + dotsWide <= room)
            {
                fits = glyphs.Count;
            }
        }

        return (glyphs, widths);
    }

    private static bool StandsAlone(char letter) => letter < FirstAccent
        || (letter <= LastThatStandsAlone
            && CharUnicodeInfo.GetUnicodeCategory(letter) is not (UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark));

    private FormattedText Laid(string words, Brush brush) =>
        new(words, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, _face, _size, brush, null, _placed, _scale);
}
