using Design.Core.Queries;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Exact;

// The walls of a box with one space in it, for its heat (ADR-0828 items 6 and 7). Walls in mm, areas in mm2. IsClosed: each of the six sides has an outside face and an inside face.
internal sealed record BoxWalls(double Thinnest, double Thickest, double SmallArea, double LargeArea, bool IsClosed)
{
    // A round edge or a hole takes a part of a side. A side with less than this part of its rectangle does not count, and two of them are not a box.
    private const double Covered = 0.75;

    // The inside of a side is smaller than its outside. Less than this part is a pocket, and more than the other one is a second wall or a second space.
    private const double InsideLeast = 0.5;
    private const double InsideMost = 1.25;

    private sealed record Flat((double X, double Y, double Z) Normal, double Offset, double Area);

    private sealed record Side(double Outside, double Rectangle, bool HasInside, double Near, double Far);

    // Null: the shape is not a box with one space, so the calculation does not cover it.
    public static BoxWalls? Of(KernelSolid solid)
    {
        var flats = solid.Polygons.Select(Read).ToList();
        if (Axes(flats) is not { } axes)
            return null;
        var points = solid.Polygons.SelectMany(polygon => polygon.Vertices).Select(vertex => vertex.ToDoubles()).ToList();
        var spans = axes.Select(axis => (Low: points.Min(point => Dot(axis, point)), High: points.Max(point => Dot(axis, point)))).ToList();
        var lengths = spans.Select(span => span.High - span.Low).ToList();
        List<Side> sides = [];
        for (var i = 0; i < 3; i++)
        {
            var rectangle = lengths[(i + 1) % 3] * lengths[(i + 2) % 3];
            foreach (var (way, end) in new[] { (axes[i], spans[i].High), (Minus(axes[i]), -spans[i].Low) })
            {
                if (Of(flats, way, end, lengths[i], rectangle) is not { } side)
                    return null;
                sides.Add(side);
            }
        }

        var counted = sides.Where(side => side.Outside >= Covered * side.Rectangle && side.HasInside).ToList();
        if (counted.Count < 5)
            return null;
        // The largest side is against the table. The bosses and the ribs of the outside make the large area larger.
        var whole = sides.Sum(side => side.Rectangle);
        var isPlain = sides.All(side => side.Outside >= side.Rectangle * (1 - 1e-6));
        return new(counted.Min(side => side.Near), counted.Max(side => side.Far), counted.Sum(side => side.Outside) - counted.Max(side => side.Outside),
            isPlain ? whole : Math.Max(whole, LengthTolerance.Area(solid.Polygons)), counted.Count == 6);
    }

    // One side of the box. Null: two walls or two spaces are behind it.
    private static Side? Of(List<Flat> flats, (double X, double Y, double Z) way, double end, double length, double rectangle)
    {
        var outside = 0.0;
        var second = 0.0;
        foreach (var flat in flats.Where(flat => LengthTolerance.Parallel(flat.Normal, way) == LengthTolerance.Direction.Same))
        {
            if (flat.Offset >= end - FitTable.OnLimit)
                outside += flat.Area;
            else
                second += flat.Area;
        }

        if (second > InsideMost * rectangle)
            return null;
        var inside = flats.Where(flat => LengthTolerance.Parallel(flat.Normal, way) == LengthTolerance.Direction.Opposite)
            .Select(flat => (Depth: end + flat.Offset, flat.Area)).Where(flat => flat.Depth < length - FitTable.OnLimit).OrderBy(flat => flat.Depth).ToList();
        // The wall is known where one half of the side has its inside face.
        var sum = 0.0;
        foreach (var (depth, area) in inside)
        {
            sum += area;
            if (sum >= InsideLeast * rectangle)
                return new(outside, rectangle, true, inside[0].Depth, depth);
        }

        return new(outside, rectangle, false, 0, 0);
    }

    // The three directions of the sides: the two largest flat faces at a right angle, and the direction across them.
    private static List<(double X, double Y, double Z)>? Axes(List<Flat> flats)
    {
        var sorted = flats.OrderByDescending(flat => flat.Area).ToList();
        if (sorted.Count == 0 || sorted.Find(flat => Math.Abs(Dot(flat.Normal, sorted[0].Normal)) <= LengthTolerance.Sine) is not { } other)
            return null;
        var (a, b) = (sorted[0].Normal, other.Normal);
        return [a, b, ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X))];
    }

    private static Flat Read(KernelPolygon polygon)
    {
        var (x, y, z) = polygon.Plane.Normal.ToDoubles();
        var length = Math.Sqrt((x * x) + (y * y) + (z * z));
        (double X, double Y, double Z) normal = (x / length, y / length, z / length);
        return new(normal, Dot(normal, polygon.Vertices[0].ToDoubles()), LengthTolerance.Area([polygon]));
    }

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static (double X, double Y, double Z) Minus((double X, double Y, double Z) a) => (-a.X, -a.Y, -a.Z);
}
