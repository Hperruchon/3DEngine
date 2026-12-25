using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0180 item 4 (phase K15a, TASK-0432): the minimum distance between two sets of pieces of the owned kernel, and one
// pair of points at that distance. A piece is a segment of two vertices or a convex polygon of three or more vertices.
// Each step uses + - * / and comparisons on exact rationals, so the square of the distance and the two points are exact.
// The caller takes the root of the square as a double. Nothing here enters the log.
internal static class NearestPoints
{
    // One piece, with its box and, for a polygon, its Newell normal. The vertices of a polygon turn counter-clockwise
    // about that normal by its construction, so the test of a point inside does not depend on the plane of the kernel.
    internal sealed class Piece
    {
        public Piece(IReadOnlyList<Vector3R> vertices)
        {
            ArgumentNullException.ThrowIfNull(vertices);
            if (vertices.Count < 2)
                throw new ArgumentException("A piece has two vertices or more.", nameof(vertices));
            Vertices = vertices;
            var (min, max) = (vertices[0], vertices[0]);
            foreach (var v in vertices)
            {
                min = new Vector3R(Min(min.X, v.X), Min(min.Y, v.Y), Min(min.Z, v.Z));
                max = new Vector3R(Max(max.X, v.X), Max(max.Y, v.Y), Max(max.Z, v.Z));
            }

            (Low, High) = (min, max);
            var n = new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero);
            if (vertices.Count >= 3)
            {
                for (var i = 0; i < vertices.Count; i++)
                    n += vertices[i].Cross(vertices[(i + 1) % vertices.Count]);
            }

            Normal = n;
        }

        public IReadOnlyList<Vector3R> Vertices { get; }

        public Vector3R Low { get; }

        public Vector3R High { get; }

        public Vector3R Normal { get; }

        // A polygon whose Newell normal is zero has no area, so its edges alone hold its points.
        public bool IsPolygon => Vertices.Count >= 3 && !Normal.IsZero;
    }

    // The square of a distance, the point on the first piece and the point on the second piece.
    internal readonly record struct Pair(Rational Squared, Vector3R A, Vector3R B)
    {
        public Pair Swapped() => new(Squared, B, A);
    }

    // The nearest pair of points between a piece of a and a piece of b, the first in the order of a, then of b, when
    // several pairs give the minimum. TASK-0438 (finding E233 of the second codebase review of 2026-11-21): the pair check
    // gives its token. ADR-0206 item 2 (phase K24, TASK-0493): the search walks a tree of boxes of each side (Tree), so a far
    // piece costs no test with each piece of the other side. The answer is the answer of the loop over each piece of a, then
    // each piece of b, that the search had until TASK-0493.
    public static Pair? Nearest(IReadOnlyList<Piece> a, IReadOnlyList<Piece> b, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return a.Count == 0 || b.Count == 0 ? null : Nearest(new Tree(a), new Tree(b), null, cancel);
    }

    // ADR-0206 items 2 and 3: the search on two trees, with a count of its work. Each test of two boxes of the trees adds one,
    // and each test of two pieces adds the product of the counts of their vertices. When the count goes past its limit, the
    // search stops and gives null; the caller reads Over. With no count the search has no limit.
    //
    // The answer is the pair of pieces with the least square of the distance, and of those the first in the order of a, then
    // of b. A pair of nodes whose boxes are further than the best pair cannot hold a better pair; at the same distance it can
    // only when its first pieces come before the best pair, because each pair in it comes at or after them. Of the pairs of
    // children, the nearest comes first, so the best pair is soon near. Each step is exact, so each run gives the same answer.
    internal static Pair? Nearest(Tree a, Tree b, WorkCount? work, CancellationToken cancel)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Nodes.Count == 0 || b.Nodes.Count == 0)
            return null;
        (Pair Pair, int A, int B)? best = null;
        bool Hopeless(Rational gap, int firstA, int firstB)
            => best is { } known && (gap > known.Pair.Squared || (gap == known.Pair.Squared && (firstA > known.A || (firstA == known.A && firstB >= known.B))));

        var stack = new Stack<(int A, int B, Rational Gap)>();
        stack.Push((0, 0, Gap(a.Nodes[0].Low, a.Nodes[0].High, b.Nodes[0].Low, b.Nodes[0].High)));
        var children = new List<(int A, int B, Rational Gap)>(4);
        while (stack.Count > 0)
        {
            cancel.ThrowIfCancellationRequested();
            var (i, j, gap) = stack.Pop();
            var (x, y) = (a.Nodes[i], b.Nodes[j]);
            if (Hopeless(gap, x.First, y.First))
                continue;
            if (x.Leaf && y.Leaf)
            {
                for (var m = x.Start; m < x.Start + x.Count; m++)
                {
                    var p = a.Pieces[a.Order[m]];
                    for (var n = y.Start; n < y.Start + y.Count; n++)
                    {
                        var q = b.Pieces[b.Order[n]];
                        if (work is not null && work.Add(1))
                            return null;
                        if (Hopeless(BoxGap(p, q), a.Order[m], b.Order[n]))
                            continue;
                        if (work is not null && work.Add((long)p.Vertices.Count * q.Vertices.Count))
                            return null;
                        var pair = Between(p, q);
                        if (best is not { } known || pair.Squared < known.Pair.Squared
                            || (pair.Squared == known.Pair.Squared && (a.Order[m] < known.A || (a.Order[m] == known.A && b.Order[n] < known.B))))
                            best = (pair, a.Order[m], b.Order[n]);
                    }
                }

                continue;
            }

            // The larger node opens; a leaf does not.
            children.Clear();
            var openA = !x.Leaf && (y.Leaf || x.Count >= y.Count);
            foreach (var (ci, cj) in openA ? [(x.Left, j), (x.Right, j)] : new[] { (i, y.Left), (i, y.Right) })
            {
                if (work is not null && work.Add(1))
                    return null;
                children.Add((ci, cj, Gap(a.Nodes[ci].Low, a.Nodes[ci].High, b.Nodes[cj].Low, b.Nodes[cj].High)));
            }

            // The nearer pair, or at the same distance the pair with the first pieces, goes on the top of the stack.
            var (c0, c1) = (children[0], children[1]);
            var firstIsNearer = c0.Gap < c1.Gap || (c0.Gap == c1.Gap && (a.Nodes[c0.A].First < a.Nodes[c1.A].First
                || (a.Nodes[c0.A].First == a.Nodes[c1.A].First && b.Nodes[c0.B].First <= b.Nodes[c1.B].First)));
            stack.Push(firstIsNearer ? c1 : c0);
            stack.Push(firstIsNearer ? c0 : c1);
        }

        return best?.Pair;
    }

    // ADR-0206 item 3: the count of the work of a search, and its limit. Add gives true when the count goes past the limit.
    internal sealed class WorkCount(long limit)
    {
        public long Limit { get; } = limit;

        public long Used { get; private set; }

        public bool Over => Used > Limit;

        public bool Add(long amount)
        {
            Used += amount;
            return Used > Limit;
        }
    }

    // ADR-0206 item 2 (phase K24, TASK-0493): a tree of the boxes of the pieces of one side, built in a fixed order. A node
    // holds a run of the order of the pieces, its exact box, and the first index of a piece in it. A node of more than Leaf
    // pieces splits on the axis where its box is longest (x, then y, then z for the same length): the pieces go in the order
    // of the centre of their box on that axis, then of their index, and the first half goes left. The tree holds the same
    // pieces in each run, so each search gives the same answer.
    internal sealed class Tree
    {
        internal const int Leaf = 4;

        public Tree(IReadOnlyList<Piece> pieces)
        {
            ArgumentNullException.ThrowIfNull(pieces);
            Pieces = pieces;
            Order = [.. Enumerable.Range(0, pieces.Count)];
            if (pieces.Count > 0)
                Build(0, pieces.Count);
        }

        public IReadOnlyList<Piece> Pieces { get; }

        public int[] Order { get; }

        public List<Node> Nodes { get; } = [];

        // One node: its run of Order, its box, the least index of a piece in it, and its two children (no child for a leaf).
        internal sealed record Node(int Start, int Count, Vector3R Low, Vector3R High, int First)
        {
            public int Left { get; set; } = -1;

            public int Right { get; set; } = -1;

            public bool Leaf => Left < 0;
        }

        private int Build(int start, int count)
        {
            var (low, high) = (Pieces[Order[start]].Low, Pieces[Order[start]].High);
            var first = Order[start];
            for (var k = start + 1; k < start + count; k++)
            {
                var piece = Pieces[Order[k]];
                low = new Vector3R(Min(low.X, piece.Low.X), Min(low.Y, piece.Low.Y), Min(low.Z, piece.Low.Z));
                high = new Vector3R(Max(high.X, piece.High.X), Max(high.Y, piece.High.Y), Max(high.Z, piece.High.Z));
                first = Math.Min(first, Order[k]);
            }

            var index = Nodes.Count;
            var node = new Node(start, count, low, high, first);
            Nodes.Add(node);
            if (count <= Leaf)
                return index;
            var size = high - low;
            var axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
            static Rational On(Vector3R v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;
            Array.Sort(Order, start, count, Comparer<int>.Create((p, q) =>
            {
                var order = (On(Pieces[p].Low, axis) + On(Pieces[p].High, axis)).CompareTo(On(Pieces[q].Low, axis) + On(Pieces[q].High, axis));
                return order != 0 ? order : p.CompareTo(q);
            }));
            var half = count / 2;
            node.Left = Build(start, half);
            node.Right = Build(start + half, count - half);
            return index;
        }
    }

    // The square of the distance between the boxes of two pieces, the lower bound of the distance between the pieces.
    internal static Rational BoxGap(Piece x, Piece y) => Gap(x.Low, x.High, y.Low, y.High);

    // The square of the distance between two boxes.
    internal static Rational Gap(Vector3R lowX, Vector3R highX, Vector3R lowY, Vector3R highY)
    {
        static Rational Axis(Rational lowX, Rational highX, Rational lowY, Rational highY)
        {
            var gap = lowY > highX ? lowY - highX : lowX > highY ? lowX - highY : Rational.Zero;
            return gap * gap;
        }

        return Axis(lowX.X, highX.X, lowY.X, highY.X)
            + Axis(lowX.Y, highX.Y, lowY.Y, highY.Y)
            + Axis(lowX.Z, highX.Z, lowY.Z, highY.Z);
    }

    // The nearest pair between two pieces. Between two convex polygons, a nearest pair has a point on an edge of one of
    // them: two points inside both polygons are nearest only when the planes are parallel, and then an edge point gives
    // the same distance. So the minimum over the edges of each polygon against the other polygon is the distance.
    internal static Pair Between(Piece x, Piece y)
    {
        if (!x.IsPolygon && !y.IsPolygon)
            return EdgesAgainstEdges(x, y);
        if (!x.IsPolygon)
            return EdgesAgainst(x, y);
        if (!y.IsPolygon)
            return EdgesAgainst(y, x).Swapped();

        var best = EdgesAgainst(x, y);
        if (best.Squared.IsZero)
            return best;
        return Inner(y, x) is { } other && other.Squared < best.Squared ? other.Swapped() : best;
    }

    // The nearest pair between the edges of a polygon and a point inside another polygon. The pairs of two edges come from the other
    // direction, so they are not calculated again (row B1.2, TASK-0660).
    private static Pair? Inner(Piece edges, Piece polygon)
    {
        Pair? best = null;
        foreach (var (start, end) in Edges(edges))
        {
            if (Crossing(start, end, polygon) is { } crossing)
                return crossing;
            if (Under(start, polygon) is { } pair && (best is null || pair.Squared < best.Value.Squared))
                best = pair;
        }

        return best;
    }

    // The point where a segment goes through a convex polygon, twice, or null.
    private static Pair? Crossing(Vector3R a, Vector3R b, Piece polygon)
    {
        var n = polygon.Normal;
        var offset = n.Dot(polygon.Vertices[0]);
        var sa = n.Dot(a) - offset;
        var sb = n.Dot(b) - offset;
        if ((sa.IsZero && sb.IsZero) || sa.Sign * sb.Sign > 0)
            return null;
        var crossing = a + ((b - a) * (sa / (sa - sb)));
        return Inside(polygon, crossing) ? new Pair(Rational.Zero, crossing, crossing) : null;
    }

    // The nearest pair between each edge of a piece and a polygon. A segment is a piece with one edge.
    private static Pair EdgesAgainst(Piece edges, Piece polygon)
    {
        Pair? best = null;
        foreach (var (start, end) in Edges(edges))
        {
            var pair = SegmentPolygon(start, end, polygon);
            if (best is null || pair.Squared < best.Value.Squared)
                best = pair;
            if (best.Value.Squared.IsZero)
                break;
        }

        return best!.Value;
    }

    private static Pair EdgesAgainstEdges(Piece x, Piece y)
    {
        Pair? best = null;
        foreach (var (p1, q1) in Edges(x))
        {
            foreach (var (p2, q2) in Edges(y))
            {
                var pair = SegmentSegment(p1, q1, p2, q2);
                if (best is null || pair.Squared < best.Value.Squared)
                    best = pair;
            }
        }

        return best!.Value;
    }

    // The edges of a piece: one segment for two vertices, else each side of the closed polygon.
    private static IEnumerable<(Vector3R Start, Vector3R End)> Edges(Piece piece)
    {
        var count = piece.Vertices.Count;
        if (count == 2)
        {
            yield return (piece.Vertices[0], piece.Vertices[1]);
            yield break;
        }

        for (var i = 0; i < count; i++)
            yield return (piece.Vertices[i], piece.Vertices[(i + 1) % count]);
    }

    // The nearest pair between the segment from a to b and a convex polygon. A segment that crosses the polygon gives
    // the crossing point twice. Else a nearest point on the polygon is on one of its edges, or inside it under an end of
    // the segment: a point inside the segment over a point inside the polygon is nearest only when the segment is
    // parallel to the plane, and then an end or an edge gives the same distance.
    internal static Pair SegmentPolygon(Vector3R a, Vector3R b, Piece polygon)
    {
        if (Crossing(a, b, polygon) is { } crossing)
            return crossing;

        Pair? best = null;
        void Take(Pair pair)
        {
            if (best is null || pair.Squared < best.Value.Squared)
                best = pair;
        }

        if (Under(a, polygon) is { } fromA)
            Take(fromA);
        if (Under(b, polygon) is { } fromB)
            Take(fromB);
        foreach (var (start, end) in Edges(polygon))
            Take(SegmentSegment(a, b, start, end));
        return best!.Value;
    }

    // The point and its foot on the plane of the polygon, when the foot is inside the polygon or on its edge; else null.
    private static Pair? Under(Vector3R p, Piece polygon)
    {
        var n = polygon.Normal;
        var side = n.Dot(p) - n.Dot(polygon.Vertices[0]);
        var length = n.Dot(n);
        var foot = p - (n * (side / length));
        return Inside(polygon, foot) ? new Pair(side * side / length, p, foot) : null;
    }

    // True when a point of the plane of a convex polygon is inside it or on its edge: on the left of each side, or on it,
    // seen from the side to which the Newell normal points.
    private static bool Inside(Piece polygon, Vector3R q)
    {
        var count = polygon.Vertices.Count;
        for (var i = 0; i < count; i++)
        {
            var v = polygon.Vertices[i];
            var w = polygon.Vertices[(i + 1) % count];
            if ((w - v).Cross(q - v).Dot(polygon.Normal).Sign < 0)
                return false;
        }

        return true;
    }

    // The nearest pair between the segments p1 q1 and p2 q2, by the method of C. Ericson, "Real-Time Collision
    // Detection", section 5.1.9, in exact rationals: the parameters s and t of the two points, each clamped to [0, 1].
    internal static Pair SegmentSegment(Vector3R p1, Vector3R q1, Vector3R p2, Vector3R q2)
    {
        var d1 = q1 - p1;
        var d2 = q2 - p2;
        var r = p1 - p2;
        var a = d1.Dot(d1);
        var e = d2.Dot(d2);
        var f = d2.Dot(r);
        Rational s, t;
        if (a.IsZero && e.IsZero)
        {
            (s, t) = (Rational.Zero, Rational.Zero);
        }
        else if (a.IsZero)
        {
            (s, t) = (Rational.Zero, Clamp(f / e));
        }
        else
        {
            var c = d1.Dot(r);
            if (e.IsZero)
            {
                (s, t) = (Clamp(-c / a), Rational.Zero);
            }
            else
            {
                var b = d1.Dot(d2);
                var denominator = (a * e) - (b * b);
                s = denominator.IsZero ? Rational.Zero : Clamp(((b * f) - (c * e)) / denominator);
                var tn = (b * s) + f;
                if (tn.Sign < 0)
                    (s, t) = (Clamp(-c / a), Rational.Zero);
                else if (tn > e)
                    (s, t) = (Clamp((b - c) / a), Rational.One);
                else
                    t = tn / e;
            }
        }

        var x = p1 + (d1 * s);
        var y = p2 + (d2 * t);
        var g = x - y;
        return new Pair(g.Dot(g), x, y);
    }

    private static Rational Clamp(Rational value) => value.Sign < 0 ? Rational.Zero : value > Rational.One ? Rational.One : value;

    private static Rational Min(Rational a, Rational b) => a < b ? a : b;

    private static Rational Max(Rational a, Rational b) => a > b ? a : b;
}
