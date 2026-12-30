using System.Windows;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>
/// How a row of the list is drawn. Colours, sizes and letters are read from the theme once and kept until the look
/// changes.
/// </summary>
internal sealed class RowLook
{
    /// <summary>The air on both sides of the words of a cell.</summary>
    private const double Side = 12;

    /// <summary>The dot of a state, at words of the usual size.</summary>
    private const double Dot = 9;

    private readonly RowLetters _words;
    private readonly RowLetters _code;
    private readonly Brush _main = Look.Brush("TextMain");
    private readonly Brush _secondary = Look.Brush("TextSecondary");
    private readonly Brush _muted = Look.Brush("TextMuted");
    private readonly Brush _running = Look.Brush("MeaningRunning");
    private readonly Brush _warning = Look.Brush("MeaningWarning");
    private readonly Brush _moving = Look.Brush("AccentText");
    private readonly Brush _problem = Look.Brush("MeaningProblem");
    private readonly Pen _cut = Line("SurfacePage", 1.4);
    private readonly Pen _paused = Line("MeaningWarning", 1.6);

    internal RowLook(double scale)
    {
        Scale = scale;
        For = Look.Now;
        Height = Look.Size("HeightRow");
        _words = new RowLetters("FaceWords", Look.Size("TextBody"), Height, scale);
        _code = new RowLetters("FaceFixed", Look.Size("TextCode"), Height, scale, _words.Baseline);
    }

    /// <summary>What the person had chosen when this was read. After another choice it is read anew.</summary>
    internal LookChoice For { get; }

    /// <summary>Pixels of the screen in a unit.</summary>
    internal double Scale { get; }

    internal double Pixel => 1 / Scale;

    internal double Height { get; }

    internal Brush Selected { get; } = Look.Brush("SurfaceSelected");

    internal Brush Hover { get; } = Look.Brush("SurfaceHover");

    /// <summary>The ground of a row that changed a moment ago.</summary>
    internal Brush Fresh { get; } = Look.Brush("SurfaceControl");

    internal Brush Accent { get; } = Look.Brush("AccentText");

    internal Brush Rule { get; } = Look.Brush("LineRow");

    internal Pen Focus { get; } = Line("FocusLine", 2);

    internal double Round { get; } = Look.Round("RadiusSmall");

    /// <summary>What the mark of a state takes before its word. The heading over it starts where the words do.</summary>
    internal static double Gutter => Mark + 11;

    /// <summary>As large as a small letter of the words beside it.</summary>
    private static double Mark => Math.Round(Dot * Math.Min(Look.Now.Text, 1.6));

    /// <summary>Whether a mark stands before the words of this column. One of its rows may still have none.</summary>
    internal static bool Marked(Column column) => column.Face is ColumnFace.Status;

    /// <summary>
    /// Whether the column only ever holds a few known words, so that it can be as wide as the longest of them.
    /// </summary>
    internal static bool FewWords(Column column) => column.Face is ColumnFace.Status or ColumnFace.StartType;

    /// <summary>The words of a cell, on one line however they were written.</summary>
    internal static string Words(EntryRow row, Column column) => Columns.OneLine(row[column.Id]);

    /// <summary>The width of a cell that shows these words whole.</summary>
    internal double Takes(string words, Column column) =>
        LettersOf(column).Width(words) + 1 + (2 * Side) + (Marked(column) ? Gutter : 0);

    /// <param name="at">Where to draw.</param>
    /// <param name="row">The row.</param>
    /// <param name="column">The column.</param>
    /// <param name="first">The column the row is known by.</param>
    /// <param name="left">Where the cell begins.</param>
    /// <param name="wide">How wide it is.</param>
    internal void Cell(DrawingContext at, EntryRow row, Column column, bool first, double left, double wide)
    {
        var words = Words(row, column);
        var (from, room) = (left + Side, wide - (2 * Side));
        var brush = first ? NameBrush(row) : BrushOf(row, column);

        if (Marked(column))
        {
            State(at, row, from);
            (from, room) = (from + Gutter, room - Gutter);
        }
        else if (column.Face == ColumnFace.Number)
        {
            // Numbers end on the same line, so that a larger one is seen to be larger.
            var taken = Math.Min(room, _words.Width(words));
            (from, room) = (from + room - taken, taken + 1);
        }

        var letters = LettersOf(column);
        letters.Draw(at, words, brush, from, room);

        // The services of signed-in users stand folded under the one they were made from, and this says how many.
        if (column.Face == ColumnFace.Rollup && row.StandsFor.Length > 0)
        {
            var after = letters.Width(words) + 8;
            _words.Draw(at, row.StandsFor, _muted, from + after, room - after);
        }
    }

    private RowLetters LettersOf(Column column) => column.Face is ColumnFace.Fixed or ColumnFace.Rollup ? _code : _words;

    /// <summary>What runs stands out from what does not, before a single word is read.</summary>
    private Brush NameBrush(EntryRow row) =>
        row.StatusShape == CellShapes.Stopped && !ShouldRun(row) ? _secondary : _main;

    /// <summary>
    /// Set to start with Windows and stopped. One that is on its way is not that: a service somebody has just stopped would
    /// look broken for as long as it takes.
    /// </summary>
    internal static bool ShouldRun(EntryRow row) => row.StatusShape == CellShapes.Stopped && row.AgainstShape == CellShapes.Against;

    private Brush BrushOf(EntryRow row, Column column) => column.Face switch
    {
        ColumnFace.Status => StateBrush(row),
        ColumnFace.StartType => row.StartShape switch
        {
            CellShapes.Missing => _problem,
            // What starts by itself matters more than what waits to be asked.
            CellShapes.StartAutomatic or CellShapes.StartBoot or CellShapes.StartSystem => _secondary,
            _ => _muted,
        },
        ColumnFace.Mismatch => column.Marks?.Invoke(row.Entry) == CellShapes.Against ? _warning : _muted,
        ColumnFace.Fixed or ColumnFace.Rollup or ColumnFace.Prose => _muted,
        _ => _secondary,
    };

    private Brush StateBrush(EntryRow row) => ShouldRun(row)
        ? _warning
        : row.StatusShape switch
        {
            CellShapes.Running => _running,
            CellShapes.Transit => _moving,
            CellShapes.Paused => _warning,
            _ => _muted,
        };

    /// <summary>
    /// The mark of a state. Stopped is what most services are, and nothing is wrong with that: it gets its word and no
    /// mark, so there is nothing to guess, and what runs is found at a glance.
    /// </summary>
    private void State(DrawingContext at, EntryRow row, double from)
    {
        var middle = new Point(from + (Mark / 2), Height / 2);

        if (ShouldRun(row))
        {
            // The one thing a person looks for, said by a shape and a colour.
            Triangle(at, middle);
        }
        else if (row.StatusShape is CellShapes.Running or CellShapes.Transit)
        {
            at.DrawEllipse(StateBrush(row), null, middle, Mark / 2, Mark / 2);
        }
        else if (row.StatusShape == CellShapes.Paused)
        {
            at.DrawEllipse(null, _paused, middle, (Mark / 2) - 1, (Mark / 2) - 1);
        }
    }

    private void Triangle(DrawingContext at, Point middle)
    {
        var part = Mark / Dot;
        var shape = new StreamGeometry();

        using (var corner = shape.Open())
        {
            corner.BeginFigure(new Point(middle.X, middle.Y - (5.5 * part)), isFilled: true, isClosed: true);
            corner.LineTo(new Point(middle.X + (5.5 * part), middle.Y + (5 * part)), isStroked: false, isSmoothJoin: true);
            corner.LineTo(new Point(middle.X - (5.5 * part), middle.Y + (5 * part)), isStroked: false, isSmoothJoin: true);
        }

        shape.Freeze();
        at.DrawGeometry(_warning, null, shape);
        at.DrawLine(_cut, new Point(middle.X, middle.Y - (1.5 * part)), new Point(middle.X, middle.Y + (0.7 * part)));
        at.DrawLine(_cut, new Point(middle.X, middle.Y + (3.1 * part)), new Point(middle.X, middle.Y + (3.2 * part)));
    }

    private static Pen Line(string brush, double wide)
    {
        var pen = new Pen(Look.Brush(brush), wide) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();

        return pen;
    }
}
