using Design.Core.Exact;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0859: a short and shallow overlap that a body meets on its way and leaves again, as a catch does. The way of the body a goes along n past the body
// q. The exact events of the sweep cut the way: between two of them the shape of the overlap keeps its corners, and each corner moves in a line.
internal static class ShallowPassage
{
    // The deepest overlap that the arms of the tool "Held by a catch" take (ADR-0618), in mm.
    internal const double Deepest = 1.125;

    // The longest way with an overlap, in mm: the bump of that tool with its two slopes and the flat side of its hook, with room.
    internal const double Longest = 10;

    private const double Rounding = 1e-6;
    private const long WorkLimit = 100_000;

    // An overlap between two distances of the way. Clear is a distance after it, before the next event. Depth is what must bend, in mm.
    internal sealed record Passage(Rational From, Rational To, Rational Clear, double Depth);

    private readonly record struct Side(bool Moving, bool Up, PlaneR Plane);

    private sealed record Piece(HashSet<Side> Sides, List<KernelPolygon> Facets, bool Thin);

    // What must bend at a place: the body a goes by Depth along Away, or the body q goes the other way.
    private readonly record struct Bend((double X, double Y, double Z) Place, (double X, double Y, double Z) Away, double Depth);

    internal static (CheckAssemblyOrderQueryHandler.Work Sweeps, CheckAssemblyOrderQueryHandler.Work Shares) Budget() => (new(ExactSweep.SweepLimit), new(WorkLimit));

    // The passages of the way from a clear place, in their order, and the first distance where a true obstacle stops it. Null when the work passes its limit.
    // Nothing says which overlap does not count: the rule of the check that asks.
    internal static (List<Passage> Passed, Rational? Stop)? Walk(
        CheckAssemblyOrderQueryHandler.Part a, CheckAssemblyOrderQueryHandler.Part q, Vector3R n, Rational way, Func<KernelSolid, bool> nothing,
        (CheckAssemblyOrderQueryHandler.Work Sweeps, CheckAssemblyOrderQueryHandler.Work Shares) work, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(q);
        ArgumentNullException.ThrowIfNull(nothing);
        var passed = new List<Passage>();
        var (sweeps, shares) = work;
        if (ExactSweep.Events(a.Features, q.Features, n, Rational.Zero, way, sweeps, ct) is not { } events)
            return null;
        List<Rational> ends = [Rational.Zero, .. events.Where(t => t.Sign > 0 && t < way).Distinct().Order(), way];
        var (moving, still) = (a.Tiles.Retagged(tag => new FaceTag(Guid.Empty, "a")), q.Tiles.Retagged(tag => new FaceTag(Guid.Empty, "q")));
        var most = Math.Min(Longest, Math.Min(Extent(a.Tiles.Polygons, n), Extent(q.Tiles.Polygons, n)) / 2) + Rounding;

        bool Common(Rational t, out KernelSolid? common)
        {
            common = null;
            if (!CheckAssemblyOrderQueryHandler.Share(a.Low + (n * t), a.High + (n * t), q.Low, q.High))
                return true;
            if (!shares.Add(1 + a.Features.Pairs(n * t, q.Features)))
                return false;
            common = PlanarBoolean.Intersect(moving.Translate(n * t), still, ct);
            return true;
        }

        var (enters, ask) = (Rational.Zero, true);
        Rational? open = null;
        var depth = 0.0;
        for (var i = 0; i + 1 < ends.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var (low, high) = (ends[i], ends[i + 1]);
            if (open is null && high <= enters)
                continue;
            var middle = CheckAssemblyOrderQueryHandler.Place(low, high);
            if (!Common(middle, out var common))
                return null;
            if (common is null || nothing(common))
            {
                if (open is { } from)
                    (passed, ask) = ([.. passed, new Passage(from, low, middle, depth)], true);
                (open, depth) = (null, 0);
                // ADR-0611 item 3: from a clear place, nothing goes in before the entry, so the way until there needs no look.
                if (ask)
                {
                    var (entry, within) = ExactSweep.Entry(ExactSweep.Features.Of(a.Tiles.Translate(n * middle)), q.Features, n, way - middle, sweeps, ct);
                    if (entry is null)
                        return within ? (passed, null) : null;
                    (enters, ask) = (middle + entry.Distance, false);
                }

                continue;
            }

            open ??= low;
            if (i == 0 || (high - open.Value).ToDouble() > most)
                return (passed, open);
            var near = (high - low) / new Rational(1L << 30, 1);
            var (first, last) = (Short(low + near, low, high), Short(high - near, low, high));
            if (!Common(first, out var early) || !Common(last, out var late))
                return null;
            if (Beside(Pieces(early, first, n), Pieces(common, middle, n), Pieces(late, last, n), n) is not { } bends || Squeezed(bends, a.Tiles, (n * middle).ToDoubles(), q.Tiles))
                return (passed, open);
            depth = bends.Select(bend => bend.Depth).Append(depth).Max();
        }

        return (passed, open);
    }

    // The bends that free the overlap between two events, or null when no bend across the way does. The pieces with the same faces are one shape that changes
    // with the way. One direction must have all the faces of one side from one body and all the faces of the other side from the other body: then each line along
    // it goes in by the one body and out by the other, and a move of its length parts them. The corners move in lines, so the longest line grows to one end.
    private static List<Bend>? Beside(List<Piece> first, List<Piece> middle, List<Piece> last, Vector3R n)
    {
        var way = Unit(n);
        var bends = new List<Bend>();
        List<Piece> all = [.. first, .. middle, .. last];
        while (all.Count > 0)
        {
            var sides = all[0].Sides;
            var shape = all.FindAll(piece => piece.Sides.SetEquals(sides));
            all.RemoveAll(piece => piece.Sides.SetEquals(sides));
            if (shape.TrueForAll(piece => piece.Thin))
                continue;
            if (!first.Exists(shape.Contains) || !last.Exists(shape.Contains))
                return null;
            var normals = sides.Select(side => (side.Moving, Normal: Unit(side.Up ? side.Plane.Normal : -side.Plane.Normal))).ToList();
            (double Extent, (double X, double Y, double Z) Away)? least = null;
            foreach (var (_, normal) in normals)
            {
                var along = Dot(normal, way);
                var across = (X: normal.X - (along * way.X), Y: normal.Y - (along * way.Y), Z: normal.Z - (along * way.Z));
                var length = Math.Sqrt(Dot(across, across));
                if (length <= Rounding)
                    continue;
                across = (across.X / length, across.Y / length, across.Z / length);
                bool One(int sign, bool body) => normals.TrueForAll(side => Dot(side.Normal, across) * sign <= Rounding || side.Moving == body);
                var back = One(1, true) && One(-1, false);
                if (!back && !(One(1, false) && One(-1, true)))
                    continue;
                var extent = shape.Max(piece => Extent(piece.Facets, across));
                if (least is null || extent < least.Value.Extent)
                    least = (extent, back ? (-across.X, -across.Y, -across.Z) : across);
            }

            if (least is not { } bend || !(bend.Extent <= Deepest + Rounding))
                return null;
            bends.AddRange(shape.Where(middle.Contains).Select(piece => new Bend(Centre(piece.Facets), bend.Away, bend.Extent)));
        }

        return bends;
    }

    // Two overlaps press the body between them from two sides. It has room to bend only when the line from one to the other finds as much air in that body as
    // the two bends take, as the slits beside an arm give.
    private static bool Squeezed(List<Bend> bends, KernelSolid moving, (double X, double Y, double Z) offset, KernelSolid still)
    {
        foreach (var (one, i) in bends.Select((bend, i) => (bend, i)))
        {
            foreach (var other in bends.Skip(i + 1))
            {
                var line = Minus(other.Place, one.Place);
                var (toward, back) = (Dot(line, one.Away), Dot(line, other.Away));
                if (!(toward > 0 && back < 0) && !(toward < 0 && back > 0))
                    continue;
                var air = toward > 0 ? Air(moving, Minus(one.Place, offset), line) : Air(still, one.Place, line);
                if (!(air >= one.Depth + other.Depth - Rounding))
                    return true;
            }
        }

        return false;
    }

    // The length without material on a line that starts and ends in the solid: each face where it goes in counts plus, each face where it goes out minus.
    private static double Air(KernelSolid solid, (double X, double Y, double Z) from, (double X, double Y, double Z) line)
    {
        var air = 0.0;
        foreach (var face in solid.Polygons)
        {
            var normal = Unit(face.Plane.Normal);
            var points = face.Vertices.Select(vertex => Minus(vertex.ToDoubles(), from)).ToList();
            var speed = Dot(line, normal);
            var at = Dot(points[0], normal) / speed;
            if (!(at > 0 && at < 1))
                continue;
            var hit = (X: line.X * at, Y: line.Y * at, Z: line.Z * at);
            if (points.Select((p, i) => Dot(Cross(Minus(points[(i + 1) % points.Count], p), Minus(hit, p)), normal)).All(side => side > 0))
                air -= Math.Sign(speed) * at;
        }

        return air * Math.Sqrt(Dot(line, line));
    }

    // The middle of the corners, a little beside it: a line between two such places then does not run along the edge of two faces.
    private static (double X, double Y, double Z) Centre(List<KernelPolygon> facets)
    {
        var corners = facets.SelectMany(facet => facet.Vertices).Select(vertex => vertex.ToDoubles()).Distinct().ToList();
        return (corners.Average(p => p.X) + 1.3e-5, corners.Average(p => p.Y) + 1.7e-5, corners.Average(p => p.Z) + 2.3e-5);
    }

    // The parts of the overlap that do not touch each other. Two facets with boxes that touch count as one part, so a part is never cut in two.
    private static List<Piece> Pieces(KernelSolid? common, Rational t, Vector3R n)
    {
        var pieces = new List<(Vector3R Low, Vector3R High, List<KernelPolygon> Facets)>();
        foreach (var facet in common?.Polygons ?? [])
        {
            var points = facet.Vertices;
            var low = new Vector3R(points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z));
            var high = new Vector3R(points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z));
            List<KernelPolygon> facets = [facet];
            // The larger box can touch a part that the smaller one did not, so the search starts again.
            while (pieces.FindIndex(piece => Meets(piece.Low, piece.High, low, high)) is >= 0 and var at)
            {
                var other = pieces[at];
                pieces.RemoveAt(at);
                low = new Vector3R(Least(low.X, other.Low.X), Least(low.Y, other.Low.Y), Least(low.Z, other.Low.Z));
                high = new Vector3R(Most(high.X, other.High.X), Most(high.Y, other.High.Y), Most(high.Z, other.High.Z));
                facets.AddRange(other.Facets);
            }

            pieces.Add((low, high, facets));
        }

        return pieces.ConvertAll(piece => new Piece([.. piece.Facets.Select(Of)], piece.Facets, 2 * Volume(piece.Facets) <= LengthTolerance.Length * LengthTolerance.Area(piece.Facets)));

        // The face of a facet, in the place that its own body has at the start of the way.
        Side Of(KernelPolygon facet)
        {
            var (moving, plane) = (facet.Tag.Element == "a", facet.Plane);
            var home = (moving ? new PlaneR(plane.Normal, plane.Offset - (plane.Normal.Dot(n) * t)) : plane).Canonical();
            return new Side(moving, home.Normal.Dot(plane.Normal).Sign > 0, home);
        }
    }

    private static bool Meets(Vector3R lowA, Vector3R highA, Vector3R lowB, Vector3R highB)
        => lowA.X <= highB.X && lowB.X <= highA.X && lowA.Y <= highB.Y && lowB.Y <= highA.Y && lowA.Z <= highB.Z && lowB.Z <= highA.Z;

    private static Rational Least(Rational a, Rational b) => a < b ? a : b;

    private static Rational Most(Rational a, Rational b) => a > b ? a : b;

    // The volume in mm³ of the shape that the facets close, from one of its corners.
    private static double Volume(List<KernelPolygon> facets)
    {
        var from = facets[0].Vertices[0];
        var six = Rational.Zero;
        foreach (var facet in facets)
        {
            for (var i = 1; i + 1 < facet.Vertices.Count; i++)
                six += (facet.Vertices[0] - from).Dot((facet.Vertices[i] - from).Cross(facet.Vertices[i + 1] - from));
        }

        return Math.Abs(six.ToDouble()) / 6;
    }

    private static double Extent(IEnumerable<KernelPolygon> facets, Vector3R along) => Extent(facets, Unit(along));

    private static double Extent(IEnumerable<KernelPolygon> facets, (double X, double Y, double Z) along)
    {
        var (low, high) = (double.PositiveInfinity, double.NegativeInfinity);
        foreach (var vertex in facets.SelectMany(facet => facet.Vertices))
        {
            var place = Dot(vertex.ToDoubles(), along);
            (low, high) = (Math.Min(low, place), Math.Max(high, place));
        }

        return high - low;
    }

    // The nearest double when it is between the two distances: an exact place has long numbers.
    private static Rational Short(Rational place, Rational low, Rational high)
        => Rational.FromDouble(place.ToDouble()) is var near && near > low && near < high ? near : place;

    private static (double X, double Y, double Z) Unit(Vector3R v)
    {
        var (x, y, z) = v.ToDoubles();
        var length = Math.Sqrt((x * x) + (y * y) + (z * z));
        return (x / length, y / length, z / length);
    }

    private static (double X, double Y, double Z) Minus((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
