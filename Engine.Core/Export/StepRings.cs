using Engine.Core.Drawing;
using Engine.Kernel;

namespace Engine.Core.Export;

// ADR-0270 items 1 and 2 (phase K6e, TASK-0587): the rings of a B-Rep that the STEP file writes as one CYLINDRICAL_SURFACE. A
// ring is the set of the plane facets of one face of the design whose curve is a cylinder (KernelProjection.Curves), when the
// facets make one band of the whole turn: its boundary is two whole loops of two other faces, each loop in one plane at a right
// angle to the axis, with each vertex at the radius. Any other set of facets stays planes, as before K6e. The search is exact,
// except the check of the radius, which reads doubles with a tolerance.
internal static class StepRings
{
    // Item 2: the largest difference between the distance of a vertex from the axis and the radius, relative to the radius.
    public const double RadiusTolerance = 1e-9;

    // One boundary loop of a ring: the face that holds the loop, the index of the loop in that face, and its vertices in the
    // order of that loop.
    public sealed record Boundary(int Face, int Loop, IReadOnlyList<int> Vertices);

    // One ring: its facets, the curve of its design, and its two boundary loops.
    public sealed record Ring(IReadOnlyList<int> Faces, SideCurve Curve, IReadOnlyList<Boundary> Boundaries);

    // Items 1 and 2: each ring of the B-Rep, in the order of its first facet. A face of a void (turned) is in no ring, and a
    // ring touches no such face.
    public static IReadOnlyList<Ring> Of(Brep brep, IReadOnlyDictionary<FaceTag, SideCurve> curves, IReadOnlySet<int> turned)
    {
        ArgumentNullException.ThrowIfNull(brep);
        ArgumentNullException.ThrowIfNull(curves);
        ArgumentNullException.ThrowIfNull(turned);
        var rings = new List<Ring>();
        var groups = Enumerable.Range(0, brep.Faces.Count)
            .Where(f => !turned.Contains(f) && curves.TryGetValue(brep.Faces[f].Tag, out var curve) && curve.Kind == SideCurveKind.Cylinder)
            .GroupBy(f => brep.Faces[f].Tag);
        foreach (var group in groups.OrderBy(group => group.Min()))
        {
            if (Find(brep, [.. group], curves[group.Key], turned) is { } ring)
                rings.Add(ring);
        }

        return rings;
    }

    private static Ring? Find(Brep brep, IReadOnlyList<int> facets, SideCurve curve, IReadOnlySet<int> turned)
    {
        var inRing = facets.ToHashSet();
        if (facets.Count < 3 || curve.Radius.Sign <= 0 || curve.Axis.Dot(curve.Axis).IsZero || facets.Any(f => brep.Faces[f].Loops.Count != 1))
            return null;

        // The edges of the band with one facet of the ring and one other face.
        var boundary = new HashSet<(int, int)>();
        foreach (var edge in brep.Edges)
        {
            var count = edge.Faces.Count(inRing.Contains);
            if (count == 1)
                boundary.Add(Key(edge.From, edge.To));
        }

        if (boundary.Count == 0)
            return null;

        // Item 2: each boundary edge is in a whole loop of one other face, and those loops hold no other edge.
        var loops = new List<Boundary>();
        var covered = 0;
        for (var f = 0; f < brep.Faces.Count; f++)
        {
            if (inRing.Contains(f))
                continue;
            var loopsOfFace = brep.Faces[f].Loops;
            for (var l = 0; l < loopsOfFace.Count; l++)
            {
                var vertices = loopsOfFace[l].Vertices;
                var on = Enumerable.Range(0, vertices.Count).Count(i => boundary.Contains(Key(vertices[i], vertices[(i + 1) % vertices.Count])));
                if (on == 0)
                    continue;
                if (on != vertices.Count || turned.Contains(f))
                    return null;
                loops.Add(new Boundary(f, l, vertices));
                covered += on;
            }
        }

        if (loops.Count != 2 || covered != boundary.Count)
            return null;

        // Item 2: a vertex of a boundary loop is in the facets of the ring and in its own loop only, so no other face meets the
        // circle at a point.
        var corners = loops.SelectMany(loop => loop.Vertices).ToHashSet();
        if (corners.Count != loops.Sum(loop => loop.Vertices.Count))
            return null;
        for (var f = 0; f < brep.Faces.Count; f++)
        {
            if (inRing.Contains(f) || loops.Any(loop => loop.Face == f && brep.Faces[f].Loops.Count == 1))
                continue;
            var others = brep.Faces[f].Loops.Where((_, l) => !loops.Any(loop => loop.Face == f && loop.Loop == l));
            if (others.SelectMany(loop => loop.Vertices).Any(corners.Contains))
                return null;
        }

        // Item 2: each loop is in one plane at a right angle to the axis, and each vertex is at the radius.
        var axisLength = curve.Axis.Dot(curve.Axis);
        var radius = curve.Radius.ToDouble();
        foreach (var loop in loops)
        {
            var at = Along(curve, brep.Vertices[loop.Vertices[0]], axisLength);
            foreach (var v in loop.Vertices)
            {
                var p = brep.Vertices[v];
                if (Along(curve, p, axisLength) != at)
                    return null;
                var (dx, dy, dz) = (p - Centre(curve, at)).ToDoubles();
                var distance = Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
                if (Math.Abs(distance - radius) > RadiusTolerance * radius)
                    return null;
            }
        }

        if (Along(curve, brep.Vertices[loops[0].Vertices[0]], axisLength) == Along(curve, brep.Vertices[loops[1].Vertices[0]], axisLength))
            return null;
        return new Ring(facets, curve, loops);
    }

    // The parameter of the point along the axis, from the base: 0 at the base and 1 at the base plus the axis.
    public static Rational Along(SideCurve curve, Vector3R p, Rational axisLength) => (p - curve.Base).Dot(curve.Axis) / axisLength;

    // The point of the axis at the parameter.
    public static Vector3R Centre(SideCurve curve, Rational at) => curve.Base + (curve.Axis * at);

    private static (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);
}
