using System.Globalization;
using System.Numerics;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Kernel;

namespace Design.Core.Queries;

// Row S2.2: the sums of ShapeMoments are true for a mesh only when each point is inside it one time or never. Three faults give a false volume with no
// other sign: a shell turned inside out, a hollow that leaves its shell, and a shell that crosses itself. Each test here is exact.
//
// After Holes and Contacts, no shell crosses itself, so each shell goes around a point one time or never. Volumes then judges the shells together. The
// three refuse some good meshes too, such as two bodies in one file that share an edge.
internal static class MeshSolidCheck
{
    // The greatest count of the tests of two boxes in Contacts.
    internal const long ContactLimit = 3_000_000;

    // Each edge of a triangle is in one other triangle, in the opposite direction. The message names the first edge that is not.
    public static ErrorDetail? Holes(Tessellation mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        (double, double, double) Point(int corner)
        {
            var at = 3 * (int)mesh.Indices[corner];
            return (mesh.Positions[at], mesh.Positions[at + 1], mesh.Positions[at + 2]);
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
                return Refusal($"The triangles do not close a solid: the edge from {Text(edge.From)} to {Text(edge.To)} is in one triangle only.");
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
        Vector3R Point(uint index) => Vector3R.FromDoubles(mesh.Positions[3 * index], mesh.Positions[3 * index + 1], mesh.Positions[3 * index + 2]);
        IEnumerable<IReadOnlyList<Vector3R>[]> shells = body.OneShell
            ? [[.. mesh.Indices.Chunk(3).Select(corners => corners.Select(Point).ToArray())]]
            : body.Shells.Concat(body.Voids).Select(shell => shell.Solid.Polygons.Select(polygon => polygon.Vertices).ToArray());
        return Contacts(shells, ContactLimit, ct) ?? Volumes(body, CheckInterferenceQueryHandler.WorkLimit, ct);
    }

    // Two triangles of one shell meet at points and along their common edge only. Holes gives each edge to two triangles.
    internal static ErrorDetail? Contacts(IEnumerable<IReadOnlyList<Vector3R>[]> shells, long limit, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(shells);
        var work = new NearestPoints.WorkCount(limit);
        foreach (var shell in shells)
        {
            // The coordinates of a file are doubles, so each denominator is a power of 2. Times the greatest one, each number is whole, and the tests are fast.
            var scale = new Rational(shell.SelectMany(triangle => triangle).Max(p => BigInteger.Max(p.X.Denominator, BigInteger.Max(p.Y.Denominator, p.Z.Denominator))), 1);
            var tree = new NearestPoints.Tree([.. shell.Select(triangle => new NearestPoints.Piece([.. triangle.Select(point => point * scale)]))]);
            var stack = new Stack<(int, int)>([(0, 0)]);
            while (stack.TryPop(out var pair))
            {
                ct.ThrowIfCancellationRequested();
                var (i, j) = pair;
                var (x, y) = (tree.Nodes[i], tree.Nodes[j]);
                if (work.Add(1))
                    return new ErrorDetail(DiagnosticCodes.CheckWorkLimit, $"The search for a triangle that crosses another one passed its limit of {limit} tests.");
                if (!NearestPoints.Gap(x.Low, x.High, y.Low, y.High).IsZero)
                    continue;
                if (x.Leaf && y.Leaf)
                {
                    work.Add((long)x.Count * y.Count);
                    for (var m = x.Start; m < x.Start + x.Count; m++)
                    {
                        for (var n = i == j ? m + 1 : y.Start; n < y.Start + y.Count; n++)
                        {
                            var (p, q) = (tree.Pieces[tree.Order[m]], tree.Pieces[tree.Order[n]]);
                            if (NearestPoints.BoxGap(p, q).IsZero && Meet(p, q))
                                return Refusal("A shell of the triangles crosses itself or folds on itself.");
                        }
                    }
                }
                else if (i == j)
                {
                    stack.Push((x.Left, x.Left));
                    stack.Push((x.Left, x.Right));
                    stack.Push((x.Right, x.Right));
                }
                else
                {
                    var first = !x.Leaf && (y.Leaf || x.Count >= y.Count);
                    stack.Push(first ? (x.Left, j) : (i, y.Left));
                    stack.Push(first ? (x.Right, j) : (i, y.Right));
                }
            }
        }

        return null;
    }

    // Let w be the count of the shells around a point, less the hollows around it. A whole number is never above its square, and only 0 and 1 are equal to
    // it. So w is 0 or 1 at each point when the integral of w w - w is 0. Half of this integral is a sum of volumes: each hollow, plus what two shells or
    // two hollows share, less what a shell and a hollow share.
    internal static ErrorDetail? Volumes(CheckInterferenceQueryHandler.Body body, long limit, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(body);
        var work = new NearestPoints.WorkCount(limit);
        var shells = body.Shells.Select(shell => (Shell: shell, Hollow: false)).Concat(body.Voids.Select(shell => (Shell: shell, Hollow: true))).ToList();
        var difference = Rational.Zero;
        for (var i = 0; i < shells.Count; i++)
        {
            var (a, hollow) = shells[i];
            if (hollow)
                difference += a.Solid.Volume();
            foreach (var (b, other) in shells.Skip(i + 1))
            {
                if (!NearestPoints.Gap(a.Low, a.High, b.Low, b.High).IsZero)
                    continue;
                var (done, shared) = CheckInterferenceQueryHandler.Boolean(count => PlanarBoolean.Intersect(a.Solid, b.Solid, count, ct), work);
                if (!done)
                    return new ErrorDetail(DiagnosticCodes.CheckWorkLimit, $"The comparison of its {shells.Count} shells passed its limit of {limit} tests.");
                if (shared is not null)
                    difference = hollow == other ? difference + shared.Volume() : difference - shared.Volume();
            }
        }

        return difference.IsZero ? null : Refusal("Two shells of the triangles share a volume, or a shell is turned inside out.");
    }

    // True when two triangles share more than points and more than their one common edge.
    private static bool Meet(NearestPoints.Piece p, NearestPoints.Piece q)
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

    private static ErrorDetail Refusal(string message) => new(DiagnosticCodes.MeshUnsupported, message);
}
