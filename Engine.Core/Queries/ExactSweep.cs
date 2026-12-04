using Engine.Kernel;

namespace Engine.Core.Queries;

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
        Visit(a, b, n, span, t =>
        {
            if (best is null || t < best.Value)
                best = t;
        }, ct);
        return best;
    }

    // ADR-0200 item 4: each distance t from 0 to span at which the solid a, moved by t n, touches the solid b, once, from the
    // smallest. Between two of them no vertex crosses a face and no edge crosses an edge.
    public static IReadOnlyList<Rational> Events(KernelSolid a, KernelSolid b, Vector3R n, Rational span, CancellationToken ct)
    {
        var events = new SortedSet<Rational>();
        Visit(a, b, n, span, t => events.Add(t), ct);
        return [.. events];
    }

    // Each event of the sweep, each one from 0 to span; an event can come more than once.
    private static void Visit(KernelSolid a, KernelSolid b, Vector3R n, Rational span, Action<Rational> take, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        static IEnumerable<Vector3R> Corners(KernelSolid solid) => solid.Polygons.SelectMany(polygon => polygon.Vertices).Distinct();
        static IEnumerable<(Vector3R From, Vector3R To)> Edges(KernelSolid solid)
            => solid.Polygons.SelectMany(polygon => polygon.Vertices.Select((v, i) => (v, polygon.Vertices[(i + 1) % polygon.Vertices.Count])));

        var (cornersA, cornersB) = (Corners(a).ToList(), Corners(b).ToList());

        // A vertex v of a meets a face of b: n' · (v + t n) = d'.
        foreach (var face in b.Polygons)
        {
            ct.ThrowIfCancellationRequested();
            var along = face.Plane.Normal.Dot(n);
            if (along.IsZero)
                continue;
            foreach (var v in cornersA)
            {
                var t = (face.Plane.Offset - face.Plane.Normal.Dot(v)) / along;
                if (t.Sign >= 0 && t <= span && Inside(face, v + (n * t)))
                    take(t);
            }
        }

        // A vertex w of b meets a face of a that moves: n' · (w - t n) = d'.
        foreach (var face in a.Polygons)
        {
            ct.ThrowIfCancellationRequested();
            var along = face.Plane.Normal.Dot(n);
            if (along.IsZero)
                continue;
            foreach (var w in cornersB)
            {
                var t = (face.Plane.Normal.Dot(w) - face.Plane.Offset) / along;
                if (t.Sign >= 0 && t <= span && Inside(face, w - (n * t)))
                    take(t);
            }
        }

        // An edge of a meets an edge of b: a0 + s e + t n = b0 + u f, with s and u from 0 to 1. Cramer's rule with the columns
        // e, -f and n; a determinant of zero is an edge parallel to the other or to n, whose first touch is a vertex event above.
        var edgesB = Edges(b).ToList();
        foreach (var (a0, a1) in Edges(a))
        {
            ct.ThrowIfCancellationRequested();
            var e = a1 - a0;
            foreach (var (b0, b1) in edgesB)
            {
                var minusF = b0 - b1;
                var det = e.Dot(minusF.Cross(n));
                if (det.IsZero)
                    continue;
                var r = b0 - a0;
                var t = e.Dot(minusF.Cross(r)) / det;
                if (t.Sign < 0 || t > span)
                    continue;
                var s = r.Dot(minusF.Cross(n)) / det;
                var u = e.Dot(r.Cross(n)) / det;
                if (s.Sign >= 0 && s <= Rational.One && u.Sign >= 0 && u <= Rational.One)
                    take(t);
            }
        }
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
