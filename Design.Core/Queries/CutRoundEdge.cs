using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0403 item 1 (row P0.504, TASK-0811): how far the true body can be from a facet of a round face. In the middle of the face it is the depth
// of the facet. At a sharp edge the true edge is farther: a cut that meets the facet at a small angle moves it by the depth divided by the sine.
//
// The true body is behind the plane of each facet moved by its depth, and behind the plane of each flat face. So the distance is the longest one
// from a corner of these moved planes to the same corner of the drawing, and at most three planes make a corner.
internal static class CutRoundEdge
{
    // The distance of an edge that has no angle. No part of the app is so large, so the word is never sure.
    private const double NotKnown = 1e6;

    // Two pieces that are at most this far apart touch.
    private const double Touch = 1e-6;

    // For each facet of the round faces, the longest distance. The depths are of the faces that move, and each other face stays.
    public static Dictionary<KernelPolygon, double> Reaches(KernelSolid solid, IReadOnlyDictionary<FaceTag, double> depths)
    {
        var reaches = new Dictionary<KernelPolygon, double>(ReferenceEqualityComparer.Instance);
        var pieces = solid.Polygons.Select(polygon => new Piece(polygon)).ToList();
        foreach (var facets in pieces.Where(piece => depths.ContainsKey(piece.Tag)).GroupBy(piece => piece.Tag))
        {
            // Only the pieces near this face can meet its facets.
            var place = Box.Around(facets.Select(facet => facet.Box));
            var near = pieces.Where(piece => piece.Box.Meets(place)).ToLookup(piece => piece.Tag == facets.Key);
            foreach (var facet in facets.Where(facet => facet.HasNormal))
                reaches.Add(facet.Polygon, Reach(facet, depths, near[true], near[false]));
        }

        return reaches;
    }

    private static double Reach(Piece facet, IReadOnlyDictionary<FaceTag, double> depths, IEnumerable<Piece> face, IEnumerable<Piece> others)
    {
        var own = facet.Moved(depths);
        var cuts = Beside(facet, others);

        // A flat face that makes an angle of 90 degrees or more in the material does not move the edge.
        if (!cuts.Any(cut => cut.Moved(depths).Depth > 0 || cut.Face.Normal.Dot(own.Normal) < -1e-9))
            return own.Depth;
        var thirds = cuts.Concat(Beside(facet, face.Where(piece => piece != facet))).ToList();
        var reach = cuts.Select(cut => Edge(own, cut.Moved(depths))).Append(own.Depth).Max();
        foreach (var (cut, third) in cuts.SelectMany(cut => thirds.Select(third => (cut, third))))
        {
            // Two pieces that do not touch make no corner with the facet.
            var corner = Corner(own, cut.Moved(depths), third.Moved(depths));
            if (corner > reach && cut.Meets(third))
                reach = corner;
        }

        return reach;
    }

    // The pieces that touch a facet at an edge that goes out of the material.
    private static List<Piece> Beside(Piece facet, IEnumerable<Piece> pieces)
        => [.. pieces.Where(piece => facet.Box.Meets(piece.Box) && piece.HasNormal && facet.Holds(piece) && piece.Holds(facet) && facet.Meets(piece))];

    // The distance of the edge of two moved planes from the edge of the drawing, or 0 when a smaller set of planes gives the longest distance.
    private static double Edge(Plane p, Plane q)
    {
        var cosine = p.Normal.Dot(q.Normal);
        var square = 1 - (cosine * cosine);
        if (square < 1e-12)
            return cosine < 0 ? NotKnown : 0;
        var (x, y) = ((p.Depth - (cosine * q.Depth)) / square, (q.Depth - (cosine * p.Depth)) / square);
        return x >= 0 && y >= 0 ? Math.Min(NotKnown, Math.Sqrt((x * p.Depth) + (y * q.Depth))) : 0;
    }

    private static double Corner(Plane p, Plane q, Plane r)
    {
        var (a, b, c) = (q.Normal.Cross(r.Normal), r.Normal.Cross(p.Normal), p.Normal.Cross(q.Normal));
        var volume = p.Normal.Dot(a);
        if (Math.Abs(volume) < 1e-9)
            return 0;
        double Along(FlatGap.Point way) => ((way.Dot(a) * p.Depth) + (way.Dot(b) * q.Depth) + (way.Dot(c) * r.Depth)) / (volume * volume);
        var (x, y, z) = (Along(a), Along(b), Along(c));
        return x >= 0 && y >= 0 && z >= 0 ? Math.Min(NotKnown, Math.Sqrt((x * p.Depth) + (y * q.Depth) + (z * r.Depth))) : 0;
    }

    private readonly record struct Plane(FlatGap.Point Normal, double Depth);

    // A box along the axes.
    private readonly record struct Box(FlatGap.Point Low, FlatGap.Point High)
    {
        public static Box Around(IEnumerable<Box> boxes)
            => boxes.Aggregate((a, b) => new Box(
                new(Math.Min(a.Low.X, b.Low.X), Math.Min(a.Low.Y, b.Low.Y), Math.Min(a.Low.Z, b.Low.Z)),
                new(Math.Max(a.High.X, b.High.X), Math.Max(a.High.Y, b.High.Y), Math.Max(a.High.Z, b.High.Z))));

        public bool Meets(Box other)
            => Low.X <= other.High.X + Touch && other.Low.X <= High.X + Touch && Low.Y <= other.High.Y + Touch && other.Low.Y <= High.Y + Touch
                && Low.Z <= other.High.Z + Touch && other.Low.Z <= High.Z + Touch;
    }

    // One piece with its box. Its exact shape is made at the first use, because most pieces are far from each round face.
    private sealed class Piece(KernelPolygon polygon)
    {
        private FlatGap.Face? _face;

        public KernelPolygon Polygon => polygon;

        public FaceTag Tag => polygon.Tag;

        public Box Box { get; } = Box.Around(polygon.Vertices.Select(vertex => vertex.ToDoubles()).Select(at => new FlatGap.Point(at.X, at.Y, at.Z)).Select(at => new Box(at, at)));

        public FlatGap.Face Face => _face ??= FlatGap.Face.Of([polygon]);

        public bool HasNormal => !double.IsNaN(Face.Normal.X);

        public Plane Moved(IReadOnlyDictionary<FaceTag, double> depths) => new(Face.Normal, depths.GetValueOrDefault(Tag));

        public bool Meets(Piece other) => Box.Meets(other.Box) && DrawnPieces.Between(Face, other.Face).Distance <= Touch;

        // True when each corner of the other piece is behind the plane of this one, or in it.
        public bool Holds(Piece other) => other.Face.Pieces[0].All(at => at.Less(Face.Pieces[0][0]).Dot(Face.Normal) <= Touch);
    }
}
