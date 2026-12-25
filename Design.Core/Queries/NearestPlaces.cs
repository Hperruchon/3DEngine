using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0299 item 2 (row B1.2, TASK-0660): the wall between two faces whose normals are less than 120 degrees apart. The distance between
// two convex faces is convex, so such a pair is a wall only where its shortest vector v is reached: at one point, or along one segment.
// Each decision uses + - * / and comparisons on exact rationals.
internal static class NearestPlaces
{
    // True when the two normals point against each other with at least 120 degrees between them.
    public static bool Wide(Vector3R nP, Vector3R nQ)
    {
        var d = nP.Dot(nQ);
        return d.Sign < 0 && d * d * 4 >= nP.Dot(nP) * nQ.Dot(nQ);
    }

    // The first place of a pair that is a wall, or null. Open is true when a place was refused and no other pair covers it: the caller then
    // says that its answer is not complete. The caller looks at Over of the count: a search that stopped proves nothing.
    public static (NearestPoints.Pair? Pair, bool Open) Wall(NearestPoints.Tree tree, NearestPoints.Piece p, NearestPoints.Piece q, NearestPoints.Pair near, Func<Vector3R, Vector3R, bool> through, NearestPoints.WorkCount work)
    {
        var v = near.B - near.A;
        if (p.Normal.Dot(v).Sign >= 0 || q.Normal.Dot(v).Sign <= 0)
            return (null, false);
        var open = false;
        var (places, along) = Places(tree, p, q, near.A, v, work);
        foreach (var a in places)
        {
            var test = At(tree, p.Normal, q.Normal, a, a + v, work);
            if (test == Place.Nearest)
            {
                if (!through(a, a + v))
                    return (new NearestPoints.Pair(near.Squared, a, a + v), false);
                test = Place.Open;
            }

            // Along a segment the refusal comes from a face at the side of the edge, and it is the same at each point.
            if (test != Place.Open || along)
                continue;
            if ((Inside(tree, p, q, a, a + v, through, work) ?? Inside(tree, q, p, a + v, a, through, work)) is var (start, end))
                return (start.Dot(p.Normal) == p.Vertices[0].Dot(p.Normal) ? new NearestPoints.Pair(near.Squared, start, end) : new NearestPoints.Pair(near.Squared, end, start), false);
            open = true;
        }

        return (null, open);
    }

    // The points of p to test: a, or the middle of each part of the segment on which v is reached. A corner of a face on the segment, or on
    // its copy moved by v, cuts it, because another face starts there. Along is true for a segment.
    private static (IReadOnlyList<Vector3R> Points, bool Along) Places(NearestPoints.Tree tree, NearestPoints.Piece p, NearestPoints.Piece q, Vector3R a, Vector3R v, NearestPoints.WorkCount work)
    {
        var most = p.Vertices.Max(x => x.Dot(v));
        var least = q.Vertices.Min(x => x.Dot(v));
        var onP = p.Vertices.Where(x => x.Dot(v) == most).ToList();
        var onQ = q.Vertices.Where(x => x.Dot(v) == least).Select(x => x - v).ToList();
        if (onP.Count < 2 || onQ.Count < 2)
            return ([a], false);

        // One of the two sets is an edge: with two whole faces the pair is parallel, and Wide takes it.
        var (line, other, normal) = Ends(onP) is { } edge ? (edge, onQ, q.Normal) : Ends(onQ) is { } second ? (second, onP, p.Normal) : default;
        if (other is null)
            return ([a], false);
        var (o, d) = (line.From, line.To - line.From);
        var (low, high) = (Rational.Zero, Rational.One);
        if (Ends(other) is { } facing)
        {
            var side = (facing.To - facing.From).Cross(d);
            if (!side.IsZero)
                return ([a], false);
            var (t0, t1) = ((facing.From - o).Dot(d) / d.Dot(d), (facing.To - o).Dot(d) / d.Dot(d));
            (low, high) = (Greater(low, Less(t0, t1)), Less(high, Greater(t0, t1)));
        }
        else
        {
            for (var i = 0; i < other.Count; i++)
            {
                var inward = normal.Cross(other[(i + 1) % other.Count] - other[i]);
                var (at, along) = (inward.Dot(o - other[i]), inward.Dot(d));
                if (along.IsZero)
                    continue;
                var t = -(at / along);
                (low, high) = along.Sign > 0 ? (Greater(low, t), high) : (low, Less(high, t));
            }
        }

        if (low >= high)
            return ([a], false);
        var cuts = new SortedSet<Rational> { low, high };
        foreach (var from in new[] { o, o + v })
        {
            foreach (var piece in Touching(tree, new NearestPoints.Piece([from + (d * low), from + (d * high)]), work))
            {
                foreach (var corner in piece.Vertices)
                {
                    var r = corner - from;
                    var t = r.Dot(d) / d.Dot(d);
                    if (low < t && t < high && r.Cross(d).IsZero)
                        cuts.Add(t);
                }
            }
        }

        var list = cuts.ToList();
        return ([.. Enumerable.Range(0, list.Count - 1).Select(i => o + (d * ((list[i] + list[i + 1]) / 2)))], true);
    }

    // The two ends of points on one line, or null when the points are not on one line.
    private static (Vector3R From, Vector3R To)? Ends(List<Vector3R> points)
    {
        var d = points[1] - points[0];
        if (points.Any(point => !(point - points[0]).Cross(d).IsZero))
            return null;
        return (points.MinBy(point => point.Dot(d)), points.MaxBy(point => point.Dot(d)));
    }

    // An oblique end of a body can refuse the place where a leaning hollow is thinnest, and the wall is there a small step inside the edge.
    // For each edge of q at b, the test is made again at 1/1024 of the edge. No face may be nearer than the edge itself. The answer keeps the
    // length of the refused place, because the wall comes as near to it as a person wants.
    private static (Vector3R Start, Vector3R End)? Inside(NearestPoints.Tree tree, NearestPoints.Piece p, NearestPoints.Piece q, Vector3R a, Vector3R b, Func<Vector3R, Vector3R, bool> through, NearestPoints.WorkCount work)
    {
        for (var i = 0; i < q.Vertices.Count; i++)
        {
            var (from, to) = (q.Vertices[i], q.Vertices[(i + 1) % q.Vertices.Count]);
            var edge = new NearestPoints.Piece([from, to]);
            if (!Same(NearestPoints.Between(new NearestPoints.Piece([b, b]), edge).Squared))
                continue;
            foreach (var target in new[] { from, to })
            {
                var end = b + ((target - b) * (Rational.One / (Rational)1024));
                if (Same((end - b).Dot(end - b)) || work.Add(p.Vertices.Count))
                    continue;
                var start = NearestPoints.Between(p, new NearestPoints.Piece([end, end])).A;
                var v = end - start;
                if (p.Normal.Dot(v).Sign >= 0 || q.Normal.Dot(v).Sign <= 0)
                    continue;
                var least = NearestPoints.Between(new NearestPoints.Piece([start, start]), edge).Squared;
                bool Refuses(Vector3R at, Vector3R other, Rational length)
                    => Meeting(tree, at, work).Any(piece => Shorter(NearestPoints.Between(piece, new NearestPoints.Piece([other, other])).Squared, length));
                if (!Refuses(end, start, least) && !Refuses(start, end, v.Dot(v)) && !through(start, end))
                    return (start, end);
            }
        }

        return null;
    }

    // Covered: a face that refuses the place makes another pair with a face at the other end, and the search tested that nearer pair before.
    // Open: each face that refuses the place makes no such pair, for example the oblique end of a body.
    private enum Place
    {
        Nearest,
        Covered,
        Open,
    }

    // The test of the place: each face that touches a has its nearest point to b at a, and each face that touches b has its nearest point
    // to a at b. One face does not count: a face whose plane holds both ends, when p and q open from it by at most 60 degrees. A hollow that is
    // not exactly parallel to the outside is thinnest at such a face, at the end of the body.
    private static Place At(NearestPoints.Tree tree, Vector3R nP, Vector3R nQ, Vector3R a, Vector3R b, NearestPoints.WorkCount work)
    {
        var length = (b - a).Dot(b - a);
        var (atA, atB) = (Meeting(tree, a, work), Meeting(tree, b, work));
        var open = false;
        foreach (var (faces, others, to) in new[] { (atA, atB, b), (atB, atA, a) })
        {
            var end = new NearestPoints.Piece([to, to]);
            foreach (var piece in faces)
            {
                if (!Shorter(NearestPoints.Between(piece, end).Squared, length))
                    continue;
                if (Holds(piece, to))
                {
                    if (Wide(Across(nP, b - a, piece.Normal), Across(nQ, b - a, piece.Normal)))
                        continue;
                    return Place.Covered;
                }

                if (others.Any(other => other.Normal.Dot(piece.Normal).Sign < 0 && !Exact.LengthTolerance.IsContactGap(NearestPoints.Between(other, piece).Squared)))
                    return Place.Covered;
                open = true;
            }
        }

        return open ? Place.Open : Place.Nearest;
    }

    // The faces that touch a point.
    private static List<NearestPoints.Piece> Meeting(NearestPoints.Tree tree, Vector3R point, NearestPoints.WorkCount work)
    {
        var at = new NearestPoints.Piece([point, point]);
        return [.. Touching(tree, at, work).Where(piece => piece.IsPolygon && !work.Add(piece.Vertices.Count) && Same(NearestPoints.Between(piece, at).Squared))];
    }

    // True when a point is on the plane of a face. The kernel can cut one flat face in several pieces, so the piece does not decide.
    private static bool Holds(NearestPoints.Piece piece, Vector3R point)
    {
        var distance = piece.Normal.Dot(point - piece.Vertices[0]);
        return Same(distance * distance / piece.Normal.Dot(piece.Normal));
    }

    // The part of a normal in the plane of the segment v and the normal of the face at its side.
    private static Vector3R Across(Vector3R normal, Vector3R v, Vector3R face)
    {
        var e = v.Cross(face);
        return normal - (e * (normal.Dot(e) / e.Dot(e)));
    }

    // Two points at most 1e-9 mm apart are one point, and a length is shorter when it is shorter by more than 1e-9 mm. The corner of
    // a turned body has the rounding of a double, which is about 1e-14 mm.
    private static readonly Rational SamePoint = Rational.FromDouble(1e-9) * Rational.FromDouble(1e-9);

    private static bool Same(Rational squared) => squared <= SamePoint;

    // For two squares x < y: root(y) - root(x) is at least (y - x) / (2 root(y)).
    private static bool Shorter(Rational x, Rational y) => x < y && (y - x) * (y - x) > SamePoint * 4 * y;

    // The pieces whose box is at most 1e-9 mm from the box of the probe on each axis. The walk stops when the work passes its limit.
    public static IEnumerable<NearestPoints.Piece> Touching(NearestPoints.Tree tree, NearestPoints.Piece probe, NearestPoints.WorkCount work)
    {
        var margin = new Vector3R(Rational.FromDouble(1e-9), Rational.FromDouble(1e-9), Rational.FromDouble(1e-9));
        var (low, high) = (probe.Low - margin, probe.High + margin);
        bool Near(Vector3R from, Vector3R to)
            => from.X <= high.X && low.X <= to.X && from.Y <= high.Y && low.Y <= to.Y && from.Z <= high.Z && low.Z <= to.Z;

        var stack = new Stack<int>();
        stack.Push(0);
        while (stack.Count > 0)
        {
            var node = tree.Nodes[stack.Pop()];
            if (work.Add(1))
                yield break;
            if (!Near(node.Low, node.High))
                continue;
            if (!node.Leaf)
            {
                stack.Push(node.Right);
                stack.Push(node.Left);
                continue;
            }

            for (var k = node.Start; k < node.Start + node.Count; k++)
            {
                var piece = tree.Pieces[tree.Order[k]];
                if (work.Add(1))
                    yield break;
                if (!Near(piece.Low, piece.High))
                    continue;
                yield return piece;
            }
        }
    }

    private static Rational Greater(Rational x, Rational y) => x < y ? y : x;

    private static Rational Less(Rational x, Rational y) => x < y ? x : y;
}
