using Design.Core.Queries;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Exact;

// The walls of a box with one space in it, for its heat (ADR-0828 items 6 and 7). Walls in mm, areas in mm2. SmallArea has the faces of the space, without the one against the table, and LargeArea has each outside face. IsClosed: each of the six sides has an inside face, and nothing goes through its outside face.
internal sealed record BoxWalls(double Thinnest, double Thickest, double SmallArea, double LargeArea, bool IsClosed)
{
    // A round edge or a hole takes a part of a side. A side with less than this part of its rectangle does not count, and two of them are not a box.
    private const double Covered = 0.75;

    // The wall is known where this part of the side has its inside face.
    private const double InsideLeast = 0.5;

    // The faces that look the same way in one space cover it one time. The rim of a lid adds a small part. More is a second wall.
    private const double InsideMost = 1.15;

    // A face in a wall that looks back to the outside closes a pocket, and its air is not the air of the box. The seats of the screws take less than this part of a side.
    private const double PocketMost = 0.02;

    // The middle of the space has no material, so nothing divides it. Only bosses and ribs can be nearer to a wall than this, in mm, or than a quarter of a small space.
    private const double NearWall = 5;

    private sealed record Flat((double X, double Y, double Z) Normal, double Offset, double Area);

    private sealed record Side(double Outside, double Rectangle, bool HasInside, double Near, double Far, double Second, bool HasPocket);

    // Null: the shape is not a box with one space, so the calculation does not cover it.
    public static BoxWalls? Of(KernelSolid solid, CancellationToken ct)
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
                sides.Add(Of(flats, way, end, lengths[i], rectangle));
        }

        var counted = sides.Where(side => side.Outside >= Covered * side.Rectangle && side.HasInside).ToList();
        if (counted.Count < 5 || !IsOneSpace(solid, axes, spans, sides, ct))
            return null;
        // The heat goes straight through the walls behind the faces of the space, at least. The part of a side that is not there takes no heat, and the largest side is against the table.
        var inside = Space(spans, sides);
        List<double> faces = [.. Enumerable.Range(0, 6).Where(i => counted.Contains(sides[i])).Select(i => Math.Max(0, Across(inside, i) - (sides[i].Rectangle - sides[i].Outside)))];
        // The bosses and the ribs of the outside make the large area larger.
        var whole = sides.Sum(side => side.Rectangle);
        var isPlain = sides.All(side => side.Outside >= side.Rectangle * (1 - 1e-6));
        return new(counted.Min(side => side.Near), counted.Max(side => side.Far), faces.Sum() - faces.Max(),
            isPlain ? whole : Math.Max(whole, LengthTolerance.Area(solid.Polygons)), isPlain && counted.Count == 6);
    }

    // The two ends of the space on each axis, from the deepest inside faces.
    private static List<(double Low, double High)> Space(List<(double Low, double High)> spans, List<Side> sides)
        => [.. spans.Select((span, i) => (span.Low + sides[(2 * i) + 1].Far, span.High - sides[2 * i].Far))];

    // The area of the space at one side.
    private static double Across(List<(double Low, double High)> inside, int side)
    {
        var (a, b) = (inside[((side / 2) + 1) % 3], inside[((side / 2) + 2) % 3]);
        return (a.High - a.Low) * (b.High - b.Low);
    }

    private static bool IsOneSpace(KernelSolid solid, List<(double X, double Y, double Z)> axes, List<(double Low, double High)> spans, List<Side> sides, CancellationToken ct)
    {
        var inside = Space(spans, sides);
        List<double> lengths = [.. inside.Select(span => span.High - span.Low)];
        if (lengths.Any(length => length <= FitTable.OnLimit) || sides.Exists(side => side.HasPocket) || Enumerable.Range(0, 6).Any(side => sides[side].Second > InsideMost * Across(inside, side)))
            return false;
        var free = lengths.Select(length => Rational.FromDouble(length - (2 * Math.Min(NearWall, length / 4)))).ToList();
        var centre = inside.Select(span => (span.Low + span.High) / 2).ToList();
        var middle = KernelSolid.Box(Guid.Empty, free[0], free[1], free[2]).Translate(Vector3R.FromDoubles(centre[0], centre[1], centre[2]))
            .Rotate(Exact(axes[0]), Exact(axes[1]), Exact(axes[2]));
        return CheckInterferenceQueryHandler.Boolean(count => PlanarBoolean.Intersect(middle, solid, count, ct), new(CheckInterferenceQueryHandler.WorkLimit)) is (true, null);
    }

    private static Vector3R Exact((double X, double Y, double Z) way) => Vector3R.FromDoubles(way.X, way.Y, way.Z);

    // One side of the box. Second is the area of the faces behind it that look the same way. A pocket has one of them in the wall.
    private static Side Of(List<Flat> flats, (double X, double Y, double Z) way, double end, double length, double rectangle)
    {
        var outside = 0.0;
        List<(double Depth, double Area)> second = [];
        foreach (var flat in flats.Where(flat => LengthTolerance.Parallel(flat.Normal, way) == LengthTolerance.Direction.Same))
        {
            if (flat.Offset >= end - FitTable.OnLimit)
                outside += flat.Area;
            else
                second.Add((end - flat.Offset, flat.Area));
        }

        var inside = flats.Where(flat => LengthTolerance.Parallel(flat.Normal, way) == LengthTolerance.Direction.Opposite)
            .Select(flat => (Depth: end + flat.Offset, flat.Area)).Where(flat => flat.Depth < length - FitTable.OnLimit).OrderBy(flat => flat.Depth).ToList();
        var sum = 0.0;
        foreach (var (depth, area) in inside)
        {
            sum += area;
            if (sum >= InsideLeast * rectangle)
                return new(outside, rectangle, true, inside[0].Depth, depth, second.Sum(flat => flat.Area), second.Where(flat => flat.Depth < depth - FitTable.OnLimit).Sum(flat => flat.Area) > PocketMost * rectangle);
        }

        return new(outside, rectangle, false, 0, 0, second.Sum(flat => flat.Area), false);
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
