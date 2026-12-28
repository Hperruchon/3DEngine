using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0893 item 5 (row S11.2, TASK-1762): the direction of the frame of a face that is a part of a sphere. It is the normal of the
// plane of the largest circle that ends the face, away from the face: out of the mouth of a cup, out of the neck of a ball. A face
// that no circle ends gives the z of the part. The curve and the solid are exact, so each choice is exact; only the unit rounds.
internal static class SphereMouth
{
    public static DatumAxis Direction(Document document, Guid body, Brep brep, FaceTag tag, IReadOnlyDictionary<FaceTag, SideCurve> curves)
    {
        var ball = curves[tag];
        var face = brep.Faces.Where(one => one.Tag == tag).SelectMany(one => one.Loops).SelectMany(loop => loop.Vertices).Distinct().Select(vertex => brep.Vertices[vertex]).ToList();
        (Vector3R Out, Rational Size)? largest = null;
        foreach (var (points, tags) in Ends(brep, tag))
        {
            if (Normal(points, tags, ball, curves) is not { } n)
                continue;
            // The square of the radius of the circle, and the side of its plane where the face is. The plane goes through the
            // middle of the lowest and the highest corner: the sum of all the corners would give very long fractions.
            var (low, high) = ((points[0] - ball.Base).Dot(n), (points[0] - ball.Base).Dot(n));
            foreach (var at in points.Select(point => (point - ball.Base).Dot(n)))
                (low, high) = (at < low ? at : low, at > high ? at : high);
            var from = (low + high) * (Rational.One / 2);
            var size = ball.Radius * ball.Radius - from * from / n.Dot(n);
            var (above, below) = (Rational.Zero, Rational.Zero);
            foreach (var at in face.Select(point => (point - ball.Base).Dot(n) - from))
                (above, below) = (at > above ? at : above, -at > below ? -at : below);
            if (largest is null || size > largest.Value.Size)
                largest = (above > below ? n * -Rational.One : n, size);
        }

        return GetConnectorsQueryHandler.Unit(largest?.Out
            ?? Placements.Direction(FeatureGraph.Of(document).Placement(body), new Vector3R(Rational.Zero, Rational.Zero, Rational.One)));
    }

    // The closed loops where the face ends, each with the names of the faces on its other side. A loop that meets itself is no circle.
    private static IEnumerable<(List<Vector3R> Points, HashSet<FaceTag> Tags)> Ends(Brep brep, FaceTag tag)
    {
        var next = new Dictionary<int, List<(int To, FaceTag Other)>>();
        void Add(int from, int to, FaceTag other)
        {
            if (!next.TryGetValue(from, out var ways))
                next[from] = ways = [];
            ways.Add((to, other));
        }

        foreach (var edge in brep.Edges)
        {
            var others = edge.Faces.Select(face => brep.Faces[face].Tag).Where(one => one != tag).ToList();
            if (others.Count == 0 || others.Count == edge.Faces.Count)
                continue;
            Add(edge.From, edge.To, others[0]);
            Add(edge.To, edge.From, others[0]);
        }

        var seen = new HashSet<int>();
        foreach (var start in next.Keys)
        {
            if (!seen.Add(start))
                continue;
            var (loop, tags, at, simple) = (new List<Vector3R> { brep.Vertices[start] }, new HashSet<FaceTag>(), start, next[start].Count == 2);
            while (next[at].Where(way => !seen.Contains(way.To)).Select(way => ((int To, FaceTag Other)?)way).FirstOrDefault() is { } way)
            {
                at = way.To;
                seen.Add(at);
                simple &= next[at].Count == 2;
                tags.UnionWith(next[at].Select(one => one.Other));
                loop.Add(brep.Vertices[at]);
            }

            if (simple && loop.Count > 2)
                yield return (loop, tags);
        }
    }

    // The normal of the plane of the loop when the loop is a circle of the ball, or null. A loop in one plane is one. A loop on the
    // facets of round sides whose axis goes through the centre of the ball is one too, although its points are not in one plane.
    private static Vector3R? Normal(List<Vector3R> points, HashSet<FaceTag> tags, SideCurve ball, IReadOnlyDictionary<FaceTag, SideCurve> curves)
    {
        // Three points give the plane: the sum of all the corners would give very long fractions.
        var span = points[points.Count / 2] - points[0];
        var n = points.Select(point => span.Cross(point - points[0])).FirstOrDefault(normal => !normal.IsZero);
        if (n.IsZero)
            return null;
        if (points.TrueForAll(point => (point - points[0]).Dot(n).IsZero))
            return n;
        SideCurve? round = null;
        foreach (var tag in tags)
        {
            if (!curves.TryGetValue(tag, out var side) || side.Kind == SideCurveKind.Sphere || side.Axis.IsZero || !(ball.Base - side.Base).Cross(side.Axis).IsZero)
                return null;
            round = side;
        }

        return round?.Axis;
    }
}
