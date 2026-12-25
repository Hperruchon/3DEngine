using Design.Core.Exact;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0303 items 2 and 3 (row B1.4, TASK-0664): the places where two bodies touch and no function says why. Two bodies touch at a place
// when the gap there is at most the global length value of 0.01 mm.
internal static class ContactPlaces
{
    // Two faces whose contact is known, because they have a function. Extra is the depth of an overlap of this function, or of the facets when
    // this function has no gap. Flat is false for such a round face.
    internal sealed record Known(FaceTag A, FaceTag B, double Extra, bool Flat = true);

    // What the caller knows of the two bodies. Own gives the two round faces of a function. Depth gives how far the true surface of a round face can be out of
    // its facets. Explains says that two pieces are near only because of the facets of a hole and its shaft.
    internal sealed record Facts(IReadOnlyList<Known> Known, IReadOnlySet<(FaceTag A, FaceTag B)> Own, Func<FaceTag, FaceTag, double> Depth, Func<KernelPolygon, KernelPolygon, bool> Explains)
    {
        public static Facts None { get; } = new([], new HashSet<(FaceTag A, FaceTag B)>(), (_, _) => 0, (_, _) => false);
    }

    // One place: its gap and one of its points. A and B are the two faces that touch over an area. They are null for an edge or a point. A gap above
    // the length value is a place where the true surface of a round face can touch, and the drawing does not.
    internal sealed record Place(double Gap, FlatGap.Point At, FaceTag? A, FaceTag? B);

    // The rounding of a double is far below this length.
    private const double Rounding = 1e-6;

    // The same, for the ends of a nearest place: with a larger value, a face with a small angle would hold a long place.
    private const double Least = 1e-9;

    // One place for each pair of faces that touch over an area, then at most one place for an edge or a point that is on no known contact.
    // Null when the work passed its limit.
    public static List<Place>? Of(DrawnPieces a, DrawnPieces b, Facts facts, NearestPoints.WorkCount work, CancellationToken ct)
    {
        var known = facts.Known.ToList();
        var skip = known.Select(pair => (pair.A, pair.B)).Concat(facts.Own).ToHashSet();
        if (DrawnPieces.Near(a, b, LengthTolerance.Length, facts.Depth, (p, q) => skip.Contains((p, q)), work, ct) is not { } near)
            return null;

        var places = new Dictionary<(FaceTag, FaceTag), Place>();
        var rest = new List<(FlatGap.Face P, FlatGap.Face Q, bool Area, DrawnPieces.Pair Pair)>();
        void Add(Place place)
        {
            if (!places.TryGetValue((place.A!, place.B!), out var other) || place.Gap < other.Gap)
                places[(place.A!, place.B!)] = place;
        }

        foreach (var (i, j, pair) in near)
        {
            var (p, q) = (a.Face(i), b.Face(j));
            if (facts.Explains(a.Polygon(i), b.Polygon(j)))
                continue;
            var gap = AreaGap(p, q);
            if (gap is { } flat && flat.High - flat.Low <= Rounding)
                Add(new Place(flat.Low, pair.At, p.Tag, q.Tag));
            else
                rest.Add((p, q, gap is not null, pair));
        }

        // The edge of a face that rests on another face touches it too, and a face that starts at this edge with a small angle does so. This is
        // the same contact, so it counts only when its nearest place is on no contact of two faces. The faces with an angle come first, because
        // the next face can start at their other edge. Only the two pieces of such a place are a known contact, and not their whole faces.
        known.AddRange(places.Keys.Select(pair => new Known(pair.Item1, pair.Item2, 0)));
        var leaning = new List<(FlatGap.Face P, FlatGap.Face Q)>();

        // The true surface of a round face goes farther than its nearest drawn place, so all the piece beside a known contact must be bounded by it.
        bool Covered(FlatGap.Face p, FlatGap.Face q, (FlatGap.Point A, FlatGap.Point B) at)
            => known.Any(pair => (4 * Rounding) + pair.Extra is var most && a.Holds(pair.A, at.A, most) && b.Holds(pair.B, at.B, most)
                    && (!pair.Flat || facts.Depth(p.Tag, q.Tag) <= 0 || (a.Bounds(pair.A, p, most) && b.Bounds(pair.B, q, most))))
                || leaning.Any(pair => DrawnPieces.FromPiece(at.A, pair.P).Distance <= 4 * Rounding && DrawnPieces.FromPiece(at.B, pair.Q).Distance <= 4 * Rounding);

        Place? edge = null;
        foreach (var (p, q, area, pair) in rest.OrderByDescending(item => item.Area).ThenBy(item => item.Pair.Distance))
        {
            ct.ThrowIfCancellationRequested();
            if (places.ContainsKey((p.Tag, q.Tag)) || (edge is not null && !area))
                continue;
            if (Ends(p, q, pair).All(at => Covered(p, q, at)))
            {
                if (area)
                    leaning.Add((p, q));
            }
            else if (area)
                Add(new Place(pair.Distance, pair.At, p.Tag, q.Tag));
            else
                edge = new Place(pair.Distance, pair.At, null, null);
        }

        return [.. places.Values, .. edge is null ? Array.Empty<Place>() : [edge]];
    }

    // The gap of two pieces that look at each other and touch over an area, else null.
    private static (double Low, double High)? AreaGap(FlatGap.Face p, FlatGap.Face q)
    {
        if (p.Normal.Dot(q.Normal) > -0.9)
            return null;
        var view = new FlatGap(p.Normal);
        var common = view.Common(p, q);
        if (common.Count == 0)
            return null;
        var gap = FlatGap.Over(common, at => view.Height(q, at) - view.Height(p, at));
        return Math.Max(Math.Abs(gap.Low), Math.Abs(gap.High)) <= LengthTolerance.Length ? (Math.Max(0, gap.Low), Math.Max(0, gap.High)) : null;
    }

    // The points of the two pieces at the ends of their nearest place. This place is convex, so its ends and its middle are enough.
    private static List<(FlatGap.Point A, FlatGap.Point B)> Ends(FlatGap.Face p, FlatGap.Face q, DrawnPieces.Pair pair)
    {
        var distance = pair.Distance + Least;
        var ends = new List<FlatGap.Point> { pair.At };
        foreach (var (edges, other) in new[] { (p, q), (q, p) })
        {
            var points = edges.Pieces[0];
            for (var i = 0; i < points.Count; i++)
            {
                var (u, v) = (points[i], points[(i + 1) % points.Count]);
                if (DrawnPieces.FromPiece(u, other).Distance <= distance)
                    ends.Add(u);
                if (Over(u, v, other, distance) is { } part)
                    ends.AddRange([DrawnPieces.Part(u, v, part.From), DrawnPieces.Part(u, v, part.To)]);
            }
        }

        ends.Add(new FlatGap.Point(ends.Average(point => point.X), ends.Average(point => point.Y), ends.Average(point => point.Z)));
        return [.. ends.Select(point => (DrawnPieces.FromPiece(point, p).At, DrawnPieces.FromPiece(point, q).At))];
    }

    // The part of an edge that is over a piece and at most a distance from its plane, from 0 to 1, or null.
    private static (double From, double To)? Over(FlatGap.Point u, FlatGap.Point v, FlatGap.Face face, double distance)
    {
        var (from, to) = (0.0, 1.0);

        // Keeps the part where a value that goes from a to b along the edge is 0 or more.
        bool Keep(double a, double b)
        {
            if (a < 0 && b < 0)
                return false;
            if (a < 0)
                from = Math.Max(from, a / (a - b));
            else if (b < 0)
                to = Math.Min(to, a / (a - b));
            return from <= to;
        }

        var points = face.Pieces[0];
        var (hu, hv) = (face.Normal.Dot(u.Less(points[0])), face.Normal.Dot(v.Less(points[0])));
        if (!Keep(distance - hu, distance - hv) || !Keep(distance + hu, distance + hv))
            return null;
        for (var i = 0; i < points.Count; i++)
        {
            var inward = DrawnPieces.Inward(face, i);
            if (!Keep(inward.Dot(u.Less(points[i])), inward.Dot(v.Less(points[i]))))
                return null;
        }

        return (from, to);
    }
}
