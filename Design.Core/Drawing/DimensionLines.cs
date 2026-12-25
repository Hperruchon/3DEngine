using Design.Contracts;
using Design.Contracts.Drawing;
using Design.Contracts.Sketch;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;

namespace Design.Core.Drawing;

// ADR-0203 items 1 to 3 (phase R22d, TASK-0504): the line of a dimension of a sheet: the ends of the measured edge on the paper
// and the flag "true length". The line is presentation (ADR-0007): a read computes it from the design now, and no command,
// event or Document holds it. The code uses + - * / and sqrt only (CLAUDE.md, determinism rules), so a read gives the same
// numbers on each platform.
internal sealed class DimensionLines
{
    // Item 2: the part of the direction of an edge along the view, or the part of the normal of a circle across the view, that
    // still counts as true: the squares of the two sides differ by at most this factor, as in the window (EdgeValues.TrueLength).
    public const double Limit = 1e-6;

    private readonly Document _document;
    private readonly FeatureList _features;
    private List<EdgeEntry>? _edges;

    public DimensionLines(Document document, FeatureList features)
    {
        _document = document;
        _features = features;
    }

    // Item 1: the edges of each live body with a solid of the owned kernel, in the order of the bodies and of the edges of each
    // body (GetFaces). A mesh body, a body with a fault and a body with no solid give none. One read builds them one time.
    private List<EdgeEntry> Edges()
    {
        if (_edges is not null)
            return _edges;
        _edges = [];
        foreach (var record in _document.Bodies)
        {
            if (record.Kind == Commands.ImportStlCommandHandler.MeshKind || record.OwnFault() is not null)
                continue;
            var (solid, _) = KernelProjection.OfRecord(_document, record);
            if (solid is null)
                continue;
            _edges.AddRange(GetFacesQueryHandler.Edges(ViewBreps.Of(_document.DocumentId, record.Handle.Id, solid)));
        }

        return _edges;
    }

    // Item 1: the measured edge of a source, and true for a circle. A constraint "distance" measures the edge between the face
    // "end" of an extrude and the side face of its line; a constraint "radius" the edge between the face "end" and the side face
    // of its circle or arc; the distance of an extrude each edge between two side faces of that extrude. Null when the design has
    // no such edge, as for a sketch with no extrude.
    public (IReadOnlyList<EdgeEntry> Edges, bool Circle)? Measured(Guid source, string kind)
    {
        if (kind == SheetSources.Distance)
        {
            if (_features.DistanceInEffect(source) is null)
                return null;
            var sides = Edges().Where(edge => Side(edge.First, source, null) && Side(edge.Second, source, null) && edge.Segments.Count > 0).ToList();
            return sides.Count == 0 ? null : (sides, false);
        }

        if (kind != SheetSources.Constraint)
            return null;
        var sketch = _document.Sketches.FirstOrDefault(candidate => candidate.Constraints.Any(constraint => constraint.Id == source));
        if (sketch?.Constraints.First(constraint => constraint.Id == source) is not { } measured)
            return null;
        var (item, circle) = measured.Kind switch
        {
            SketchConstraints.Distance => (LineOf(sketch, measured.Items), false),
            SketchConstraints.Radius when measured.Items.Count == 1 => ((Guid?)measured.Items[0], true),
            _ => ((Guid?)null, false),
        };
        if (item is not { } id)
            return null;
        var edge = Edges().FirstOrDefault(candidate => candidate.Segments.Count > 0 && Pair(candidate, id));
        return edge is null ? null : ([edge], circle);
    }

    // Items 1 and 2: the line of a dimension at the place (x, y) of the paper in the view, or null when the design has no
    // measured edge. A length goes from one end of its edge to the other. A radius goes from the centre of its circle to the point
    // of the circle nearest to the place, and a diameter goes through the centre between two points of the circle. The distance
    // of an extrude takes its side edge farthest from the place of the view, the first one of a tie.
    public SheetDimensionLine? Line(SheetView view, ViewFrame frame, (double U, double V) centre, Guid source, string kind, string? label, double x, double y)
    {
        if (Measured(source, kind) is not { } measured)
            return null;
        var paper = new Paper(view, frame, centre);
        if (measured.Circle)
        {
            var edge = measured.Edges[0];
            if (Centre(edge) is not { } middle)
                return null;
            var (cx, cy) = paper.Of(middle);
            var near = edge.Segments.Select(segment => paper.Of(segment.Start))
                .Aggregate((best, next) => Square(next.X - x, next.Y - y) < Square(best.X - x, best.Y - y) ? next : best);
            var (fromX, fromY) = label == "diameter" ? ((2 * cx) - near.X, (2 * cy) - near.Y) : (cx, cy);
            return new SheetDimensionLine(fromX, fromY, near.X, near.Y, Faces(edge, paper.TowardEye));
        }

        var chosen = measured.Edges[0];
        if (measured.Edges.Count > 1)
        {
            var far = double.NegativeInfinity;
            foreach (var candidate in measured.Edges)
            {
                var (a, b) = Ends(candidate);
                var (ax, ay) = paper.Of(a);
                var (bx, by) = paper.Of(b);
                var distance = Square(((ax + bx) / 2) - view.X, ((ay + by) / 2) - view.Y);
                if (distance > far)
                    (far, chosen) = (distance, candidate);
            }
        }

        var (start, end) = Ends(chosen);
        var from = paper.Of(start);
        var to = paper.Of(end);
        return new SheetDimensionLine(from.X, from.Y, to.X, to.Y, Across(start, end, paper.TowardEye));
    }

    // Item 6: the gap between an edge and its extension line, the length of an extension line past the dimension line, and the
    // gap between a dimension line and its text, in millimetres of paper (ISO 129-1).
    public const double Gap = 1;
    public const double Overrun = 2;
    public const double TextGap = 1;

    // Item 6: the strokes of a dimension on the paper, for the files: thin lines of the kind "dimension" and arrows of the kind
    // "arrow", whose head is at their end. A dimension with no line, or whose length is not true in its view, has none, so it
    // keeps its text only: a value shows only where its length is true.
    // - A length: an extension line from each end of the edge, Gap from it, to Overrun past the dimension line; the dimension
    //   line through the place, parallel to the edge, as two arrows from its middle to its two ends.
    // - A radius: an arrow from the place to the circle when the place is outside the circle, or from the centre to the circle.
    // - A diameter: two arrows from the centre to the two points of the circle, and a thin line from the nearer point to a place
    //   outside the circle.
    public static IReadOnlyList<SheetLine> Strokes(SheetDimensionInfo dimension)
    {
        ArgumentNullException.ThrowIfNull(dimension);
        if (dimension.Line is not { TrueLength: true } line)
            return [];
        var (px, py) = (dimension.X, dimension.Y);
        SheetLine Thin(double ax, double ay, double bx, double by) => new(Guid.Empty, ax, ay, bx, by, true, "dimension");
        SheetLine Arrow(double ax, double ay, double bx, double by) => new(Guid.Empty, ax, ay, bx, by, true, "arrow");
        if (dimension.Label is "radius" or "diameter")
        {
            var (cx, cy) = dimension.Label == "radius" ? (line.FromX, line.FromY) : ((line.FromX + line.ToX) / 2, (line.FromY + line.ToY) / 2);
            var outside = Square(px - cx, py - cy) > Square(line.ToX - cx, line.ToY - cy);
            if (dimension.Label == "radius")
                return [outside ? Arrow(px, py, line.ToX, line.ToY) : Arrow(cx, cy, line.ToX, line.ToY)];
            List<SheetLine> diameter = [Arrow(cx, cy, line.FromX, line.FromY), Arrow(cx, cy, line.ToX, line.ToY)];
            if (outside)
                diameter.Add(Thin(line.ToX, line.ToY, px, py));
            return diameter;
        }

        var length = Math.Sqrt(Square(line.ToX - line.FromX, line.ToY - line.FromY));
        if (length == 0)
            return [];
        var (nx, ny) = (-(line.ToY - line.FromY) / length, (line.ToX - line.FromX) / length);
        var offset = ((px - line.FromX) * nx) + ((py - line.FromY) * ny);
        var (ax, ay) = (line.FromX + (offset * nx), line.FromY + (offset * ny));
        var (bx, by) = (line.ToX + (offset * nx), line.ToY + (offset * ny));
        var (mx, my) = ((ax + bx) / 2, (ay + by) / 2);
        List<SheetLine> strokes = [];
        if (Math.Abs(offset) > Gap)
        {
            var side = offset > 0 ? 1.0 : -1.0;
            strokes.Add(Thin(line.FromX + (side * Gap * nx), line.FromY + (side * Gap * ny), ax + (side * Overrun * nx), ay + (side * Overrun * ny)));
            strokes.Add(Thin(line.ToX + (side * Gap * nx), line.ToY + (side * Gap * ny), bx + (side * Overrun * nx), by + (side * Overrun * ny)));
        }

        strokes.Add(Arrow(mx, my, ax, ay));
        strokes.Add(Arrow(mx, my, bx, by));
        return strokes;
    }

    // Item 6: the place of the text of a dimension with strokes, by the unidirectional method of ISO 129-1: the text stays
    // horizontal; it is TextGap above a dimension line nearer to horizontal, and TextGap left of one nearer to vertical, with its
    // middle at the height of the place. A dimension with no strokes keeps its text centred at its place, as before.
    public static (double X, double Y, string Anchor) TextPlace(SheetDimensionInfo dimension, double textSize)
    {
        ArgumentNullException.ThrowIfNull(dimension);
        if (Strokes(dimension).Count == 0 || dimension.Line is not { } line)
            return (dimension.X, dimension.Y, "middle");
        var (dx, dy) = dimension.Label is "radius" or "diameter" ? (1.0, 0.0) : (line.ToX - line.FromX, line.ToY - line.FromY);
        return Math.Abs(dx) >= Math.Abs(dy)
            ? (dimension.X, dimension.Y + TextGap, "middle")
            : (dimension.X - TextGap, dimension.Y - (textSize / 2), "end");
    }

    // The projection of a point of the design onto the paper of a view, as SheetLayout.Place gives the lines: a point p goes to
    // (X + f (p · Right - cu), Y + f (p · Up - cv)), where f is the scale divided by the length of Right.
    internal readonly struct Paper
    {
        private readonly (double X, double Y, double Z) _right;
        private readonly (double X, double Y, double Z) _up;
        private readonly double _factor;
        private readonly SheetView _view;
        private readonly (double U, double V) _centre;

        public Paper(SheetView view, ViewFrame frame, (double U, double V) centre)
        {
            _view = view;
            _centre = centre;
            _right = frame.Right.ToDoubles();
            _up = frame.Up.ToDoubles();
            TowardEye = frame.TowardEye.ToDoubles();
            _factor = (double)view.ScaleNumerator / view.ScaleDenominator / frame.Length.Value;
        }

        public (double X, double Y, double Z) TowardEye { get; }

        public (double X, double Y) Of(DatumPoint p)
            => (_view.X + (_factor * (Dot(p, _right) - _centre.U)), _view.Y + (_factor * (Dot(p, _up) - _centre.V)));
    }

    private static double Dot(DatumPoint p, (double X, double Y, double Z) d) => (p.X * d.X) + (p.Y * d.Y) + (p.Z * d.Z);

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static (double X, double Y, double Z) Minus(DatumPoint a, DatumPoint b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static double Square(double x, double y) => (x * x) + (y * y);

    // Item 2: a length is true when its edge is across the direction of the view.
    internal static bool Across(DatumPoint start, DatumPoint end, (double X, double Y, double Z) towardEye)
    {
        var d = Minus(end, start);
        var part = Dot(d, towardEye);
        return part * part <= Limit * Dot(d, d) * Dot(towardEye, towardEye);
    }

    // Item 2: a radius is true when the plane of its circle faces the view: the normal of the plane, from two chords of the
    // edge, is along the direction of the view.
    private static bool Faces(EdgeEntry edge, (double X, double Y, double Z) towardEye)
    {
        if (Thirds(edge) is not var (a, b, c))
            return false;
        var normal = Cross(Minus(b, a), Minus(c, b));
        var across = Cross(normal, towardEye);
        return Dot(across, across) <= Limit * Dot(normal, normal) * Dot(towardEye, towardEye);
    }

    // Three points of a circle edge: the start of its first segment and of the segments at one third and at two thirds.
    private static (DatumPoint A, DatumPoint B, DatumPoint C)? Thirds(EdgeEntry edge)
    {
        var count = edge.Segments.Count;
        return count < 3 ? null : (edge.Segments[0].Start, edge.Segments[count / 3].Start, edge.Segments[2 * count / 3].Start);
    }

    // Item 1: the centre of a circle edge, the centre of the circle through three of its points, or null for three points on one
    // line. For a = A - C and b = B - C, the centre is C + ((|a|² b - |b|² a) × (a × b)) / (2 |a × b|²).
    internal static DatumPoint? Centre(EdgeEntry edge)
    {
        if (Thirds(edge) is not var (pa, pb, pc))
            return null;
        var a = Minus(pa, pc);
        var b = Minus(pb, pc);
        var axb = Cross(a, b);
        var size = Dot(axb, axb);
        if (size == 0)
            return null;
        var (aa, bb) = (Dot(a, a), Dot(b, b));
        var t = Cross(((aa * b.X) - (bb * a.X), (aa * b.Y) - (bb * a.Y), (aa * b.Z) - (bb * a.Z)), axb);
        return new DatumPoint(pc.X + (t.X / (2 * size)), pc.Y + (t.Y / (2 * size)), pc.Z + (t.Z / (2 * size)));
    }

    // The two ends of an edge, as the window gives them (EdgeValues.Ends): an edge in one part goes from the start of its first
    // segment to the end of its last; for more parts, the two points of its segments that are farthest apart, with the end nearer
    // to the first start as the start, and the first point of the largest distance for a tie.
    internal static (DatumPoint Start, DatumPoint End) Ends(EdgeEntry edge)
    {
        var (first, last) = (edge.Segments[0].Start, edge.Segments[^1].End);
        if (edge.Parts <= 1)
            return (first, last);
        static double Far(DatumPoint a, DatumPoint b) => Dot(Minus(a, b), Minus(a, b));
        var points = edge.Segments.SelectMany(segment => new[] { segment.Start, segment.End }).ToList();
        DatumPoint Farthest(DatumPoint from)
        {
            var best = points[0];
            foreach (var point in points)
            {
                if (Far(point, from) > Far(best, from))
                    best = point;
            }

            return best;
        }

        var one = Farthest(first);
        var other = Farthest(one);
        return Far(one, first) <= Far(other, first) ? (one, other) : (other, one);
    }

    // The line of a constraint on one line, or on the two points of a line.
    private static Guid? LineOf(SketchRecord sketch, IReadOnlyList<Guid> items) => items switch
    {
        [var line] when sketch.Lines.Any(candidate => candidate.Id == line) => line,
        [var a, var b] => sketch.Lines.FirstOrDefault(line => (line.Start == a && line.End == b) || (line.Start == b && line.End == a))?.Id,
        _ => null,
    };

    private static bool Side(DatumReference face, Guid feature, Guid? item)
        => face.FeatureId == feature && face.Element == "side" && (item is null || face.ItemId == item);

    // True for the edge between the face "end" of an extrude and the side face of the item of its sketch.
    private static bool Pair(EdgeEntry edge, Guid item)
    {
        static bool End(DatumReference face) => face.Element == "end";
        bool SideOf(DatumReference face) => face.Element == "side" && face.ItemId == item;
        return (End(edge.First) && SideOf(edge.Second) && edge.First.FeatureId == edge.Second.FeatureId)
            || (End(edge.Second) && SideOf(edge.First) && edge.First.FeatureId == edge.Second.FeatureId);
    }
}
