using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace Bws.Gui;

/// <summary>
/// A picture of <see cref="Icon"/> laid on the pixels of the screen it is shown on: straight lines on whole ones,
/// curves as they were drawn.
/// </summary>
internal static class IconFit
{
    /// <summary>The grid every picture is drawn on.</summary>
    private const double Grid = 20;

    /// <summary>A person who tries every size of the window leaves this many fitted copies of a picture behind, not more.</summary>
    private const int Kept = 8;

    /// <summary>Held weakly by the picture itself, so a picture nobody shows any more takes its copies with it.</summary>
    private static readonly ConditionalWeakTable<Geometry, Dictionary<int, Geometry>> Fitted = [];

    internal static Geometry Of(Geometry picture, int pixels, int line)
    {
        var known = Fitted.GetOrCreateValue(picture);
        var key = (pixels * 16) + Math.Min(line, 15);

        if (!known.TryGetValue(key, out var fitted))
        {
            if (known.Count >= Kept)
            {
                known.Clear();
            }

            fitted = OnPixels(PathGeometry.CreateFromGeometry(picture), pixels / Grid, line % 2 / 2.0);
            known.Add(key, fitted);
        }

        return fitted;
    }

    private static PathGeometry OnPixels(PathGeometry from, double scale, double half)
    {
        double Snap(double at) => Math.Round((at * scale) - half) + half;

        var straightX = Straight(from, point => point.X);
        var straightY = Straight(from, point => point.Y);

        Point Moved(Point at) => new(
            straightX.Contains(Math.Round(at.X, 3)) ? Snap(at.X) : at.X * scale,
            straightY.Contains(Math.Round(at.Y, 3)) ? Snap(at.Y) : at.Y * scale);

        var to = new PathGeometry();

        foreach (var figure in from.Figures)
        {
            var moved = new PathFigure { StartPoint = Moved(figure.StartPoint), IsClosed = figure.IsClosed, IsFilled = true };

            foreach (var segment in figure.Segments)
            {
                moved.Segments.Add(segment switch
                {
                    LineSegment one => new LineSegment(Moved(one.Point), isStroked: true),
                    PolyLineSegment many => new PolyLineSegment(many.Points.Select(Moved), isStroked: true),
                    ArcSegment arc => new ArcSegment(
                        Moved(arc.Point),
                        new Size(arc.Size.Width * scale, arc.Size.Height * scale),
                        arc.RotationAngle,
                        arc.IsLargeArc,
                        arc.SweepDirection,
                        isStroked: true),
                    BezierSegment curve => new BezierSegment(Moved(curve.Point1), Moved(curve.Point2), Moved(curve.Point3), isStroked: true),
                    PolyBezierSegment curves => new PolyBezierSegment(curves.Points.Select(Moved), isStroked: true),
                    _ => throw new NotSupportedException("Icons.xaml uses lines, arcs and curves."),
                });
            }

            to.Figures.Add(moved);
        }

        to.Freeze();

        return to;
    }

    /// <summary>Where the upright lines of a picture stand, or the level ones. A curve that ends where it began closes with a line of no length, and that is none.</summary>
    private static HashSet<double> Straight(PathGeometry from, Func<Point, double> along) =>
        [.. from.Figures.Select(Corners)
            .SelectMany(points => points.Zip(points.Skip(1)))
            .Where(line => (line.First - line.Second).Length > 0.001 && Math.Abs(along(line.First) - along(line.Second)) < 0.001)
            .Select(line => Math.Round(along(line.First), 3))];

    /// <summary>The points of a figure, with a gap where a curve joins two of them.</summary>
    private static List<Point> Corners(PathFigure figure)
    {
        var gap = new Point(double.NaN, double.NaN);
        var points = new List<Point> { figure.StartPoint };

        foreach (var segment in figure.Segments)
        {
            points.AddRange(segment switch
            {
                LineSegment one => [one.Point],
                PolyLineSegment many => many.Points,
                ArcSegment arc => [gap, arc.Point],
                BezierSegment curve => [gap, curve.Point3],
                PolyBezierSegment curves => [gap, curves.Points[^1]],
                _ => (IEnumerable<Point>)[],
            });
        }

        if (figure.IsClosed)
        {
            points.Add(figure.StartPoint);
        }

        return points;
    }
}
