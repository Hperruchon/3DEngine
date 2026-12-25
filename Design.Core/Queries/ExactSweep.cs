using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0196 items 2 and 3 (phase K12b, TASK-0491): the exact sweep of one solid along a direction past another solid. ADR-0200
// item 4 (phase K19, TASK-0499) moved it here from CheckTravelQueryHandler with no change, so the travel of a slider and the order
// of assembly read one sweep. Two polyhedra first touch at a vertex of the one on a face of the other, or at an edge of the one on
// an edge of the other, so each distance of a touch is the root of one linear equation in rational numbers. The caller keeps its
// own rule for a pair that touches at the distance zero.
internal static class ExactSweep
{
    // ADR-0206 item 6 (phase K24, TASK-0493): the most tests of the sweeps of one query, and of the intersections of the order of
    // assembly, as products of the counts of the pieces (ADR-0196 item 3, ADR-0200 item 5). It keeps the value of the limit of the
    // pair check until TASK-0493; the new count of the pair check (ADR-0206 item 3) does not count a sweep.
    internal const long SweepLimit = 100_000;

    // ADR-0611 item 2: the tests of two boxes that count as one test of the work.
    internal const long BoxTests = 1_000;

    // ADR-0196 item 3: the count of the tests of one pair, for the limit of the work.
    public static long Work(KernelSolid a, KernelSolid b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        long Vertices(KernelSolid s) => s.Polygons.Sum(polygon => (long)polygon.Vertices.Count);
        return (Vertices(a) * b.Polygons.Count) + (Vertices(b) * a.Polygons.Count) + (Vertices(a) * Vertices(b));
    }

    // ADR-0196 item 2: the smallest distance t from 0 to span at which the solid a, moved by t n, touches the solid b, or null.
    public static Rational? First(KernelSolid a, KernelSolid b, Vector3R n, Rational span, CancellationToken ct)
    {
        Rational? best = null;
        Visit(Features.Of(a), Features.Of(b), n, Rational.Zero, span, t =>
        {
            if (best is null || t < best.Value)
                best = t;
        }, null, ct);
        return best;
    }

    // ADR-0200 item 4: each distance t of the way at which the solid a, moved by t n, touches the solid b, once, from the
    // smallest. Between two of them no vertex crosses a face and no edge crosses an edge. Null when the count passes the limit of the work.
    public static IReadOnlyCollection<Rational>? Events(Features a, Features b, Vector3R n, Rational from, Rational to, CheckAssemblyOrderQueryHandler.Work work, CancellationToken ct)
    {
        var events = new SortedSet<Rational>();
        return Visit(a, b, n, from, to, t => events.Add(t), work, ct) ? events : null;
    }

    // ADR-0611 item 2: an exact box in doubles. Each side is rounded away from the box, so two boxes that do not meet hold no touch.
    internal readonly record struct Box(double LowX, double LowY, double LowZ, double HighX, double HighY, double HighZ)
    {
        public static Box Of(IEnumerable<Vector3R> points)
        {
            var box = new Box(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity, double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity);
            foreach (var point in points)
            {
                var (x, y, z) = (point.X.ToDouble(), point.Y.ToDouble(), point.Z.ToDouble());
                box = new Box(Math.Min(box.LowX, x), Math.Min(box.LowY, y), Math.Min(box.LowZ, z), Math.Max(box.HighX, x), Math.Max(box.HighY, y), Math.Max(box.HighZ, z));
            }

            return box.Wider();
        }

        // The box of each place of this box on the way from 0 to the offset.
        public Box Swept(in Shift by) => new Box(
            LowX + Math.Min(0, by.LowX), LowY + Math.Min(0, by.LowY), LowZ + Math.Min(0, by.LowZ),
            HighX + Math.Max(0, by.HighX), HighY + Math.Max(0, by.HighY), HighZ + Math.Max(0, by.HighZ)).Wider();

        // The box of this box moved by the offset.
        public Box Moved(in Shift by) => new Box(LowX + by.LowX, LowY + by.LowY, LowZ + by.LowZ, HighX + by.HighX, HighY + by.HighY, HighZ + by.HighZ).Wider();

        public bool Meets(in Box other)
            => LowX <= other.HighX && other.LowX <= HighX && LowY <= other.HighY && other.LowY <= HighY && LowZ <= other.HighZ && other.LowZ <= HighZ;

        private Box Wider() => new(
            Math.BitDecrement(LowX), Math.BitDecrement(LowY), Math.BitDecrement(LowZ), Math.BitIncrement(HighX), Math.BitIncrement(HighY), Math.BitIncrement(HighZ));
    }

    // An offset in doubles, with a double below and a double above each value.
    internal readonly record struct Shift(double LowX, double LowY, double LowZ, double HighX, double HighY, double HighZ)
    {
        public static Shift Of(Vector3R offset)
        {
            var (x, y, z) = (offset.X.ToDouble(), offset.Y.ToDouble(), offset.Z.ToDouble());
            return new Shift(Math.BitDecrement(x), Math.BitDecrement(y), Math.BitDecrement(z), Math.BitIncrement(x), Math.BitIncrement(y), Math.BitIncrement(z));
        }
    }

    // ADR-0611 items 1 and 2: the faces, the corners and the edges of one solid, each with its box.
    internal sealed record Features(
        IReadOnlyList<(KernelPolygon Polygon, Box Box)> Faces,
        IReadOnlyList<(Vector3R Point, Box Box)> Corners,
        IReadOnlyList<(Vector3R From, Vector3R To, Box Box)> Edges)
    {
        // The box of the whole solid.
        public Box Whole { get; } = Box.Of(Corners.Select(corner => corner.Point));

        public static Features Of(KernelSolid solid)
        {
            ArgumentNullException.ThrowIfNull(solid);
            // Each edge comes one time, with the direction of its first tile.
            var edges = new HashSet<(Vector3R From, Vector3R To)>();
            foreach (var corners in solid.Polygons.Select(polygon => polygon.Vertices))
            {
                for (var i = 0; i < corners.Count; i++)
                {
                    if (corners[(i + 1) % corners.Count] is var to && !edges.Contains((to, corners[i])))
                        edges.Add((corners[i], to));
                }
            }

            return new Features(
                [.. solid.Polygons.Select(polygon => (polygon, Box.Of(polygon.Vertices)))],
                [.. solid.Polygons.SelectMany(polygon => polygon.Vertices).Distinct().Select(point => (point, Box.Of([point])))],
                [.. edges.Select(edge => (edge.From, edge.To, Box.Of([edge.From, edge.To])))]);
        }

        // ADR-0611 item 4: the count of the pairs of tiles that can meet when this solid is moved by the offset.
        public long Pairs(Vector3R offset, Features other)
        {
            var pairs = 0L;
            var by = Shift.Of(offset);
            foreach (var (_, box) in Faces)
            {
                var moved = box.Moved(by);
                foreach (var (_, still) in other.Faces)
                    pairs += moved.Meets(still) ? 1 : 0;
            }

            return pairs;
        }
    }

    // ADR-0611 item 3: where a goes into b first: the distance, the tile of a that goes in, the tile of b through which it goes, and the piece of this
    // tile of b that is in the column of the tile of a and that is not behind it at the start.
    internal sealed record Way(Rational Distance, KernelPolygon Front, KernelPolygon Face, IReadOnlyList<Vector3R> Piece)
    {
        // The way from the tile of a to the point of the tile of b.
        public static Rational To(Vector3R point, KernelPolygon front, Vector3R n) => (front.Plane.Normal.Dot(point) - front.Plane.Offset) / front.Plane.Normal.Dot(n);

        // A volume that a, moved by the distance t along n, shares with b for sure, or zero when this short test does not prove one. It is the body
        // between the piece and the moved tile of a. When no tile of the two solids goes through this body, all of it is in the two.
        public Rational Shared(Features a, Features b, Vector3R n, Rational t)
        {
            var floor = Kept(Piece, w => t - To(w, Front, n));
            if (floor.Count < 3)
                return Rational.Zero;
            var top = floor.Select(w => w + (n * (t - To(w, Front, n)))).ToArray();
            var box = Box.Of([.. floor, .. top]);
            var walls = floor.Select((corner, i) => (Corner: corner, In: (floor[(i + 1) % floor.Count] - corner).Cross(n))).ToArray();
            bool Crosses(IReadOnlyList<Vector3R> tile)
            {
                tile = Kept(Kept(tile, w => Face.Plane.Offset - Face.Plane.Normal.Dot(w)), w => t - To(w, Front, n));
                foreach (var (corner, inward) in walls)
                    tile = tile.Count == 0 ? tile : Kept(tile, w => inward.Dot(w - corner));
                return tile.Count > 0;
            }

            var offset = n * t;
            var by = Shift.Of(offset);
            if (b.Faces.Any(face => face.Box.Meets(box) && Crosses(face.Polygon.Vertices))
                || a.Faces.Any(face => face.Box.Moved(by).Meets(box) && Crosses([.. face.Polygon.Vertices.Select(v => v + offset)])))
                return Rational.Zero;
            var volume = Rational.Zero;
            for (var i = 1; i + 1 < floor.Count; i++)
            {
                var across = -(floor[i] - floor[0]).Cross(floor[i + 1] - floor[0]).Dot(n);
                volume += across * ((Rational)3 * t - To(floor[0], Front, n) - To(floor[i], Front, n) - To(floor[i + 1], Front, n));
            }

            return volume / (Rational)6;
        }
    }

    // ADR-0611 item 3: the smallest distance after which a piece of a face of a, on its way along n, is inside b, or null when no piece goes in before the
    // span. A point goes into b through a face of b that looks against the way, and it is on a face of a that looks along it. So the tile of b is cut
    // to the column of the tile of a; the smallest distance of a corner of this piece is the entry of the pair. A piece with no area across the
    // way is a touch. What a and b share at the distance 0 is not here. Within is false when the count passes the limit of the work.
    public static (Way? First, bool Within) Entry(Features a, Features b, Vector3R n, Rational span, CheckAssemblyOrderQueryHandler.Work work, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ArgumentNullException.ThrowIfNull(work);
        var against = b.Faces.Where(face => face.Polygon.Plane.Normal.Dot(n).Sign < 0).ToArray();
        // A short part of the way comes first: an entry in it is the smallest one, and the faces that are farther away need no test.
        foreach (var part in new[] { 1_024, 32, 1 })
        {
            var (first, within) = EntryOn(a, against, n, span / (Rational)part, work, ct);
            if (first is not null || !within)
                return (first, within);
        }

        return (null, true);
    }

    private static (Way? First, bool Within) EntryOn(
        Features a, (KernelPolygon Polygon, Box Box)[] against, Vector3R n, Rational span, CheckAssemblyOrderQueryHandler.Work work, CancellationToken ct)
    {
        var way = Shift.Of(n * span);
        Way? best = null;
        var size = Rational.Zero;
        var whole = a.Whole.Swept(way);
        var near = against.Where(face => face.Box.Meets(whole)).ToArray();
        foreach (var (front, box) in a.Faces)
        {
            ct.ThrowIfCancellationRequested();
            if (front.Plane.Normal.Dot(n).Sign <= 0)
                continue;
            if (!work.Add(1 + (near.Length / BoxTests)))
                return (null, false);
            var swept = box.Swept(way);
            var sides = front.Vertices.Select((corner, i) => (Corner: corner, In: n.Cross(front.Vertices[(i + 1) % front.Vertices.Count] - corner))).ToArray();
            foreach (var (face, other) in near)
            {
                if (!swept.Meets(other))
                    continue;
                if (!work.Add(1))
                    return (null, false);
                IReadOnlyList<Vector3R> piece = face.Vertices;
                foreach (var (corner, inward) in sides)
                {
                    piece = Kept(piece, w => inward.Dot(w - corner));
                    if (piece.Count == 0)
                        break;
                }

                // A tile of a that lies on the tile of b goes in at the distance 0.
                piece = Kept(piece.All(w => Way.To(w, front, n).IsZero) ? piece : Kept(piece, w => Way.To(w, front, n)), w => span - Way.To(w, front, n));
                if (piece.Count == 0)
                    continue;
                // Of the pieces with the smallest distance, the largest one stays: it is the one that shows a shared volume best.
                var first = piece.Min(w => Way.To(w, front, n));
                if (best is not null && first > best.Distance)
                    continue;
                var across = -Enumerable.Range(1, piece.Count - 2).Aggregate(Rational.Zero, (sum, i) => sum + (piece[i] - piece[0]).Cross(piece[i + 1] - piece[0]).Dot(n));
                if (best is null || first < best.Distance || across > size)
                    (best, size) = (new Way(first, front, face, piece), across);
            }
        }

        return (best, true);
    }

    // True when a tile goes through the inside of the convex solid.
    internal static bool Crosses(KernelSolid convex, Features other)
    {
        ArgumentNullException.ThrowIfNull(convex);
        ArgumentNullException.ThrowIfNull(other);
        var box = Box.Of(convex.Polygons.SelectMany(polygon => polygon.Vertices));
        return other.Faces.Any(face => face.Box.Meets(box)
            && convex.Polygons.Aggregate((IReadOnlyList<Vector3R>)face.Polygon.Vertices, (tile, wall) => tile.Count == 0 ? tile : Kept(tile, w => wall.Plane.Offset - wall.Plane.Normal.Dot(w))).Count > 0);
    }

    // The part of a convex piece where the linear value is not negative, or nothing when the value is positive at no point of it.
    private static IReadOnlyList<Vector3R> Kept(IReadOnlyList<Vector3R> piece, Func<Vector3R, Rational> value)
    {
        var values = piece.Select(value).ToArray();
        if (!values.Any(v => v.Sign > 0))
            return [];
        if (values.All(v => v.Sign >= 0))
            return piece;
        var kept = new List<Vector3R>(piece.Count + 1);
        for (var i = 0; i < piece.Count; i++)
        {
            var next = (i + 1) % piece.Count;
            if (values[i].Sign >= 0)
                kept.Add(piece[i]);
            if (values[i].Sign * values[next].Sign < 0)
                kept.Add(piece[i] + ((piece[next] - piece[i]) * (values[i] / (values[i] - values[next]))));
        }

        return kept;
    }

    // Each event of the sweep, each one of the way; an event can come more than once. ADR-0611 item 2: only a pair whose boxes meet on the way gets the
    // exact test. The work counts these pairs, and BoxTests tests of two boxes as one. False when the count passes the limit.
    private static bool Visit(Features a, Features b, Vector3R n, Rational from, Rational to, Action<Rational> take, CheckAssemblyOrderQueryHandler.Work? work, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        var (start, way) = (Shift.Of(n * from), Shift.Of(n * (to - from)));
        // Only what is near the other solid on the way comes into the pairs.
        Box On(Box box) => box.Moved(start).Swept(way);
        var whole = On(a.Whole);
        var points = a.Corners.Select(corner => (corner.Point, Box: On(corner.Box))).Where(corner => corner.Box.Meets(b.Whole)).ToArray();
        var corners = b.Corners.Where(corner => corner.Box.Meets(whole)).ToArray();
        var fronts = a.Faces.Select(face => (face.Polygon, Box: On(face.Box))).Where(face => face.Box.Meets(b.Whole)).ToArray();
        var faces = b.Faces.Where(face => face.Box.Meets(whole)).ToArray();
        var edges = a.Edges.Select(edge => (edge.From, edge.To, Box: On(edge.Box))).Where(edge => edge.Box.Meets(b.Whole)).ToArray();
        var others = b.Edges.Where(edge => edge.Box.Meets(whole)).ToArray();
        var boxes = (points.Length * (long)faces.Length) + (corners.Length * (long)fronts.Length) + (edges.Length * (long)others.Length);
        if (work?.Add(boxes / BoxTests) == false)
            return false;

        // A vertex v of a meets a face of b: n' · (v + t n) = d'.
        foreach (var (face, box) in faces)
        {
            ct.ThrowIfCancellationRequested();
            var along = face.Plane.Normal.Dot(n);
            if (along.IsZero)
                continue;
            foreach (var (v, swept) in points)
            {
                if (!swept.Meets(box))
                    continue;
                if (work?.Add(1) == false)
                    return false;
                var t = (face.Plane.Offset - face.Plane.Normal.Dot(v)) / along;
                if (t >= from && t <= to && Inside(face, v + (n * t)))
                    take(t);
            }
        }

        // A vertex w of b meets a face of a that moves: n' · (w - t n) = d'.
        foreach (var (face, swept) in fronts)
        {
            ct.ThrowIfCancellationRequested();
            var along = face.Plane.Normal.Dot(n);
            if (along.IsZero)
                continue;
            foreach (var (w, corner) in corners)
            {
                if (!swept.Meets(corner))
                    continue;
                if (work?.Add(1) == false)
                    return false;
                var t = (face.Plane.Normal.Dot(w) - face.Plane.Offset) / along;
                if (t >= from && t <= to && Inside(face, w - (n * t)))
                    take(t);
            }
        }

        // An edge of a meets an edge of b: a0 + s e + t n = b0 + u f, with s and u from 0 to 1. Cramer's rule with the columns
        // e, -f and n; a determinant of zero is an edge parallel to the other or to n, whose first touch is a vertex event above.
        foreach (var (a0, a1, swept) in edges)
        {
            ct.ThrowIfCancellationRequested();
            var e = a1 - a0;
            foreach (var (b0, b1, other) in others)
            {
                if (!swept.Meets(other))
                    continue;
                if (work?.Add(1) == false)
                    return false;
                var minusF = b0 - b1;
                var det = e.Dot(minusF.Cross(n));
                if (det.IsZero)
                    continue;
                var r = b0 - a0;
                var t = e.Dot(minusF.Cross(r)) / det;
                if (t < from || t > to)
                    continue;
                var s = r.Dot(minusF.Cross(n)) / det;
                var u = e.Dot(r.Cross(n)) / det;
                if (s.Sign >= 0 && s <= Rational.One && u.Sign >= 0 && u <= Rational.One)
                    take(t);
            }
        }

        return true;
    }

    // True when the point p of the plane of the convex polygon is in it or on its border.
    private static bool Inside(KernelPolygon polygon, Vector3R p)
    {
        var (positive, negative) = (false, false);
        var vertices = polygon.Vertices;
        for (var i = 0; i < vertices.Count; i++)
        {
            var side = (vertices[(i + 1) % vertices.Count] - vertices[i]).Cross(p - vertices[i]).Dot(polygon.Plane.Normal).Sign;
            positive |= side > 0;
            negative |= side < 0;
            if (positive && negative)
                return false;
        }

        return true;
    }
}
