using Engine.Kernel;

namespace Engine.Core.Queries;

// ADR-0210 (phase K27, TASK-0516): the class of a pair with a mesh body with no exact intersection. Each step uses + - * / and
// comparisons on exact rationals, so each platform gives the same answer. Each test counts in the work of the check
// (ADR-0210 item 5): a test of two boxes of the trees is 1, with the boxes of the pieces of two leaves, at most 4 × 4; a test of
// two pieces is the product of the counts of their vertices, and a test of a point and a piece is the count of its vertices.
internal static class MeshCrossings
{
    // The answer of a search: Found, None, or Over when the work passed its limit.
    internal enum Outcome
    {
        None,
        Found,
        Over,
    }

    // ADR-0210 item 2: evidence of an overlap between the boundaries of two closed solids. A piece is a convex polygon of the
    // boundary, with its vertices counter-clockwise about its Newell normal, which points out of its solid. Two kinds of
    // evidence each give a volume above zero:
    // - an edge of a piece of one side goes from one side of the plane of a piece of the other side to its other side, through
    //   a point strictly inside that piece: near that point the other solid is a half-space, and the edge, on the boundary of
    //   its solid, enters it;
    // - two pieces in one plane with normals in the same direction share an area: near a point inside both, the two solids are
    //   the same half-space.
    // The walk visits each pair of nodes whose closed boxes meet, the left child first, and stops at the first evidence.
    internal static Outcome Evidence(NearestPoints.Tree a, NearestPoints.Tree b, NearestPoints.WorkCount work, CancellationToken cancel)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ArgumentNullException.ThrowIfNull(work);
        if (a.Nodes.Count == 0 || b.Nodes.Count == 0)
            return Outcome.None;
        var stack = new Stack<(int A, int B)>();
        stack.Push((0, 0));
        while (stack.Count > 0)
        {
            cancel.ThrowIfCancellationRequested();
            var (i, j) = stack.Pop();
            var (x, y) = (a.Nodes[i], b.Nodes[j]);
            if (work.Add(1))
                return Outcome.Over;
            if (!NearestPoints.Gap(x.Low, x.High, y.Low, y.High).IsZero)
                continue;
            if (x.Leaf && y.Leaf)
            {
                for (var m = x.Start; m < x.Start + x.Count; m++)
                {
                    var p = a.Pieces[a.Order[m]];
                    for (var n = y.Start; n < y.Start + y.Count; n++)
                    {
                        var q = b.Pieces[b.Order[n]];
                        if (!p.IsPolygon || !q.IsPolygon || !NearestPoints.BoxGap(p, q).IsZero)
                            continue;
                        if (work.Add((long)p.Vertices.Count * q.Vertices.Count))
                            return Outcome.Over;
                        if (Pierces(p, q) || Pierces(q, p) || SameSide(p, q))
                            return Outcome.Found;
                    }
                }

                continue;
            }

            // The larger node opens; a leaf does not. The right child goes on the stack first, so the left child comes first.
            var openA = !x.Leaf && (y.Leaf || x.Count >= y.Count);
            stack.Push(openA ? (x.Right, j) : (i, y.Right));
            stack.Push(openA ? (x.Left, j) : (i, y.Left));
        }

        return Outcome.None;
    }

    // True when an edge of the piece edges goes through a point strictly inside the polygon: its two ends are strictly on the
    // two sides of the plane of the polygon.
    internal static bool Pierces(NearestPoints.Piece edges, NearestPoints.Piece polygon)
    {
        var n = polygon.Normal;
        var offset = n.Dot(polygon.Vertices[0]);
        var count = edges.Vertices.Count;
        for (var k = 0; k < count; k++)
        {
            var (u, v) = (edges.Vertices[k], edges.Vertices[(k + 1) % count]);
            var (su, sv) = (n.Dot(u) - offset, n.Dot(v) - offset);
            if (su.Sign * sv.Sign >= 0)
                continue;
            if (StrictlyInside(polygon, u + ((v - u) * (su / (su - sv)))))
                return true;
        }

        return false;
    }

    // True when two polygons are in one plane, their normals point in the same direction, and they share an area. Two convex
    // polygons of one plane share no area when an edge of one has each vertex of the other on its outer side or on its line.
    internal static bool SameSide(NearestPoints.Piece p, NearestPoints.Piece q)
    {
        var n = p.Normal;
        var offset = n.Dot(p.Vertices[0]);
        if (n.Dot(q.Normal).Sign <= 0 || q.Vertices.Any(w => !(n.Dot(w) - offset).IsZero))
            return false;
        return !Separates(p, q, n) && !Separates(q, p, n);
    }

    // True when an edge of the polygon edges has each vertex of the polygon other on its outer side or on its line, seen from
    // the side to which the normal n points.
    private static bool Separates(NearestPoints.Piece edges, NearestPoints.Piece other, Vector3R n)
    {
        var count = edges.Vertices.Count;
        for (var k = 0; k < count; k++)
        {
            var (v, w) = (edges.Vertices[k], edges.Vertices[(k + 1) % count]);
            if (other.Vertices.All(point => (w - v).Cross(point - v).Dot(n).Sign <= 0))
                return true;
        }

        return false;
    }

    // True when a point of the plane of a convex polygon is strictly inside it: strictly on the left of each side, seen from the
    // side to which the Newell normal points.
    private static bool StrictlyInside(NearestPoints.Piece polygon, Vector3R q)
    {
        var count = polygon.Vertices.Count;
        for (var k = 0; k < count; k++)
        {
            var (v, w) = (polygon.Vertices[k], polygon.Vertices[(k + 1) % count]);
            if ((w - v).Cross(q - v).Dot(polygon.Normal).Sign <= 0)
                return false;
        }

        return true;
    }

    // ADR-0210 item 3: the directions of the ray of a test of a point inside a solid, in this order. A ray that meets an edge
    // or a vertex of a piece, or that lies in the plane of a piece that it meets, takes the next direction.
    private static readonly Vector3R[] Rays =
    [
        new(Rational.One, Part(1, 7), Part(1, 13)),
        new(Part(1, 17), Rational.One, Part(1, 29)),
        new(Part(1, 31), Part(1, 37), Rational.One),
        new(-Rational.One, Part(3, 41), Part(5, 43)),
        new(Part(7, 47), -Rational.One, Part(9, 53)),
        new(Part(11, 59), Part(13, 61), -Rational.One),
    ];

    // ADR-0210 item 3: true when the point is inside the solid of the pieces, by the parity of the count of the pieces that a
    // ray from the point crosses strictly inside them. The point is not on the boundary of the solid (the caller knows a gap
    // above zero). Found is inside, None is outside, Over is the work past its limit; null when each direction meets an edge,
    // a vertex or a plane, so the caller takes the exact intersection.
    internal static Outcome? Inside(Vector3R point, IReadOnlyList<NearestPoints.Piece> pieces, NearestPoints.WorkCount work, CancellationToken cancel)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(work);
        foreach (var ray in Rays)
        {
            var (crossings, clean) = (0, true);
            foreach (var piece in pieces)
            {
                cancel.ThrowIfCancellationRequested();
                if (!piece.IsPolygon)
                    continue;
                if (work.Add(piece.Vertices.Count))
                    return Outcome.Over;
                var n = piece.Normal;
                var side = n.Dot(point) - n.Dot(piece.Vertices[0]);
                var toward = n.Dot(ray);
                if (toward.IsZero)
                {
                    // A ray parallel to the plane meets the piece only in its plane.
                    if (side.IsZero && Meets(piece, point, ray))
                    {
                        clean = false;
                        break;
                    }

                    continue;
                }

                var t = -side / toward;
                if (t.Sign <= 0)
                    continue;
                var hit = point + (ray * t);
                var place = Place(piece, hit);
                if (place == 0)
                {
                    clean = false;
                    break;
                }

                if (place > 0)
                    crossings++;
            }

            if (clean)
                return crossings % 2 == 1 ? Outcome.Found : Outcome.None;
        }

        return null;
    }

    // 1 when a point of the plane of a convex polygon is strictly inside it, 0 on an edge or a vertex, -1 outside.
    private static int Place(NearestPoints.Piece polygon, Vector3R q)
    {
        var count = polygon.Vertices.Count;
        var edge = false;
        for (var k = 0; k < count; k++)
        {
            var (v, w) = (polygon.Vertices[k], polygon.Vertices[(k + 1) % count]);
            var sign = (w - v).Cross(q - v).Dot(polygon.Normal).Sign;
            if (sign < 0)
                return -1;
            edge |= sign == 0;
        }

        return edge ? 0 : 1;
    }

    // True when a ray in the plane of a convex polygon meets it: the point is inside the polygon or on its edge, or the ray
    // meets an edge. A meeting makes the direction of no use, so the test errs to "meets": it is true when the ray meets the
    // line of an edge between its two ends or at an end.
    private static bool Meets(NearestPoints.Piece polygon, Vector3R point, Vector3R ray)
    {
        if (Place(polygon, point) >= 0)
            return true;
        var count = polygon.Vertices.Count;
        for (var k = 0; k < count; k++)
        {
            var (v, w) = (polygon.Vertices[k], polygon.Vertices[(k + 1) % count]);
            var pair = NearestPoints.SegmentSegment(point, point + (ray * Far(polygon, point, ray)), v, w);
            if (pair.Squared.IsZero)
                return true;
        }

        return false;
    }

    // A length of the ray that passes each vertex of the polygon: the sum of the largest coordinate differences, divided by the
    // square of the length of the ray, plus one.
    private static Rational Far(NearestPoints.Piece polygon, Vector3R point, Vector3R ray)
    {
        var reach = Rational.One;
        foreach (var v in polygon.Vertices)
        {
            var d = v - point;
            reach += Abs(d.X) + Abs(d.Y) + Abs(d.Z);
        }

        return reach * (Abs(ray.X) + Abs(ray.Y) + Abs(ray.Z)) / ray.Dot(ray);
    }

    private static Rational Abs(Rational value) => value.Sign < 0 ? -value : value;

    // The exact fraction a / b. The directions use fractions with prime denominators, so a ray from a point of a design of round
    // numbers seldom meets an edge.
    private static Rational Part(long a, long b) => (Rational)a / b;
}
