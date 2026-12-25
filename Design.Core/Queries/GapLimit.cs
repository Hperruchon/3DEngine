using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Exact;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0403 (row P0.504, TASK-0811): the word of the gap of two bodies against a limit. The checks of the overlaps and of the walls and gaps call it,
// so one pair has one word. The measure is of the facets, and the word holds for the true round faces: "pass" when the smallest gap that is
// possible reaches the limit, "fail" when the largest one does not, else "undecided". A file of triangles has no known round face, so its word is
// for its triangles, and meshOnly says so.
internal static class GapLimit
{
    // One body with its round faces. The pieces are made at their first use.
    internal sealed class Side(CheckInterferenceQueryHandler.Body body, IReadOnlyDictionary<FaceTag, SideCurve>? curves)
    {
        private DrawnPieces? _drawn;

        public CheckInterferenceQueryHandler.Body Body => body;

        public RoundFaces Faces { get; } = new(body.Solid, curves);

        public DrawnPieces Drawn => _drawn ??= new DrawnPieces(body);
    }

    // The curves of each body for its side, or null for a file of triangles. It reads the Document, so a query calls it in its first part. The
    // loop is here and not in the query: a lambda there would keep the Document for the second part (SplitQueryTests).
    public static Dictionary<Guid, IReadOnlyDictionary<FaceTag, SideCurve>?> Curves(Document document, IEnumerable<CheckInterferenceQueryHandler.Part> parts)
        => parts.ToDictionary(part => part.Id, part => part.Mesh is null ? KernelProjection.Curves(document, part.Id) : null);

    public static LimitItem Item(PairCheck pair, Side a, Side b, double limit, CancellationToken ct)
        => new(pair.BodyIdA, pair.BodyIdB, pair.Gap, Word(pair, a, b, limit - FitTable.OnLimit, ct), pair.MeshOnly);

    // A length on the limit is inside it (ADR-0401), so the least gap is the limit less the tolerance.
    private static string Word(PairCheck pair, Side a, Side b, double least, CancellationToken ct)
    {
        // ADR-0299 item 1: the function of a contact decides, and CheckFits reads it. An overlap that nobody declared fails.
        if (pair.Class != PairClass.Apart)
            return pair.Fault && Overlap(pair, a, b, least) ? LimitCheck.Fail : LimitCheck.Undecided;
        if (pair.Gap < least)
            return pair.Gap + Behind(a, pair.PointA!) + Behind(b, pair.PointB!) < least ? LimitCheck.Fail : LimitCheck.Undecided;
        return Clear(pair, a, b, least, ct) ? LimitCheck.Pass : LimitCheck.Undecided;
    }

    // How far the true body can be behind a point of the drawn body: the distance of each hole whose true wall can go past the point. It has no limit
    // when the true hole can remove the wall at the point.
    private static double Behind(Side side, DatumPoint point)
    {
        var at = new FlatGap.Point(point.X, point.Y, point.Z);
        var near = side.Drawn.Around(side.Faces.Inward.Keys, at, facet => side.Faces.Behind(facet) + LengthTolerance.Length).ToList();
        return near.Exists(side.Faces.IsThin) ? double.PositiveInfinity : near.GroupBy(facet => facet.Tag).Sum(face => face.Max(side.Faces.Behind));
    }

    // True when no true round face can be nearer than the least gap. Only the two faces of a place count, so a large round face far from the gap
    // does not change the word. The curve of the design then tells a round that ends at a flat face from one that comes nearer than its facets.
    // False when the work passes its limit.
    private static bool Clear(PairCheck pair, Side a, Side b, double least, CancellationToken ct)
    {
        var (outA, outB) = (a.Faces.Outward, b.Faces.Outward);
        double Depth(FaceTag p, FaceTag q) => outA.GetValueOrDefault(p) + outB.GetValueOrDefault(q);
        if (pair.Gap >= least + outA.Values.DefaultIfEmpty(0).Max() + outB.Values.DefaultIfEmpty(0).Max())
            return true;
        var work = new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit);
        return DrawnPieces.Near(a.Drawn, b.Drawn, least, Depth, (p, q) => Depth(p, q) <= 0, work, ct) is { } near
            && near.All(place => Clear(a, a.Body.Solid.Polygons[place.A], b, b.Body.Solid.Polygons[place.B], least));
    }

    // True when the design says that two pieces and their true round faces are not nearer than the least gap. A true round face is inside each point
    // that is at most its radius from its axis or its centre, and between the two ends of its axis. A flat piece is its own shape.
    private static bool Clear(Side a, KernelPolygon pieceA, Side b, KernelPolygon pieceB, double least)
    {
        var (x, y) = (Shapes(a, pieceA), Shapes(b, pieceB));
        return x.Any(p => y.Any(q => Math.Sqrt(NearestPoints.Between(p.Core, q.Core).Squared.ToDouble()) - p.More - q.More >= least))
            || Past(a, pieceA.Tag, b, pieceB) || Past(b, pieceB.Tag, a, pieceA);

        // The other piece, with its own depth, is past an end of the axis of the round face.
        bool Past(Side round, FaceTag tag, Side side, KernelPolygon other)
        {
            if (round.Faces.Whole(tag) is not { Kind: not SideCurveKind.Sphere } curve)
                return false;
            var length = Math.Sqrt(curve.Axis.Dot(curve.Axis).ToDouble());
            var along = other.Vertices.Select(vertex => (vertex - curve.Base).Dot(curve.Axis).ToDouble() / length).ToList();
            return Math.Max(along.Min() - length, -along.Max()) - side.Faces.Out(other) >= least;
        }
    }

    // The shapes that hold the true face of a piece: its core and how far the face can be from it.
    private static List<(NearestPoints.Piece Core, double More)> Shapes(Side side, KernelPolygon piece)
    {
        var shapes = new List<(NearestPoints.Piece Core, double More)> { (new NearestPoints.Piece(piece.Vertices), side.Faces.Out(piece)) };
        if (side.Faces.Whole(piece.Tag) is { } curve)
            shapes.Add((new NearestPoints.Piece([curve.Base, curve.Base + curve.Axis]), curve.Radius.ToDouble()));
        return shapes;
    }

    // True when the true bodies are nearer than the least gap for sure. The drawn bodies share a place, and only a hole can take it from the true
    // ones: its true wall is behind its facets. The two bodies cannot be farther apart than the depths of the holes at this place, and an overlap that
    // is larger than the layers behind the facets of these holes is an overlap of the true bodies. A thin wall that the true hole can remove is a layer.
    private static bool Overlap(PairCheck pair, Side a, Side b, double least)
    {
        var (apart, layers) = (0.0, 0.0);
        var place = pair.Box ?? Common(a.Body.Tree.Nodes[0], b.Body.Tree.Nodes[0]);
        foreach (var side in new[] { a, b })
        {
            foreach (var face in side.Body.Solid.Polygons.Where(polygon => side.Faces.Inward.ContainsKey(polygon.Tag)).GroupBy(polygon => polygon.Tag))
            {
                var near = face.Select(polygon => (Piece: new NearestPoints.Piece(polygon.Vertices), Depth: side.Faces.Behind(polygon), Thin: side.Faces.IsThin(polygon)))
                    .Where(facet => Near(facet.Piece, place, facet.Depth)).ToList();
                apart += near.Select(facet => facet.Thin ? double.PositiveInfinity : facet.Depth).DefaultIfEmpty(0).Max();
                layers += near.Sum(facet => Math.Sqrt(facet.Piece.Normal.Dot(facet.Piece.Normal).ToDouble()) / 2 * facet.Depth);
            }
        }

        return apart < least || pair.Volume > layers;
    }

    // The place that two boxes share. The crossings of two surfaces are in it, and they give no box of their own.
    private static Aabb Common(NearestPoints.Tree.Node a, NearestPoints.Tree.Node b)
    {
        var ((x0, y0, z0), (x1, y1, z1)) = (a.Low.ToDoubles(), a.High.ToDoubles());
        var ((x2, y2, z2), (x3, y3, z3)) = (b.Low.ToDoubles(), b.High.ToDoubles());
        return new Aabb(Math.Max(x0, x2), Math.Max(y0, y2), Math.Max(z0, z2), Math.Min(x1, x3), Math.Min(y1, y3), Math.Min(z1, z3));
    }

    private static bool Near(NearestPoints.Piece piece, Aabb box, double distance)
    {
        var ((x0, y0, z0), (x1, y1, z1)) = (piece.Low.ToDoubles(), piece.High.ToDoubles());
        return x0 <= box.MaxX + distance && x1 >= box.MinX - distance && y0 <= box.MaxY + distance && y1 >= box.MinY - distance
            && z0 <= box.MaxZ + distance && z1 >= box.MinZ - distance;
    }
}
