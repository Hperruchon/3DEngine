using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0303 item 6 (row B1.4, TASK-0664): the pieces of a body as doubles, for the smallest distance of two bodies and for the places where they
// touch. Each step uses + - * / and Math.Sqrt on doubles, whose rounding is far below the 0.000001 mm of a limit. The exact search of
// NearestPoints gives the same distance, and it needs 50 times longer for a plate with ten holes. The caller tests an overlap with the exact
// solids before.
internal sealed class DrawnPieces
{
    // A piece below two times this area, in mm2, has no inside. Each point of it is at most 0.000001 mm from its edges.
    private const double NoArea = 1e-12;

    private readonly NearestPoints.Tree _tree;
    private readonly FlatGap.Face?[] _faces;
    private readonly KernelSolid _solid;
    private readonly (FlatGap.Point Low, FlatGap.Point High)[] _boxes;
    private readonly (FlatGap.Point Low, FlatGap.Point High)?[] _pieceBoxes;
    private readonly ILookup<FaceTag, int> _named;

    public DrawnPieces(CheckInterferenceQueryHandler.Body body)
    {
        (_tree, _solid) = (body.Tree, body.Solid);
        _faces = new FlatGap.Face?[_solid.Polygons.Count];
        _pieceBoxes = new (FlatGap.Point Low, FlatGap.Point High)?[_solid.Polygons.Count];
        _boxes = [.. _tree.Nodes.Select(node => (FlatGap.Point.Of(node.Low), FlatGap.Point.Of(node.High)))];
        _named = Enumerable.Range(0, _faces.Length).ToLookup(i => _solid.Polygons[i].Tag);
    }

    // A distance, and the point of the first body at it.
    internal readonly record struct Pair(double Distance, FlatGap.Point At);

    // One convex piece. It is made at its first use.
    public FlatGap.Face Face(int piece) => _faces[piece] ??= FlatGap.Face.Of([_solid.Polygons[piece]]);

    private (FlatGap.Point Low, FlatGap.Point High) PieceBox(int piece) => _pieceBoxes[piece] ??= (FlatGap.Point.Of(_tree.Pieces[piece].Low), FlatGap.Point.Of(_tree.Pieces[piece].High));

    public KernelPolygon Polygon(int piece) => _solid.Polygons[piece];

    // True when a point is on a face of the body, or at most a distance from it.
    public bool Holds(FaceTag tag, FlatGap.Point point, double distance) => _named[tag].Any(i => FromPiece(point, Face(i)).Distance <= distance);

    // The pieces of some faces that are at most their own distance from a point.
    public IEnumerable<KernelPolygon> Around(IEnumerable<FaceTag> tags, FlatGap.Point point, Func<KernelPolygon, double> distance)
        => tags.SelectMany(tag => _named[tag]).Where(i => FromPiece(point, Face(i)).Distance <= distance(_solid.Polygons[i])).Select(i => _solid.Polygons[i]);

    // True when each corner of a piece is on a flat face of the body or behind its plane. The middle of the corners in the plane must be on the face
    // too, because a face can have a pocket.
    public bool Bounds(FaceTag tag, FlatGap.Face piece, double distance)
    {
        var face = Face(_named[tag].First());
        var front = piece.Pieces[0].Where(corner => face.Normal.Dot(corner.Less(face.Pieces[0][0])) >= -distance).ToList();
        return front.Count == 0 || front.Append(FlatGap.Point.Middle(front)).All(point => Holds(tag, point, distance));
    }

    // The smallest distance of the boundaries of two bodies, or null when the work passed its limit.
    public static Pair? Nearest(DrawnPieces a, DrawnPieces b, NearestPoints.WorkCount work, CancellationToken ct)
    {
        var best = new Pair(double.PositiveInfinity, default);
        return Walk(a, b, () => best.Distance, (_, _) => false, (i, j) =>
        {
            if (Between(a.Face(i), b.Face(j)) is var pair && pair.Distance < best.Distance)
                best = pair;
        }, work, ct) ? best : null;
    }

    // The pairs of pieces that are at most a distance apart, and the depth of the facets of their two faces more, or null when the work passed its limit.
    public static List<(int A, int B, Pair Pair)>? Near(DrawnPieces a, DrawnPieces b, double distance, Func<FaceTag, FaceTag, double> depth, Func<FaceTag, FaceTag, bool> skip, NearestPoints.WorkCount work, CancellationToken ct)
    {
        var found = new List<(int A, int B, Pair Pair)>();
        var most = distance + (from p in a._named from q in b._named select depth(p.Key, q.Key)).Max();
        return Walk(a, b, () => most, skip, (i, j) =>
        {
            if (Between(a.Face(i), b.Face(j)) is var pair && pair.Distance <= distance + depth(a._solid.Polygons[i].Tag, b._solid.Polygons[j].Tag))
                found.Add((i, j, pair));
        }, work, ct) ? found : null;
    }

    // Gives each pair of pieces whose boxes are at most a distance apart. False when the work passed its limit: a test of two
    // boxes is 1, and a test of two pieces is 1 too, because it is much shorter than the exact test.
    private static bool Walk(DrawnPieces a, DrawnPieces b, Func<double> distance, Func<FaceTag, FaceTag, bool> skip, Action<int, int> visit, NearestPoints.WorkCount work, CancellationToken ct)
    {
        var stack = new Stack<(int A, int B, double Gap)>([(0, 0, BoxGap(a._boxes[0], b._boxes[0]))]);
        while (stack.TryPop(out var pair))
        {
            ct.ThrowIfCancellationRequested();
            if (pair.Gap > distance())
                continue;
            var (x, y) = (a._tree.Nodes[pair.A], b._tree.Nodes[pair.B]);
            if (x.Leaf && y.Leaf)
            {
                for (var m = x.Start; m < x.Start + x.Count; m++)
                {
                    for (var n = y.Start; n < y.Start + y.Count; n++)
                    {
                        var (i, j) = (a._tree.Order[m], b._tree.Order[n]);
                        if (skip(a._solid.Polygons[i].Tag, b._solid.Polygons[j].Tag))
                            continue;
                        if (work.Add(1))
                            return false;
                        if (BoxGap(a.PieceBox(i), b.PieceBox(j)) > distance())
                            continue;
                        if (work.Add(1))
                            return false;
                        visit(i, j);
                    }
                }

                continue;
            }

            // The larger node opens, and a leaf does not. The nearer pair goes on the top of the stack.
            if (work.Add(1))
                return false;
            var openA = !x.Leaf && (y.Leaf || x.Count >= y.Count);
            var (left, right) = openA ? ((x.Left, pair.B), (x.Right, pair.B)) : ((pair.A, y.Left), (pair.A, y.Right));
            var (first, second) = (BoxGap(a._boxes[left.Item1], b._boxes[left.Item2]), BoxGap(a._boxes[right.Item1], b._boxes[right.Item2]));
            if (first <= second)
                stack.Push((right.Item1, right.Item2, second));
            stack.Push((left.Item1, left.Item2, first));
            if (first > second)
                stack.Push((right.Item1, right.Item2, second));
        }

        return true;
    }

    // The distance of two boxes, less a small length for the rounding of their corners.
    private static double BoxGap((FlatGap.Point Low, FlatGap.Point High) a, (FlatGap.Point Low, FlatGap.Point High) b)
    {
        static double Axis(double lowA, double highA, double lowB, double highB) => Math.Max(0, Math.Max(lowB - highA, lowA - highB));
        var gap = new FlatGap.Point(Axis(a.Low.X, a.High.X, b.Low.X, b.High.X), Axis(a.Low.Y, a.High.Y, b.Low.Y, b.High.Y), Axis(a.Low.Z, a.High.Z, b.Low.Z, b.High.Z));
        return Math.Sqrt(gap.Dot(gap)) - 1e-9;
    }

    // The distance of two convex pieces. A nearest place has a corner of one piece over the other one, or a point on an edge of each one, or
    // an edge that goes through the other piece.
    internal static Pair Between(FlatGap.Face p, FlatGap.Face q)
    {
        var best = new Pair(double.PositiveInfinity, default);
        void Take(double distance, FlatGap.Point at)
        {
            if (distance < best.Distance)
                best = new Pair(distance, at);
        }

        var (first, second) = (p.Pieces[0], q.Pieces[0]);
        for (var i = 0; i < first.Count; i++)
        {
            var (u, v) = (first[i], first[(i + 1) % first.Count]);
            for (var j = 0; j < second.Count; j++)
            {
                var (at, other) = Segments(u, v, second[j], second[(j + 1) % second.Count]);
                Take(Length(at.Less(other)), at);
            }
        }

        foreach (var (edges, face, mine) in new[] { (p, q, true), (q, p, false) })
        {
            var points = edges.Pieces[0];
            var heights = points.Select(point => face.Normal.Dot(point.Less(face.Pieces[0][0]))).ToList();
            for (var i = 0; i < points.Count; i++)
            {
                var (u, v, hu, hv) = (points[i], points[(i + 1) % points.Count], heights[i], heights[(i + 1) % points.Count]);
                if (Over(u, face))
                    Take(Math.Abs(hu), mine ? u : Along(u, face.Normal, -hu));
                if ((hu > 0 && hv < 0) || (hu < 0 && hv > 0))
                {
                    var cross = Part(u, v, hu / (hu - hv));
                    if (Over(cross, face))
                        Take(0, cross);
                }
            }
        }

        return best;
    }

    // The distance of a point from a convex piece, and the point of the piece at it.
    internal static Pair FromPiece(FlatGap.Point point, FlatGap.Face face)
    {
        var points = face.Pieces[0];
        if (Over(point, face))
            return face.Normal.Dot(point.Less(points[0])) is var height ? new Pair(Math.Abs(height), Along(point, face.Normal, -height)) : default;
        return Enumerable.Range(0, points.Count).Select(i => Part(points[i], points[(i + 1) % points.Count], Foot(point, points[i], points[(i + 1) % points.Count])))
            .Select(at => new Pair(Length(point.Less(at)), at)).MinBy(pair => pair.Distance);
    }

    // True when a point is over the inside of a piece, or over its edge. The vertices turn counter-clockwise about the normal. The corners of a
    // piece can become one point or one line as doubles. Such a piece has no inside, and its edges give each distance.
    private static bool Over(FlatGap.Point point, FlatGap.Face face)
    {
        var points = face.Pieces[0];
        var area = 0.0;
        for (var i = 1; i + 1 < points.Count; i++)
            area += face.Normal.Dot(points[i].Less(points[0]).Cross(points[i + 1].Less(points[0])));
        if (!(area > NoArea))
            return false;
        for (var i = 0; i < points.Count; i++)
        {
            if (Inward(face, i).Dot(point.Less(points[i])) < 0)
                return false;
        }

        return true;
    }

    // The direction from a side of a piece to its inside, with the length of the side.
    internal static FlatGap.Point Inward(FlatGap.Face face, int side)
        => face.Normal.Cross(face.Pieces[0][(side + 1) % face.Pieces[0].Count].Less(face.Pieces[0][side]));

    // The nearest points of two segments: an end of one of them, or the place where the two lines are nearest.
    private static (FlatGap.Point A, FlatGap.Point B) Segments(FlatGap.Point u, FlatGap.Point v, FlatGap.Point w, FlatGap.Point z)
    {
        var (d, e, r) = (v.Less(u), z.Less(w), u.Less(w));
        var (dd, ee, de) = (d.Dot(d), e.Dot(e), d.Dot(e));
        var best = (A: u, B: Part(w, z, Foot(u, w, z)));
        void Take(FlatGap.Point a, FlatGap.Point b)
        {
            if (a.Less(b) is var gap && best.A.Less(best.B) is var known && gap.Dot(gap) < known.Dot(known))
                best = (a, b);
        }

        Take(v, Part(w, z, Foot(v, w, z)));
        Take(Part(u, v, Foot(w, u, v)), w);
        Take(Part(u, v, Foot(z, u, v)), z);
        var turned = (dd * ee) - (de * de);
        if (turned > 0)
        {
            var (s, t) = (((de * e.Dot(r)) - (ee * d.Dot(r))) / turned, ((dd * e.Dot(r)) - (de * d.Dot(r))) / turned);
            if (s is > 0 and < 1 && t is > 0 and < 1)
                Take(Part(u, v, s), Part(w, z, t));
        }

        return best;
    }

    // The part of a segment, from 0 to 1, that is the nearest to a point.
    private static double Foot(FlatGap.Point point, FlatGap.Point u, FlatGap.Point v)
        => v.Less(u) is var along && along.Dot(along) is > 0 and var length ? Math.Clamp(along.Dot(point.Less(u)) / length, 0, 1) : 0;

    internal static FlatGap.Point Part(FlatGap.Point u, FlatGap.Point v, double part) => Along(u, v.Less(u), part);

    private static FlatGap.Point Along(FlatGap.Point point, FlatGap.Point direction, double part)
        => new(point.X + (direction.X * part), point.Y + (direction.Y * part), point.Z + (direction.Z * part));

    private static double Length(FlatGap.Point vector) => Math.Sqrt(vector.Dot(vector));
}
