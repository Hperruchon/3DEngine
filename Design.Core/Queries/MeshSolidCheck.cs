using System.Globalization;
using System.Numerics;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Kernel;

namespace Design.Core.Queries;

// Row S2.2: the sums of ShapeMoments are true for a mesh only when each point is inside it one time or never. Four faults give a false volume with no
// other sign: a shell turned inside out, a hollow that leaves its shell, two shells that overlap, and a shell that crosses itself. Each test is exact.
//
// After Holes and Contacts, no shell crosses itself, so each shell goes around a point one time or never. Volumes then judges the shells together. These
// tests refuse some good meshes too: a file with a corner in the middle of an edge, two bodies in one file that share an edge, and a very hard mesh.
internal static class MeshSolidCheck
{
    // The greatest count of the tests of two boxes, of two triangles and of a ray, for one mesh.
    private const long TestLimit = 3_000_000;

    // Each triangle has an area, and each edge of it is in one other triangle, in the opposite direction. The message names the first fault.
    public static ErrorDetail? Holes(Tessellation mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        (double, double, double) Point(int corner)
        {
            var at = 3 * (int)mesh.Indices[corner];
            return (mesh.Positions[at], mesh.Positions[at + 1], mesh.Positions[at + 2]);
        }

        for (var i = 0; i < mesh.Indices.Length; i += 3)
        {
            var (a, b, c) = (Exact(mesh, mesh.Indices[i]), Exact(mesh, mesh.Indices[i + 1]), Exact(mesh, mesh.Indices[i + 2]));
            if ((b - a).Cross(c - a).IsZero)
                return Refusal($"The triangle {i / 3} has no area: its points {Text(Point(i))}, {Text(Point(i + 1))} and {Text(Point(i + 2))} are on one line. Remove the triangles of zero area from the file.");
        }

        var edges = Enumerable.Range(0, mesh.Indices.Length).Select(i => (From: Point(i), To: Point(i % 3 == 2 ? i - 2 : i + 1))).ToList();
        var known = new HashSet<((double, double, double), (double, double, double))>();
        foreach (var edge in edges)
        {
            if (!known.Add(edge))
                return Refusal($"The edge from {Text(edge.From)} to {Text(edge.To)} is in more than two triangles, or a triangle beside it is turned over.");
        }

        foreach (var edge in edges)
        {
            if (!known.Contains((edge.To, edge.From)))
                return Refusal($"The edge from {Text(edge.From)} to {Text(edge.To)} is in one triangle only: the mesh has a hole, or a corner in the middle of an edge.");
        }

        return null;

        static string Text((double X, double Y, double Z) point) => string.Create(CultureInfo.InvariantCulture, $"({point.X:R}, {point.Y:R}, {point.Z:R})");
    }

    // A mesh with no hole, and its body in the pair check: each shell goes around its own matter one time, and the shells together do too.
    public static ErrorDetail? Fault(CheckInterferenceQueryHandler.Body body, Tessellation mesh, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(mesh);
        // The solid of the pair check has joined its triangles, and its shells have not. A mesh of one shell gives its triangles here.
        var trees = Trees(body.OneShell
            ? [[.. mesh.Indices.Chunk(3).Select(corners => corners.Select(index => Exact(mesh, index)).ToArray())]]
            : [.. body.Shells.Concat(body.Voids).Select(shell => shell.Solid.Polygons.Select(polygon => polygon.Vertices).ToArray())]);
        var tests = new NearestPoints.WorkCount(TestLimit);
        return Contacts(trees, tests, ct) ?? Volumes(body, trees, tests, new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit), ct);
    }

    // A tree of each shell. The coordinates of a file are doubles, so each denominator is a power of 2. Times the greatest one, each number is whole, and
    // the tests are fast.
    internal static IReadOnlyList<NearestPoints.Tree> Trees(IReadOnlyList<IReadOnlyList<Vector3R>[]> shells)
    {
        ArgumentNullException.ThrowIfNull(shells);
        var scale = new Rational(shells.SelectMany(shell => shell).SelectMany(triangle => triangle)
            .Max(p => BigInteger.Max(p.X.Denominator, BigInteger.Max(p.Y.Denominator, p.Z.Denominator))), 1);
        return [.. shells.Select(shell => new NearestPoints.Tree([.. shell.Select(triangle => new NearestPoints.Piece([.. triangle.Select(point => point * scale)]))]))];
    }

    // Two triangles of one shell meet at points and along their common edge only. Holes gives each edge to two triangles.
    internal static ErrorDetail? Contacts(IReadOnlyList<NearestPoints.Tree> trees, NearestPoints.WorkCount tests, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(trees);
        ArgumentNullException.ThrowIfNull(tests);
        foreach (var tree in trees)
        {
            if (Find(tree, tree, Meet, tests, ct))
                return tests.Over ? Limit(tests) : Refusal("A shell of the triangles crosses itself or folds on itself.");
        }

        return null;
    }

    // True when a triangle of the first tree and one of the second pass the test, or when the count of the tests passes its limit. A tree with itself gives
    // each pair of its triangles one time.
    private static bool Find(NearestPoints.Tree first, NearestPoints.Tree second, Func<NearestPoints.Piece, NearestPoints.Piece, bool> test, NearestPoints.WorkCount tests, CancellationToken ct)
    {
        var same = ReferenceEquals(first, second);
        var stack = new Stack<(int, int)>([(0, 0)]);
        while (stack.TryPop(out var pair))
        {
            ct.ThrowIfCancellationRequested();
            var (i, j) = pair;
            var (x, y) = (first.Nodes[i], second.Nodes[j]);
            if (tests.Add(1))
                return true;
            if (!NearestPoints.Gap(x.Low, x.High, y.Low, y.High).IsZero)
                continue;
            if (x.Leaf && y.Leaf)
            {
                if (tests.Add((long)x.Count * y.Count))
                    return true;
                for (var m = x.Start; m < x.Start + x.Count; m++)
                {
                    for (var n = same && i == j ? m + 1 : y.Start; n < y.Start + y.Count; n++)
                    {
                        var (p, q) = (first.Pieces[first.Order[m]], second.Pieces[second.Order[n]]);
                        if (NearestPoints.BoxGap(p, q).IsZero && test(p, q))
                            return true;
                    }
                }
            }
            else if (same && i == j)
            {
                stack.Push((x.Left, x.Left));
                stack.Push((x.Left, x.Right));
                stack.Push((x.Right, x.Right));
            }
            else
            {
                var split = !x.Leaf && (y.Leaf || x.Count >= y.Count);
                stack.Push(split ? (x.Left, j) : (i, y.Left));
                stack.Push(split ? (x.Right, j) : (i, y.Right));
            }
        }

        return false;
    }

    // Let w be the count of the shells around a point, less the hollows around it. A whole number is never above its square, and only 0 and 1 are equal to
    // it. So w is 0 or 1 at each point when the integral of w w - w is 0. Half of this integral is a sum of volumes: each hollow, plus what two shells or
    // two hollows share, less what a shell and a hollow share. The trees have the order of the shells, then of the hollows.
    internal static ErrorDetail? Volumes(CheckInterferenceQueryHandler.Body body, IReadOnlyList<NearestPoints.Tree> trees, NearestPoints.WorkCount tests, NearestPoints.WorkCount cuts, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(trees);
        ArgumentNullException.ThrowIfNull(tests);
        ArgumentNullException.ThrowIfNull(cuts);
        CheckInterferenceQueryHandler.Shell[] shells = [.. body.Shells, .. body.Voids];
        var difference = Rational.Zero;
        for (var i = 0; i < shells.Length; i++)
        {
            var hollow = i >= body.Shells.Count;
            if (hollow)
                difference += shells[i].Solid.Volume();
            for (var j = i + 1; j < shells.Length; j++)
            {
                if (!NearestPoints.Gap(shells[i].Low, shells[i].High, shells[j].Low, shells[j].High).IsZero)
                    continue;
                var shared = Nested(shells[i], shells[j], trees[i], trees[j], tests, ct);
                if (tests.Over)
                    return Limit(tests);
                if (shared is null)
                {
                    var (done, solid) = CheckInterferenceQueryHandler.Boolean(count => PlanarBoolean.Intersect(shells[i].Solid, shells[j].Solid, count, ct), cuts);
                    if (!done)
                        return Limit(cuts);
                    shared = solid?.Volume() ?? Rational.Zero;
                }

                difference = hollow == j >= body.Shells.Count ? difference + shared.Value : difference - shared.Value;
            }
        }

        return difference.IsZero ? null : Refusal("Two shells of the triangles share a volume, or a shell is turned inside out.");
    }

    // The volume that two shells share when their triangles have no common point: one shell is inside the other, or they are apart, and one point of each
    // says which. Null when they touch, or when no ray gives the answer: the exact intersection then decides, and it is slow for a round shell.
    private static Rational? Nested(CheckInterferenceQueryHandler.Shell a, CheckInterferenceQueryHandler.Shell b, NearestPoints.Tree treeA, NearestPoints.Tree treeB, NearestPoints.WorkCount tests, CancellationToken ct)
    {
        if (Find(treeA, treeB, (p, q) => NearestPoints.Between(p, q).Squared.IsZero, tests, ct))
            return null;
        foreach (var (inner, tree, outer) in new[] { (a, treeA, treeB), (b, treeB, treeA) })
        {
            var place = MeshCrossings.Inside(tree.Pieces[0].Vertices[0], outer.Pieces, tests, ct);
            if (place != MeshCrossings.Outcome.None)
                return place == MeshCrossings.Outcome.Found ? inner.Solid.Volume() : null;
        }

        return Rational.Zero;
    }

    // True when two triangles share more than points and more than their one common edge.
    internal static bool Meet(NearestPoints.Piece p, NearestPoints.Piece q)
    {
        var fromQ = Sides(p, q);
        if (fromQ.All(side => side.IsZero))
            return !Separates(p, q) && !Separates(q, p);
        // Two planes meet in one line. When it holds a common edge, the triangles have no other point on it.
        if (Ends(p, fromQ) is not var (a, b) || p.Vertices.Count(q.Vertices.Contains) == 2 || Ends(q, Sides(q, p)) is not var (c, d))
            return false;
        var line = p.Normal.Cross(q.Normal);
        var (onP, onQ) = (Ordered(line.Dot(a), line.Dot(b)), Ordered(line.Dot(c), line.Dot(d)));
        return onP.Low < onQ.High && onQ.Low < onP.High;

        static (Rational Low, Rational High) Ordered(Rational x, Rational y) => x < y ? (x, y) : (y, x);
    }

    // The distance of each corner from the plane of the other triangle, times the length of its normal.
    private static Rational[] Sides(NearestPoints.Piece triangle, NearestPoints.Piece plane)
        => [.. triangle.Vertices.Select(vertex => plane.Normal.Dot(vertex - plane.Vertices[0]))];

    // The two ends of the part of a triangle that lies in the plane of the other one, or null when this part is a point or nothing.
    private static (Vector3R, Vector3R)? Ends(NearestPoints.Piece triangle, Rational[] sides)
    {
        var ends = new List<Vector3R>(2);
        for (var i = 0; i < 3; i++)
        {
            var next = (i + 1) % 3;
            if (sides[i].IsZero)
                ends.Add(triangle.Vertices[i]);
            else if (sides[i].Sign * sides[next].Sign < 0)
                ends.Add(triangle.Vertices[i] + (triangle.Vertices[next] - triangle.Vertices[i]) * (sides[i] / (sides[i] - sides[next])));
        }

        return ends.Count == 2 ? (ends[0], ends[1]) : null;
    }

    // Two triangles of one plane. True when each corner of the other one is on the outer side or on the line of one edge. The corners are read along an
    // axis that the plane does not hold.
    private static bool Separates(NearestPoints.Piece edges, NearestPoints.Piece other)
    {
        var n = edges.Normal;
        var axis = !n.Z.IsZero ? n.Z : !n.Y.IsZero ? n.Y : n.X;
        (Rational X, Rational Y) Flat(Vector3R v) => !n.Z.IsZero ? (v.X, v.Y) : !n.Y.IsZero ? (v.Z, v.X) : (v.Y, v.Z);
        for (var i = 0; i < 3; i++)
        {
            var (a, b) = (Flat(edges.Vertices[i]), Flat(edges.Vertices[(i + 1) % 3]));
            var (x, y) = (b.X - a.X, b.Y - a.Y);
            if (other.Vertices.All(vertex => Flat(vertex) is var c && axis.Sign * ((x * (c.Y - a.Y)).CompareTo(y * (c.X - a.X))) <= 0))
                return true;
        }

        return false;
    }

    private static Vector3R Exact(Tessellation mesh, uint index)
        => Vector3R.FromDoubles(mesh.Positions[3 * index], mesh.Positions[3 * index + 1], mesh.Positions[3 * index + 2]);

    private static ErrorDetail Limit(NearestPoints.WorkCount work)
        => new(DiagnosticCodes.CheckWorkLimit, $"The comparison of its triangles passed its limit of {work.Limit} tests.");

    private static ErrorDetail Refusal(string message) => new(DiagnosticCodes.MeshUnsupported, message);
}
