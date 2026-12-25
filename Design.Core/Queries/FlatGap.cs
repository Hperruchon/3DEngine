using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0299 item 4 (row B1.2, TASK-0660): the gap between flat faces that look at each other. The heights are measured along the normal of
// one face of the slot, on the area that the faces have in common when a person looks along this normal. Each step uses + - * / and
// Math.Sqrt on doubles, whose rounding is far below the 0.000001 mm of a limit.
internal sealed class FlatGap
{
    // An area in common below this value, in mm2, is a line: two faces side by side share an edge there.
    private const double NoArea = 1e-6;

    private readonly Point _n, _u, _v;

    public Point Normal => _n;

    public FlatGap(Point normal)
    {
        _n = normal;
        var (x, y, z) = (Math.Abs(normal.X), Math.Abs(normal.Y), Math.Abs(normal.Z));
        _u = Point.Unit(normal.Cross(x <= y && x <= z ? new Point(1, 0, 0) : y <= z ? new Point(0, 1, 0) : new Point(0, 0, 1)));
        _v = normal.Cross(_u);
    }

    internal readonly record struct Point(double X, double Y, double Z)
    {
        public static Point Of(Vector3R p) => new(p.X.ToDouble(), p.Y.ToDouble(), p.Z.ToDouble());

        public static Point Unit(Point p)
        {
            var length = Math.Sqrt(p.Dot(p));
            return new Point(p.X / length, p.Y / length, p.Z / length);
        }

        public static Point Middle(List<Point> points) => new(points.Average(point => point.X), points.Average(point => point.Y), points.Average(point => point.Z));

        public double Dot(Point b) => (X * b.X) + (Y * b.Y) + (Z * b.Z);

        public Point Cross(Point b) => new((Y * b.Z) - (Z * b.Y), (Z * b.X) - (X * b.Z), (X * b.Y) - (Y * b.X));

        public Point Less(Point b) => new(X - b.X, Y - b.Y, Z - b.Z);

        public static Point operator -(Point a) => new(-a.X, -a.Y, -a.Z);
    }

    // One flat face, or one polygon: its normal out of the material, and its convex pieces.
    internal sealed record Face(FaceTag Tag, Point Normal, IReadOnlyList<IReadOnlyList<Point>> Pieces)
    {
        public static Face Of(IReadOnlyList<KernelPolygon> polygons)
            => new(polygons[0].Tag, Point.Unit(Point.Of(new NearestPoints.Piece(polygons[0].Vertices).Normal)), [.. polygons.Select(polygon => polygon.Vertices.Select(Point.Of).ToList())]);
    }

    // The lowest and the highest of a height on an area.
    internal readonly record struct Span(double Low, double High)
    {
        public bool Constant => High - Low <= FitTable.OnLimit;

        public double Middle => (Low + High) / 2;
    }

    // The place of a point in the view, and its height.
    public ((double S, double T) At, double Height) Seen(Point point) => ((point.Dot(_u), point.Dot(_v)), point.Dot(_n));

    // True when a place of the view is in one of the areas, or at most 0.000001 mm out of it.
    public static bool Within(IReadOnlyList<IReadOnlyList<(double S, double T)>> areas, (double S, double T) at)
        => areas.Any(area => Enumerable.Range(0, area.Count).All(i =>
        {
            var (a, b) = (area[i], area[(i + 1) % area.Count]);
            var (ds, dt) = (b.S - a.S, b.T - a.T);
            return (ds * (at.T - a.T)) - (dt * (at.S - a.S)) >= -FitTable.OnLimit * Math.Sqrt((ds * ds) + (dt * dt));
        }));

    // The height of the plane of a face over the point (s, t) of the view.
    public double Height(Face face, (double S, double T) at)
    {
        var m = face.Normal;
        return (m.Dot(face.Pieces[0][0]) - (at.S * m.Dot(_u)) - (at.T * m.Dot(_v))) / m.Dot(_n);
    }

    // The convex areas that the faces have in common. Empty when they do not look at each other.
    public IReadOnlyList<IReadOnlyList<(double S, double T)>> Common(params Face[] faces)
    {
        IReadOnlyList<IReadOnlyList<(double S, double T)>> areas = View(faces[0]);
        foreach (var face in faces.Skip(1))
        {
            var pieces = View(face);
            areas = [.. areas.SelectMany(area => pieces.Select(piece => Clip(area, piece))).Where(area => Area(area) > NoArea)];
        }

        return areas;
    }

    public static Span Over(IReadOnlyList<IReadOnlyList<(double S, double T)>> areas, Func<(double S, double T), double> height)
    {
        var values = areas.SelectMany(area => area).Select(height).ToList();
        return new Span(values.Min(), values.Max());
    }

    // Each piece as the view shows it, counter-clockwise.
    private List<IReadOnlyList<(double S, double T)>> View(Face face)
    {
        var list = new List<IReadOnlyList<(double S, double T)>>();
        foreach (var piece in face.Pieces)
        {
            var seen = piece.Select(p => (S: p.Dot(_u), T: p.Dot(_v))).ToList();
            var area = Area(seen);
            if (area < 0)
                seen.Reverse();
            if (Math.Abs(area) > NoArea)
                list.Add(seen);
        }

        return list;
    }

    private static double Area(IReadOnlyList<(double S, double T)> area)
    {
        var sum = 0.0;
        for (var i = 1; i + 1 < area.Count; i++)
            sum += ((area[i].S - area[0].S) * (area[i + 1].T - area[0].T)) - ((area[i].T - area[0].T) * (area[i + 1].S - area[0].S));
        return sum / 2;
    }

    // The part of a convex area that is inside another one.
    private static IReadOnlyList<(double S, double T)> Clip(IReadOnlyList<(double S, double T)> area, IReadOnlyList<(double S, double T)> by)
    {
        if (area.Max(p => p.S) <= by.Min(p => p.S) || by.Max(p => p.S) <= area.Min(p => p.S)
            || area.Max(p => p.T) <= by.Min(p => p.T) || by.Max(p => p.T) <= area.Min(p => p.T))
            return [];
        for (var i = 0; i < by.Count && area.Count > 0; i++)
        {
            var (a, b) = (by[i], by[(i + 1) % by.Count]);
            double Side((double S, double T) p) => ((b.S - a.S) * (p.T - a.T)) - ((b.T - a.T) * (p.S - a.S));
            var kept = new List<(double S, double T)>();
            for (var k = 0; k < area.Count; k++)
            {
                var (p, q) = (area[k], area[(k + 1) % area.Count]);
                var (sp, sq) = (Side(p), Side(q));
                if (sp >= 0)
                    kept.Add(p);
                if ((sp > 0 && sq < 0) || (sp < 0 && sq > 0))
                    kept.Add((p.S + ((q.S - p.S) * sp / (sp - sq)), p.T + ((q.T - p.T) * sp / (sp - sq))));
            }

            area = kept;
        }

        return area;
    }
}
