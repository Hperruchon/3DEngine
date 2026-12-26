using Design.Core.Drawing;
using Design.Kernel;

namespace Design.Core.Export;

// ADR-0270 items 1 and 2 (phase K6e, TASK-0587): the rings of a B-Rep that the STEP file writes as one CYLINDRICAL_SURFACE. A
// ring is the set of the plane facets of one face of the design whose curve is a cylinder (KernelProjection.Curves), when the
// facets make one band of the whole turn: its boundary is two whole loops of two other faces, each loop in one plane at a right
// angle to the axis, with each vertex at the radius. Any other set of facets stays planes, as before K6e. The search is exact,
// except the check of the radius, which reads doubles with a tolerance, and the check of the plane of a loop (Level).
internal static class StepRings
{
    // Item 2: the largest difference between the distance of a vertex from the axis and the radius, relative to the radius.
    public const double RadiusTolerance = 1e-9;

    // ADR-0304 item 8 (row B3.2, TASK-0666): the largest difference between two vertices of one arc along the axis, relative to the radius. The turn
    // of a body has the rounding of nine doubles, about 1e-16, so its faces are not exactly square to its axes.
    private static readonly Rational LevelTolerance = new(1, 100_000_000_000_000);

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
            if (Find(brep, [.. group], curves[group.Key], turned) is { } ring && !ring.Boundaries.Any(loop => Crossed(brep, curves, loop.Face, [.. loop.Vertices, loop.Vertices[0]], ring.Curve, [])))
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
                if (!Level(curve, p, at, axisLength))
                    return null;
                var (dx, dy, dz) = (p - Centre(curve, at)).ToDoubles();
                var distance = Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
                if (Math.Abs(distance - radius) > RadiusTolerance * radius)
                    return null;
            }
        }

        if (Level(curve, brep.Vertices[loops[0].Vertices[0]], Along(curve, brep.Vertices[loops[1].Vertices[0]], axisLength), axisLength))
            return null;
        return new Ring(facets, curve, loops);
    }

    // ADR-0271 item 1 (phase K6f, TASK-0588): one side of a band: the other face that shares it, its vertices in the turn of the
    // facets of the band, and true for an arc of the circle, false for one line along the axis. ADR-0304 item 10: Side is the name of the other face
    // when it is a curve that has more than one facet on the side, and Face is then its first facet. Such an arc is the circle of a ball, or the
    // ellipse where two cylinders meet in a mitre.
    public sealed record Run(int Face, IReadOnlyList<int> Vertices, bool Arc)
    {
        public FaceTag? Side { get; init; }

        public Ellipse? Mitre { get; init; }
    }

    // ADR-0304 item 10: the ellipse of two cylinders of one radius whose axes cross at a right angle: its centre, the normal of its plane and its long
    // axis. Its short half axis is the radius, and its long one the radius times the root of 2.
    public sealed record Ellipse(Vector3R Centre, Vector3R Normal, Vector3R Long);

    // ADR-0271 item 1: one band: the facets of a part of the turn of a cylinder, the curve of its design, and its four sides in
    // the turn of its facets: an arc, a line, an arc and a line. ADR-0304 item 10: the ball of a corner is a band too, with a Sphere and three arcs.
    public sealed record Band(IReadOnlyList<int> Faces, SideCurve Curve, IReadOnlyList<Run> Runs)
    {
        // ADR-0272 item 1 (phase K6g, TASK-0589): the end vertices of the arcs that a cut along the axis put on a chord, and the
        // place of each on the circle. The file writes each such vertex at that place.
        public IReadOnlyDictionary<int, (double X, double Y, double Z)> Moved { get; init; } = new Dictionary<int, (double X, double Y, double Z)>();
    }

    // ADR-0271 items 1 and 2: each band of the B-Rep, in the order of its first facet: a set of facets of one cylinder of the
    // design that is no ring of Of and that makes one band of a part of the turn. Any other set of facets stays planes. ADR-0304 item 8: two
    // cylinders can meet on one line. When a band moves an end of this line, the later band stays planes, because the file has one place for it.
    public static IReadOnlyList<Band> Bands(Brep brep, IReadOnlyDictionary<FaceTag, SideCurve> curves, IReadOnlySet<int> turned)
    {
        ArgumentNullException.ThrowIfNull(brep);
        ArgumentNullException.ThrowIfNull(curves);
        ArgumentNullException.ThrowIfNull(turned);
        var bands = new List<Band>();
        var groups = Enumerable.Range(0, brep.Faces.Count)
            .Where(f => !turned.Contains(f) && curves.TryGetValue(brep.Faces[f].Tag, out var curve) && curve.Kind is SideCurveKind.Cylinder or SideCurveKind.Sphere)
            .GroupBy(f => brep.Faces[f].Tag);
        foreach (var group in groups.OrderBy(group => group.Min()))
        {
            IReadOnlyList<int> facets = [.. group];
            var curve = curves[group.Key];
            var found = curve.Kind == SideCurveKind.Sphere ? Eighth(brep, facets, curves) : Find(brep, facets, curve, turned) is null ? Part(brep, facets, curves) : null;
            if (found is { } band && !bands.Any(kept => Moves(kept, band) || Moves(band, kept)))
                bands.Add(band);
        }

        // ADR-0304 item 10: the file has one curve for the two faces of a side, so a band whose neighbour stays planes stays planes too.
        while (bands.RemoveAll(band => band.Runs.Any(run => run.Side is { } side && !bands.Any(other => Tag(other) == side && other.Runs.Any(back => back.Side == Tag(band) && back.Vertices.SequenceEqual(run.Vertices.Reverse()))))) > 0)
        {
        }

        return bands;

        static bool Moves(Band band, Band other) => other.Runs.Any(run => run.Vertices.Any(band.Moved.ContainsKey));

        FaceTag Tag(Band band) => brep.Faces[band.Faces[0]].Tag;
    }

    // ADR-0304 item 10: the ball of a corner: its facets have three sides, each of them the arc of a cylinder, with each vertex at the radius.
    private static Band? Eighth(Brep brep, IReadOnlyList<int> facets, IReadOnlyDictionary<FaceTag, SideCurve> curves)
    {
        var curve = curves[brep.Faces[facets[0]].Tag];
        if (facets.Count < 2 || facets.Any(f => brep.Faces[f].Loops.Count != 1) || Sides(brep, facets, curves) is not { Count: 3 } sides)
            return null;
        if (sides.Any(side => side.Tag is not { } tag || curves[tag].Kind != SideCurveKind.Cylinder))
            return null;
        var (radius, centre) = (curve.Radius.ToDouble(), curve.Base);
        if (facets.SelectMany(f => brep.Faces[f].Loops[0].Vertices).Any(v => Math.Abs(Distance(brep.Vertices[v], centre) - radius) > RadiusTolerance * radius))
            return null;
        return new Band(facets, curve, [.. sides.Select(side => new Run(side.Face, side.Vertices, true) { Side = side.Tag })]);
    }

    // The sides of a set of facets in the turn of its loops: each run of edges with one other face, or with the facets of one curve, or null when the
    // edges with one facet of the set make no cycle. Tag is the name of the curve when the run has more than one of its facets.
    private static List<(int Face, FaceTag? Tag, IReadOnlyList<int> Vertices)>? Sides(Brep brep, IReadOnlyList<int> facets, IReadOnlyDictionary<FaceTag, SideCurve> curves)
    {
        var inBand = facets.ToHashSet();
        var facesOf = brep.Edges.ToDictionary(edge => Key(edge.From, edge.To), edge => edge.Faces);

        // The cycle of the boundary, in the turn of the loops of the facets.
        var next = new Dictionary<int, (int To, int Face)>();
        foreach (var f in facets)
        {
            var loop = brep.Faces[f].Loops[0].Vertices;
            for (var i = 0; i < loop.Count; i++)
            {
                var (a, b) = (loop[i], loop[(i + 1) % loop.Count]);
                var faces = facesOf[Key(a, b)];
                if (faces.Count(inBand.Contains) != 1)
                    continue;
                if (faces.Count != 2 || !next.TryAdd(a, (b, faces.Single(face => !inBand.Contains(face)))))
                    return null;
            }
        }

        if (next.Count < 3)
            return null;
        var cycle = new List<(int From, int To, int Face)>();
        var at = next.Keys.Min();
        do
        {
            if (!next.TryGetValue(at, out var step) || cycle.Count > next.Count)
                return null;
            cycle.Add((at, step.To, step.Face));
            at = step.To;
        }
        while (at != cycle[0].From);
        if (cycle.Count != next.Count)
            return null;

        // The runs: the cycle from a change of the other face, cut at each change.
        var start = Enumerable.Range(0, cycle.Count).FirstOrDefault(i => !One(cycle[i].Face, cycle[(i + cycle.Count - 1) % cycle.Count].Face), -1);
        if (start < 0)
            return null;
        var sides = new List<(int Face, FaceTag? Tag, IReadOnlyList<int> Vertices)>();
        var vertices = new List<int>();
        var tag = (FaceTag?)null;
        for (var i = 0; i < cycle.Count; i++)
        {
            var edge = cycle[(start + i) % cycle.Count];
            if (vertices.Count == 0)
                vertices.Add(edge.From);
            vertices.Add(edge.To);
            var after = cycle[(start + i + 1) % cycle.Count].Face;
            if (i == cycle.Count - 1 || !One(edge.Face, after))
            {
                sides.Add((edge.Face, tag, [.. vertices]));
                vertices.Clear();
                tag = null;
            }
            else if (after != edge.Face)
            {
                tag = brep.Faces[after].Tag;
            }
        }

        return sides;

        bool One(int a, int b) => a == b || (brep.Faces[a].Tag == brep.Faces[b].Tag && curves.TryGetValue(brep.Faces[a].Tag, out var curve) && curve.Kind is SideCurveKind.Cylinder or SideCurveKind.Sphere);
    }

    // The ellipse of the points when they are on the two cylinders, in one of the two planes where the cylinders meet, or null.
    private static Ellipse? Mitred(Brep brep, SideCurve curve, SideCurve other, IReadOnlyList<int> vertices)
    {
        var (length, otherLength, radius) = (curve.Axis.Dot(curve.Axis), other.Axis.Dot(other.Axis), curve.Radius.ToDouble());
        if (other.Kind != SideCurveKind.Cylinder || other.Radius != curve.Radius || otherLength.IsZero)
            return null;
        var centre = Centre(curve, Along(curve, other.Base, length));
        var (a, b) = (curve.Axis * Rational.FromDouble(1 / Math.Sqrt(length.ToDouble())), other.Axis * Rational.FromDouble(1 / Math.Sqrt(otherLength.ToDouble())));
        if (Math.Abs(a.Dot(b).ToDouble()) > RadiusTolerance || Distance(centre, Centre(other, Along(other, centre, otherLength))) > RadiusTolerance * radius)
            return null;
        if (vertices.Any(v => !OnCircle(brep, curve, v, length, radius) || !OnCircle(brep, other, v, otherLength, radius)))
            return null;
        foreach (var along in new[] { a + b, a - b })
        {
            var normal = a.Cross(b).Cross(along);
            if (vertices.All(v => Math.Abs((brep.Vertices[v] - centre).Dot(normal).ToDouble()) <= RadiusTolerance * radius))
                return new Ellipse(centre, normal, along);
        }

        return null;
    }

    // ADR-0271 item 2: the conditions of a band. The edges with one facet of the set make one cycle in the turn of the facets;
    // the cycle has four runs of one other face each: an arc in one plane at a right angle to the axis, one line, the other arc
    // in another such plane, and one line. Each vertex of an arc is at the radius and turns the same way about the axis, and a
    // vertex inside an arc is in no face but the facets and the face of its arc.
    private static Band? Part(Brep brep, IReadOnlyList<int> facets, IReadOnlyDictionary<FaceTag, SideCurve> curves)
    {
        var inBand = facets.ToHashSet();
        var curve = curves[brep.Faces[facets[0]].Tag];
        if (facets.Count < 2 || curve.Radius.Sign <= 0 || curve.Axis.Dot(curve.Axis).IsZero || facets.Any(f => brep.Faces[f].Loops.Count != 1))
            return null;
        if (Sides(brep, facets, curves) is not { Count: 4 } sides)
            return null;
        var axisLength = curve.Axis.Dot(curve.Axis);
        var runs = new List<Run>();
        foreach (var (face, tag, vertices) in sides)
        {
            var plane = vertices.All(v => Level(curve, brep.Vertices[v], Along(curve, brep.Vertices[vertices[0]], axisLength), axisLength));
            var other = tag is null ? null : curves[tag];
            var mitre = other is null || plane ? null : Mitred(brep, curve, other, vertices);

            // An arc on a curve is on a ball with its centre on the axis, or it is a mitre.
            if (other is not null ? mitre is null && !(plane && other.Kind == SideCurveKind.Sphere && other.Radius == curve.Radius && Distance(other.Base, Centre(curve, Along(curve, brep.Vertices[vertices[0]], axisLength))) <= RadiusTolerance * curve.Radius.ToDouble()) : !plane && vertices.Count != 2)
                return null;
            runs.Add(new Run(face, vertices, plane || mitre is not null) { Side = tag, Mitre = mitre });
        }

        if (!runs[0].Arc)
            runs = [.. runs.Skip(1), runs[0]];
        if (!runs[0].Arc || runs[1].Arc || !runs[2].Arc || runs[3].Arc)
            return null;
        if (Level(curve, brep.Vertices[runs[0].Vertices[0]], Along(curve, brep.Vertices[runs[2].Vertices[0]], axisLength), axisLength))
            return null;

        // ADR-0272 items 1 and 2: a line along the axis whose ends are not at the radius is the trace of a plane cut. Each of its
        // ends moves in the plane of its arc and in the plane of the cut to the nearer point of the circle, by no more than the
        // length of the edge of the arc at that end.
        var radius = curve.Radius.ToDouble();
        var moved = new Dictionary<int, (double X, double Y, double Z)>();
        foreach (var line in runs.Where(run => !run.Arc))
        {
            var (a, b) = (line.Vertices[0], line.Vertices[1]);
            if (OnCircle(brep, curve, a, axisLength, radius) && OnCircle(brep, curve, b, axisLength, radius))
                continue;
            if (!(brep.Vertices[b] - brep.Vertices[a]).Cross(curve.Axis).Dot((brep.Vertices[b] - brep.Vertices[a]).Cross(curve.Axis)).IsZero)
                return null;
            foreach (var v in new[] { a, b })
            {
                var arc = runs.Single(run => run.Arc && (run.Vertices[0] == v || run.Vertices[^1] == v));
                if (arc.Side is not null)
                    return null;
                var neighbour = arc.Vertices[0] == v ? arc.Vertices[1] : arc.Vertices[^2];

                // Finding E276 of the codebase review of 2026-12-19 (P0.225, TASK-0591): a moved vertex is in the band, the face of
                // its arc and the face of its line only, so no line of a fourth face starts at the moved point and misses its end.
                if (!Corner(brep, v, inBand, arc.Face, line.Face))
                    return null;
                if (Onto(brep, curve, v, brep.Faces[line.Face].Plane.Normal, axisLength, radius, Distance(brep.Vertices[v], brep.Vertices[neighbour])) is not { } place)
                    return null;
                moved[v] = place;
            }
        }

        // Each vertex of an arc at the radius, and each arc turns one way about the axis.
        foreach (var run in runs.Where(run => run.Arc))
        {
            var centre = Centre(curve, Along(curve, brep.Vertices[run.Vertices[0]], axisLength));
            int? sign = null;
            for (var i = 0; i < run.Vertices.Count; i++)
            {
                var p = brep.Vertices[run.Vertices[i]];
                if (!moved.ContainsKey(run.Vertices[i]) && !OnCircle(brep, curve, run.Vertices[i], axisLength, radius))
                    return null;
                if (i == 0)
                    continue;
                var turn = (brep.Vertices[run.Vertices[i - 1]] - centre).Cross(p - centre).Dot(curve.Axis).Sign;
                if (turn == 0 || (sign is { } s && s != turn))
                    return null;
                sign = turn;
            }
        }

        // A vertex inside an arc is in the facets and in the face of its arc only.
        foreach (var run in runs.Where(run => run.Arc))
        {
            var inside = run.Vertices.Skip(1).SkipLast(1).ToHashSet();
            for (var f = 0; f < brep.Faces.Count; f++)
            {
                if (inBand.Contains(f) || f == run.Face || brep.Faces[f].Tag == run.Side)
                    continue;
                if (brep.Faces[f].Loops.SelectMany(loop => loop.Vertices).Any(inside.Contains))
                    return null;
            }

            if (run.Side is null && brep.Faces[run.Face].Loops.SelectMany(loop => loop.Vertices).Count(inside.Contains) != inside.Count)
                return null;
        }

        return runs.Any(run => run.Arc && run.Side is null && Crossed(brep, curves, run.Face, run.Vertices, curve, moved.Keys)) ? null : new Band(facets, curve, runs) { Moved = moved };
    }

    // ADR-0304 items 4 and 8 (TASK-1650): true when the true arc goes past another edge of its plane face, or past the true arc of that edge. The arc
    // goes past each of its chords, so an edge of a chamfer beside a hole can be between the chord and the arc.
    private static bool Crossed(Brep brep, IReadOnlyDictionary<FaceTag, SideCurve> curves, int face, IReadOnlyList<int> arc, SideCurve curve, IReadOnlyCollection<int> moved)
    {
        var axisLength = curve.Axis.Dot(curve.Axis);
        var centre = Centre(curve, Along(curve, brep.Vertices[arc[0]], axisLength));
        var radius = curve.Radius.ToDouble();
        var chords = arc.Zip(arc.Skip(1)).ToList();
        var own = chords.Select(chord => Key(chord.First, chord.Second)).ToHashSet();
        var others = brep.Faces[face].Loops.SelectMany(loop => loop.Vertices.Select((v, i) => (From: v, To: loop.Vertices[(i + 1) % loop.Vertices.Count])))
            .Where(edge => !own.Contains(Key(edge.From, edge.To)) && !moved.Contains(edge.From) && !moved.Contains(edge.To))
            .Select(edge => (edge.From, edge.To, A: At(edge.From), B: At(edge.To))).ToList();
        foreach (var (from, to) in chords)
        {
            // The direction out of the circle at a right angle to the chord.
            var (a, b) = (At(from), At(to));
            var outward = (X: a.X + b.X, Y: a.Y + b.Y, Z: a.Z + b.Z);
            var limit = Dot(outward, a);
            foreach (var (first, second, p, q) in others)
            {
                // The part of the edge past the chord, and its nearest point to the centre.
                var (h, k) = (Dot(outward, p) - limit, Dot(outward, q) - limit);
                if (h <= 0 && k <= 0)
                    continue;
                var along = (X: q.X - p.X, Y: q.Y - p.Y, Z: q.Z - p.Z);
                var length = Dot(along, along);
                var (low, high) = (h < 0 ? h / (h - k) : 0, k < 0 ? h / (h - k) : 1);
                var part = Math.Min(high, Math.Max(low, -Dot(p, along) / length));
                var near = (X: p.X + (part * along.X), Y: p.Y + (part * along.Y), Z: p.Z + (part * along.Z));
                var gap = Math.Sqrt(Dot(near, near)) - radius;
                if (gap < -RadiusTolerance * radius)
                    return true;
                if (gap * gap * 4 < length && !arc.Contains(first) && !arc.Contains(second) && gap < Depth(first, second, length))
                    return true;
            }
        }

        return false;

        (double X, double Y, double Z) At(int v) => (brep.Vertices[v] - centre).ToDoubles();

        static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

        // How far the true round of the other face of an edge can go past the edge.
        double Depth(int first, int second, double length)
        {
            var depth = 0.0;
            foreach (var f in brep.Edges.Where(edge => Key(edge.From, edge.To) == Key(first, second)).SelectMany(edge => edge.Faces))
            {
                if (curves.TryGetValue(brep.Faces[f].Tag, out var other) && other.Radius.ToDouble() is var r and > 0)
                    depth = Math.Max(depth, r * r * 4 > length ? r - Math.Sqrt((r * r) - (length / 4)) : r);
            }

            return depth;
        }
    }

    // P0.225: true when each face that holds the vertex is a facet of the band, the face of its arc or the face of its line.
    internal static bool Corner(Brep brep, int v, IReadOnlySet<int> band, int arcFace, int lineFace)
    {
        for (var f = 0; f < brep.Faces.Count; f++)
        {
            if (band.Contains(f) || f == arcFace || f == lineFace)
                continue;
            if (brep.Faces[f].Loops.Any(loop => loop.Vertices.Contains(v)))
                return false;
        }

        return true;
    }

    private static bool OnCircle(Brep brep, SideCurve curve, int v, Rational axisLength, double radius)
    {
        var p = brep.Vertices[v];
        var (dx, dy, dz) = (p - Centre(curve, Along(curve, p, axisLength))).ToDoubles();
        return Math.Abs(Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz)) - radius) <= RadiusTolerance * radius;
    }

    private static double Distance(Vector3R a, Vector3R b)
    {
        var (dx, dy, dz) = (b - a).ToDoubles();
        return Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
    }

    // ADR-0272 item 1: the point of the circle in the plane of the vertex at a right angle to the axis and in the plane of the
    // cut through the vertex, nearer to the vertex; null when there is none, or when it is farther than the limit. The line of
    // the two planes has the direction w = axis x normal, and |d + t w| = radius gives t, with only + - * / and sqrt.
    private static (double X, double Y, double Z)? Onto(Brep brep, SideCurve curve, int v, Vector3R normal, Rational axisLength, double radius, double limit)
    {
        var p = brep.Vertices[v];
        var (dx, dy, dz) = (p - Centre(curve, Along(curve, p, axisLength))).ToDoubles();
        var (wx, wy, wz) = curve.Axis.Cross(normal).ToDoubles();
        var ww = (wx * wx) + (wy * wy) + (wz * wz);
        if (ww == 0)
            return null;
        var dw = (dx * wx) + (dy * wy) + (dz * wz);
        var dd = (dx * dx) + (dy * dy) + (dz * dz);
        var discriminant = (dw * dw) - (ww * (dd - (radius * radius)));
        if (discriminant < 0)
            return null;
        var root = Math.Sqrt(discriminant);
        var (t1, t2) = ((-dw + root) / ww, (-dw - root) / ww);
        var t = Math.Abs(t1) <= Math.Abs(t2) ? t1 : t2;
        if (Math.Abs(t) * Math.Sqrt(ww) > limit)
            return null;
        var (px, py, pz) = p.ToDoubles();
        return (px + (t * wx), py + (t * wy), pz + (t * wz));
    }

    // The parameter of the point along the axis, from the base: 0 at the base and 1 at the base plus the axis.
    public static Rational Along(SideCurve curve, Vector3R p, Rational axisLength) => (p - curve.Base).Dot(curve.Axis) / axisLength;

    // True when the point is in the plane at a right angle to the axis at the parameter, within LevelTolerance.
    private static bool Level(SideCurve curve, Vector3R p, Rational at, Rational axisLength)
    {
        var gap = Along(curve, p, axisLength) - at;
        return gap * gap * axisLength <= LevelTolerance * LevelTolerance * curve.Radius * curve.Radius;
    }

    // The point of the axis at the parameter.
    public static Vector3R Centre(SideCurve curve, Rational at) => curve.Base + (curve.Axis * at);

    private static (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);
}
