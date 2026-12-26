using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Ground;

// A part with its real shape. Of null: the shape is a floor (SolidShape.Plane), and Motion says how it moves (GroundPlane). The places of the shape are from the
// mass centre of the part.
public sealed record TouchingPart(string Name, GroundPart? Of, SolidShape Shape, Func<double, BodyMotion>? Motion = null);

// The names of two parts that gave no number, and of the face that nobody knows. Face null: one part is in the other one.
public sealed record UnknownPair(string First, string Second, string? Face);

// Two parts of the list that can touch, with the friction and the bounce of this run (GroundPoint).
public sealed record TouchingPair(int First, int Second, double Friction, ValueState Status, double? Bounce = null);

// The places where the real shapes of two parts can touch (docs/design/sheets/sol-chocs-marche.md, section 6.6): a corner on a face, an edge across an edge, a
// ball or a circle. The parts are not cut into convex pieces. The numbers of the places stay the same in the whole calculation, for each run.
internal sealed class SolidTouch(TouchingPart[] parts, TouchingPair[] pairs)
{
    // Below this gap, two shapes touch, in m. It is the one of GroundStep.
    public const double Touch = 1e-7;

    // A real place can be this far over the border of a face, in m. Two edges touch further than the second one from their ends: nearer, it is a corner.
    private const double OverBorder = 1e-7;
    private const double FromEnd = 3e-7;

    // The deepest place that a step still puts back, in m. A place that is deeper touches another face.
    private const double Deepest = 1e-5;

    // The edges of a corner go away from the face, or into it by less than this sine. Two faces lie one on the other when their normals are opposite within the
    // second one.
    private const double Leans = 0.02;
    private const double LiesFlat = 2e-4;

    // Two edges with a smaller sine between them are parallel.
    private const double Parallel = 1e-6;

    // A ball in a hole of many flat sides can touch each side at one time. More than this many places carry nothing more.
    private const int MostOfBall = 8;

    // Two shapes that went further than this one into the other had a touch that nobody saw, in m.
    private const double Overlap = 5e-6;

    private readonly Dictionary<(int Pair, int Kind, int First, int Second), int> ids = [];

    // One place. Gap: how far it is from the touch, in m. IsReal: the two shapes touch there when the gap is 0. Border: the distance to the end of the face or of
    // the edge, in m, below 0 outside. Out: the direction of the push, in the world. One and Two: the corner and the face, or the two
    // edges.
    public sealed record Found(ContactName Name, GroundPoint Point, double Gap, bool IsReal, double Border, Vector3D Place, Vector3D Out, string? LooksRound, int One = -1, int Two = -1)
    {
        public bool IsOnEdges { get; init; }
    }

    // The parts and the face of the last answer of Near or IsInside, if it gave no number.
    public UnknownPair? Unknown { get; private set; }

    private string? strange;

    public ValueState Status => pairs.Select(pair => pair.Status).Append(ValueState.Standard).Min();

    // All places with a gap below the reach, and those that come inside a border with a move of this size, in m.
    public List<Found>? Near(BodyMotion[][] bodies, double time, double[] reaches, out MotionFault? fault, double deepest = Deepest)
    {
        var found = new List<Found>();
        for (var i = 0; i < pairs.Length; i++)
        {
            var (first, second) = (At(pairs[i].First, bodies, time), At(pairs[i].Second, bodies, time));
            var (from, reach) = (found.Count, reaches[i]);
            if (Curves(first, second, reach) || Curves(second, first, reach))
            {
                (Unknown, fault) = (new(first.Part.Name, second.Part.Name, strange), MotionFault.UnknownShape);
                return null;
            }
            Corners(found, i, first, second, true, reach, deepest);
            Corners(found, i, second, first, false, reach, deepest);
            Edges(found, i, first, second, reach, deepest);
            if (!Rounds(found, i, first, second, true, reach, deepest) || !Rounds(found, i, second, first, false, reach, deepest))
            {
                (Unknown, fault) = (new(first.Part.Name, second.Part.Name, strange), MotionFault.UnknownShape);
                return null;
            }
            foreach (var at in found.Skip(from))
            {
                if (at is { IsReal: true, Gap: <= Touch, LooksRound: { } name })
                {
                    (Unknown, fault) = (new(first.Part.Name, second.Part.Name, name), MotionFault.LooksRound);
                    return null;
                }
            }
        }
        (Unknown, fault) = (null, null);
        return found;
    }

    // If a place is not over its face, or not between the ends of its two edges: it does not touch there. Two edges do not touch too
    // when the place on the first edge is not under the two faces of the second one. This is a short part of Near.
    public bool IsBeside(Found at, BodyMotion[][] bodies, double time)
    {
        if (at.One < 0)
            return false;
        var pair = pairs[at.Name.Pair];
        var (of, on) = (At(at.Name.IsOnFirst ? pair.First : pair.Second, bodies, time), At(at.Name.IsOnFirst ? pair.Second : pair.First, bodies, time));
        if (!at.IsOnEdges)
            return on.Shape.Inside(at.Two, on.Own(of.World(of.Shape.Corners[at.One])), OverBorder) is null;
        var (one, two) = (of.Shape.Edges[at.One], on.Shape.Edges[at.Two]);
        var along = of.Way(on.Body.Turn * two.Along);
        var across = one.Along.Cross(along);
        if (!(across.Length() >= Parallel))
            return true;
        var arm = of.Shape.Corners[one.From] - of.Own(on.World(on.Shape.Corners[two.From]));
        var (alongOne, border) = Crossing(one, two, along, across, arm);
        var place = on.Own(of.World(of.Shape.Corners[one.From] + one.Along * alongOne));
        return border < -OverBorder || Math.Max(on.Height(two.Left, place), on.Height(two.Right, place)) >= -Touch;
    }

    // A place does not touch before its two parts move this far, in m. 0: the place can touch now, or nobody calculates it.
    public double Way(Found at, BodyMotion[][] bodies, double time)
    {
        if (at.One < 0)
            return 0;
        var pair = pairs[at.Name.Pair];
        var (of, on) = (At(at.Name.IsOnFirst ? pair.First : pair.Second, bodies, time), At(at.Name.IsOnFirst ? pair.Second : pair.First, bodies, time));
        if (!at.IsOnEdges)
            return Math.Max(0, on.Height(at.Two, on.Own(of.World(of.Shape.Corners[at.One]))));
        var (one, two) = (of.Shape.Edges[at.One], on.Shape.Edges[at.Two]);
        var (from, to) = (of.Shape.Corners[one.From], of.Shape.Corners[one.From] + one.Along * one.Length);
        Vector3D On(double part) => of.Own(on.World(on.Shape.Corners[two.From] + two.Along * part));
        var (start, end, along) = (On(0), On(two.Length), of.Way(on.Body.Turn * two.Along));
        var across = one.Along.Cross(along);
        if (across.Length() >= Parallel && Crossing(one, two, along, across, from - start).Border >= 0)
            return Math.Abs((from - start).Dot(across)) / across.Length();
        double To(Vector3D place, Vector3D low, Vector3D high) => (place - SolidShape.Nearest(low, high, place)).Length();
        return Math.Min(Math.Min(To(from, start, end), To(to, start, end)), Math.Min(To(start, from, to), To(end, from, to)));
    }

    // The places that a step uses. A place that is not real and that is in its plane does not touch. Of the places of two flat faces that lie one on the other,
    // only the corners of the outline stay: the others carry nothing more. This is also true before the faces touch. The gap of two flat faces changes evenly
    // from one place to the next, so its lowest place is a corner of the outline.
    public List<Found> Used(List<Found> near)
    {
        var used = near.Where(at => at.Gap > Touch && !(at.IsReal && at.Name.Patch >= 0)).ToList();
        foreach (var patch in near.Where(at => at.IsReal && (at.Gap <= Touch || at.Name.Patch >= 0)).GroupBy(at => at.Name.Patch >= 0 ? (at.Name.Patch, "") : (-1 - at.Name.Pair, at.Point.Id)))
        {
            Found[] own = [.. patch];
            if (patch.Key.Item1 >= 0)
                used.AddRange(Outline(own));
            else if (own[0].Point.Radius > 0 && own[0].Point.Axis is null)
                used.AddRange(Spread(own));
            else
                used.AddRange(own);
        }
        return [.. used.OrderBy(at => at.Name.Id)];
    }

    // One part went into another one: an edge goes through a face, or a ball is nearer than its radius. This look does not use the places that touch, so it finds a touch that they missed.
    public bool IsInside(BodyMotion[][] bodies, double time)
    {
        foreach (var pair in pairs)
        {
            var (first, second) = (At(pair.First, bodies, time), At(pair.Second, bodies, time));
            if (!Pierces(first, second) && !Pierces(second, first))
                continue;
            Unknown = new(first.Part.Name, second.Part.Name, null);
            return true;
        }
        return false;
    }

    private readonly record struct Placed(TouchingPart Part, SolidShape Shape, BodyMotion Body)
    {
        public Vector3D World(Vector3D own) => Body.Position + Body.Turn * own;

        public Vector3D Own(Vector3D world) => Way(world - Body.Position);

        // A direction of the world, in the frame of the part.
        public Vector3D Way(Vector3D world) => new UnitQuaternion(Body.Turn.W, -Body.Turn.X, -Body.Turn.Y, -Body.Turn.Z) * world;

        public double Height(int face, Vector3D own) => Shape.Faces[face].Normal.Dot(own - Start(face));

        public Vector3D Start(int face) => Shape.Faces[face].Start;
    }

    private Placed At(int part, BodyMotion[][] bodies, double time) => new(parts[part], parts[part].Shape,
        parts[part].Of is { } of ? bodies[of.Group][of.Part] : parts[part].Motion?.Invoke(time) ?? new(default, new(1, 0, 0, 0), default, default));

    private int Id(int pair, int kind, int first, int second)
    {
        if (!ids.TryGetValue((pair, kind, first, second), out var id))
            ids[(pair, kind, first, second)] = id = ids.Count;
        return id;
    }

    private GroundPoint Point(int pair, string id, Placed of, Vector3D centre, double radius, Placed on, Vector3D at, Vector3D normal, Vector3D? axis = null, Vector3D? edge = null, Vector3D? other = null) =>
        new(id, of.Part.Of!.Value, centre, radius, new(on.Part.Of, at, normal, on.Part.Of is null ? on.Part.Motion : null, other), pairs[pair].Friction, pairs[pair].Status, axis, pairs[pair].Bounce, edge);

    // The two flat faces that lie one on the other. -1: there are none.
    private long Patch(int pair, bool isFirst, Placed of, IEnumerable<int> faces, Placed on, int face, Vector3D normal)
    {
        foreach (var own in faces)
            if ((of.Shape.Faces[own].Normal + normal).Length() < LiesFlat)
                return isFirst ? Id(pair, 9, own, face) : Id(pair, 9, face, own);
        return -1;
    }

    // Each corner of a part on each face of the other one.
    private void Corners(List<Found> found, int pair, Placed of, Placed on, bool isFirst, double reach, double deepest)
    {
        if (of.Shape.IsPlane)
            return;
        var (own, normals) = (new List<(int Face, double Gap, double Border, double Speed, bool IsReal)>(), new Vector3D[on.Shape.Faces.Length]);
        for (var face = 0; face < normals.Length; face++)
            normals[face] = of.Way(on.Body.Turn * on.Shape.Faces[face].Normal);
        var lean = Leans + reach / of.Shape.Size;
        for (var corner = 0; corner < of.Shape.Corners.Length; corner++)
        {
            if (!of.Shape.IsCorner[corner])
                continue;
            var place = of.World(of.Shape.Corners[corner]);
            var there = on.Own(place);
            own.Clear();
            for (var face = 0; face < normals.Length; face++)
            {
                var gap = on.Height(face, there);
                if (!(gap >= -deepest && gap <= reach) || on.Shape.Inside(face, there, reach) is not { } border)
                    continue;
                var lowest = of.Shape.Ways[corner].Min(way => way.Dot(normals[face]));
                if (lowest < -lean)
                    continue;
                var closing = (on.Body.Turn * on.Shape.Faces[face].Normal).Dot(GroundShapes.SpeedAt(on.Body, place) - GroundShapes.SpeedAt(of.Body, place));
                own.Add((face, gap, border, closing, border >= -OverBorder && lowest >= -Leans));
            }
            foreach (var at in own)
            {
                var (shape, normal) = (on.Shape, on.Shape.Faces[at.Face].Normal);
                var patch = Patch(pair, isFirst, of, of.Shape.Sides[corner], on, at.Face, normals[at.Face]);

                // A corner on the border of two faces touches one of them: the one that it is less deep in, then the one that it comes to more slowly.
                var isReal = at.IsReal && (at.Gap > Touch || !own.Any(other => other.IsReal && other.Gap <= Touch && other.Face != at.Face && shape.MeetOutside(other.Face, at.Face)
                    && (other.Gap > at.Gap + OverBorder || other.Gap >= at.Gap - OverBorder && (other.Speed, other.Face).CompareTo((at.Speed, at.Face)) < 0)));
                var way = on.Body.Turn * normal;
                var round = of.Shape.RoundEdges[corner].Where(edge => of.Shape.LooksRound(edge, -normals[at.Face])).Select(edge => of.Shape.Faces[of.Shape.Edges[edge].Left].Name).FirstOrDefault()
                    ?? (shape.HasRoundEdge[at.Face] ? shape.Faces[at.Face].Name : null);
                found.Add(new(new(Id(pair, isFirst ? 0 : 1, corner, at.Face), pair, isFirst, patch),
                    Point(pair, $"corner {corner}", of, of.Shape.Corners[corner], 0, on, on.Start(at.Face), normal), at.Gap, isReal, at.Border, place, way, round, corner, at.Face));
            }
        }
    }

    // Each convex edge of a part across each one of the other part.
    private void Edges(List<Found> found, int pair, Placed first, Placed second, double reach, double deepest)
    {
        if (first.Shape.IsPlane || second.Shape.IsPlane)
            return;
        var there = second.Shape.Corners.Select(corner => first.Own(second.World(corner))).ToArray();
        var turned = second.Shape.Edges.Select((edge, i) => (Number: i, edge.IsConvex, Along: first.Way(second.Body.Turn * edge.Along))).Where(edge => edge.IsConvex).ToArray();
        for (var i = 0; i < first.Shape.Edges.Length; i++)
        {
            var one = first.Shape.Edges[i];
            if (!one.IsConvex)
                continue;
            var from = first.Shape.Corners[one.From];
            foreach (var (j, _, along) in turned)
            {
                var two = second.Shape.Edges[j];
                var across = one.Along.Cross(along);
                var sine = across.Length();
                if (sine < Parallel)
                    continue;

                // The second part pushes the first one along Out, in the frame of the first part.
                Vector3D Of(Vector3D way) => first.Way(second.Body.Turn * way);
                var (left, right) = (Of(second.Shape.Faces[two.Left].Normal), Of(second.Shape.Faces[two.Right].Normal));
                var normal = across * (1 / sine);
                normal = normal.Dot(left + right) < 0 ? -normal : normal;
                var arm = from - there[two.From];
                var gap = arm.Dot(normal);
                if (!(gap >= -deepest && gap <= reach))
                    continue;
                var (alongOne, border) = Crossing(one, two, along, across, arm);
                if (border < -reach / sine)
                    continue;
                var lowest = Math.Min(Math.Min(normal.Dot(one.IntoLeft), normal.Dot(one.IntoRight)), -Math.Max(normal.Dot(Of(two.IntoLeft)), normal.Dot(Of(two.IntoRight))));
                if (lowest < -Leans - (1 / first.Shape.Size + 1 / second.Shape.Size) * reach / sine)
                    continue;
                var place = from + one.Along * alongOne;
                var (looks, name) = (first.Shape.LooksRound(i, -normal) ? first.Shape.Faces[one.Left].Name : second.Shape.LooksRound(j, second.Way(first.Body.Turn * normal)) ? second.Shape.Faces[two.Left].Name : null,
                    Id(pair, 2, i, j));

                // On two flat faces that lie one on the other, the push is along their normal. The direction across two edges has a large error there.
                var face = two.Left;
                var patch = Patch(pair, true, first, [one.Left, one.Right], second, two.Left, left);
                if (patch < 0)
                    (face, patch) = (two.Right, Patch(pair, true, first, [one.Left, one.Right], second, two.Right, right));
                if (patch >= 0)
                {
                    var flat = second.Shape.Faces[face].Normal;
                    var world = first.World(place);
                    found.Add(new(new(name, pair, true, patch), Point(pair, $"edge {i} on edge {j}", first, place, 0, second, second.Start(face), flat),
                        second.Height(face, second.Own(world)), border >= -OverBorder, border, world, second.Body.Turn * flat, looks, i, j) { IsOnEdges = true });
                    continue;
                }
                found.Add(new(new(name, pair, true, -1),
                    Point(pair, $"edge {i} on edge {j}", first, from, 0, second, second.Shape.Corners[two.From], (second.Shape.Faces[two.Left].Normal + second.Shape.Faces[two.Right].Normal).Unit(), null, one.Along, two.Along),
                    gap, border > FromEnd && lowest >= -Leans, border, first.World(place), first.Body.Turn * normal, looks, i, j) { IsOnEdges = true });
            }
        }
    }

    // Where the second edge is the nearest to the first one, from its start, and the distance to the nearest end of the two edges. Along: the way of the second one. Arm:
    // from its start to the start of the first one.
    private static (double AlongOne, double Border) Crossing(ShapeEdge one, ShapeEdge two, Vector3D along, Vector3D across, Vector3D arm)
    {
        var square = across.Dot(across);
        var (alongOne, alongTwo) = (along.Cross(arm).Dot(across) / square, one.Along.Cross(arm).Dot(across) / square);
        return (alongOne, Math.Min(Math.Min(alongOne, one.Length - alongOne), Math.Min(alongTwo, two.Length - alongTwo)));
    }

    // The balls and the circles of a part on the other one. False: nobody knows how they touch.
    private bool Rounds(List<Found> found, int pair, Placed of, Placed on, bool isFirst, double reach, double deepest)
    {
        for (var i = 0; i < of.Shape.Rounds.Length; i++)
        {
            var round = of.Shape.Rounds[i];
            var (centre, shape) = (on.Own(of.World(round.Centre)), on.Shape);
            var (kind, name) = (isFirst ? 0 : 1, round.Name);
            void Add(int type, int number, double gap, bool isReal, double border, Vector3D at, Vector3D normal, Vector3D own, Vector3D? edge, bool looks) =>
                found.Add(new(new(Id(pair, type + kind, i, number), pair, isFirst, -1), Point(pair, $"round {name} {i}", of, round.Centre, round.Radius, on, at, normal, round.Axis, null, edge), gap, isReal, border,
                    on.World(own), on.Body.Turn * normal, looks ? shape.Faces[0].Name : null));
            for (var face = 0; face < shape.Faces.Length; face++)
            {
                var normal = shape.Faces[face].Normal;
                var height = on.Height(face, centre);
                if (round.Axis is not { } axis)
                {
                    if (height - round.Radius is var gap && gap >= -deepest && gap <= reach && shape.Inside(face, centre, reach) is { } border)
                        Add(3, face, gap, border >= 0, border, on.Start(face), normal, centre - normal * height, null, shape.HasRoundEdge[face]);
                    continue;
                }
                var across = on.Way(of.Body.Turn * axis).Cross(normal).Length() * round.Radius;
                if (height - across > reach || height + across < -deepest || shape.Inside(face, centre, round.Radius + reach) is not { } inside)
                    continue;

                // The circle must be over the face with all its places, and not through it.
                if (inside < round.Radius + reach || height - across < -deepest)
                {
                    strange = shape.Faces[face].Name;
                    return false;
                }
                Add(3, face, height - across, true, inside - round.Radius, on.Start(face), normal, centre - normal * height, null, shape.HasRoundEdge[face]);
            }
            if (round.Axis is not null)
                continue;
            if (shape.Rounds.Any(other => other.Axis is null && (other.Centre - centre).Length() < other.Radius + round.Radius + reach))
            {
                strange = name;
                return false;
            }
            for (var j = 0; j < shape.Edges.Length; j++)
            {
                var edge = shape.Edges[j];
                if (!edge.IsConvex)
                    continue;
                var start = shape.Corners[edge.From];
                var along = (centre - start).Dot(edge.Along);
                var foot = start + edge.Along * along;
                var gap = (centre - foot).Length() - round.Radius;
                var border = Math.Min(along, edge.Length - along);
                if (!(gap >= -deepest && gap <= reach) || border < -reach)
                    continue;
                var out1 = (centre - foot).Unit();
                var lean = Math.Max(out1.Dot(edge.IntoLeft), out1.Dot(edge.IntoRight));
                if (lean <= 2 * reach / round.Radius)
                    Add(5, j, gap, border > 0 && lean < 0, border, foot, out1, foot, edge.Along, shape.LooksRound(j, out1));
            }
            for (var j = 0; j < shape.Corners.Length; j++)
            {
                if (!shape.IsCorner[j])
                    continue;
                var arm = centre - shape.Corners[j];
                var gap = arm.Length() - round.Radius;
                if (!(gap >= -deepest && gap <= reach))
                    continue;
                var out1 = arm.Unit();
                var lean = shape.Ways[j].Max(way => way.Dot(out1));
                if (lean <= 2 * reach / round.Radius)
                    Add(7, j, gap, lean <= 0, double.PositiveInfinity, shape.Corners[j], out1, shape.Corners[j], default(Vector3D), shape.RoundEdges[j].Any(edge => shape.LooksRound(edge, out1)));
            }
        }
        return true;
    }

    // Something of the other part is near a curved face: nobody knows how they touch.
    private bool Curves(Placed of, Placed on, double reach)
    {
        foreach (var curve in of.Shape.Curves)
        {
            var centre = on.Own(of.World(curve.Centre));
            var most = curve.Reach + reach;
            if (on.Shape.IsPlane || !(on.Shape.Edges.Any(edge => (SolidShape.Nearest(on.Shape.Corners[edge.From], on.Shape.Corners[edge.To], centre) - centre).Length() < most)
                || on.Shape.Curves.Any(other => (other.Centre - centre).Length() < most + other.Reach) || on.Shape.Rounds.Any(other => (other.Centre - centre).Length() < most + other.Radius)))
                continue;
            strange = curve.Name;
            return true;
        }
        return false;
    }

    // The outer corners of the places of one patch.
    private static IEnumerable<Found> Outline(Found[] own)
    {
        if (own.Length < 3)
            return own;
        var up = own[0].Out;
        var x = GroundShapes.Side(up);
        var y = up.Cross(x);
        var at = own.Select(one => (Of: one, X: x.Dot(one.Place - own[0].Place), Y: y.Dot(one.Place - own[0].Place))).OrderBy(one => one.X).ThenBy(one => one.Y).ThenBy(one => one.Of.Name.Id).ToArray();
        var size = at.Max(one => Math.Max(Math.Abs(one.X), Math.Abs(one.Y)));
        List<Found> Half(IEnumerable<(Found Of, double X, double Y)> all)
        {
            var kept = new List<(Found Of, double X, double Y)>();
            foreach (var one in all)
            {
                while (kept.Count > 1 && (kept[^1].X - kept[^2].X) * (one.Y - kept[^2].Y) - (kept[^1].Y - kept[^2].Y) * (one.X - kept[^2].X) <= 1e-9 * size * size)
                    kept.RemoveAt(kept.Count - 1);
                kept.Add(one);
            }
            return [.. kept.SkipLast(1).Select(one => one.Of)];
        }
        return Half(at).Concat(Half(at.Reverse())).DistinctBy(one => one.Name.Id);
    }

    // The places of a ball with the directions that are the furthest from each other.
    private static IEnumerable<Found> Spread(Found[] own)
    {
        var kept = new List<Found> { own[0] };
        foreach (var _ in own.Skip(1))
        {
            var next = own.MaxBy(one => kept.Min(other => (one.Out - other.Out).Length()))!;
            if (kept.Count == MostOfBall || kept.Min(other => (next.Out - other.Out).Length()) < Parallel)
                break;
            kept.Add(next);
        }
        return kept;
    }

    private static bool Pierces(Placed of, Placed on)
    {
        if (on.Shape.IsPlane)
            return of.Shape.Lowest(of.Way(on.Body.Turn * on.Shape.Faces[0].Normal)) + (on.Body.Turn * on.Shape.Faces[0].Normal).Dot(of.Body.Position - on.World(on.Start(0))) < -Overlap;
        if (of.Shape.IsPlane)
            return false;
        if (of.Shape.Rounds.Any(ball => ball.Axis is null && on.Shape.DistanceTo(on.Own(of.World(ball.Centre))) < ball.Radius - Overlap))
            return true;

        // A ball or a circle that is wholly inside is near no face.
        if (of.Shape.Rounds.Select(round => on.Own(of.World(round.Centre))).Any(centre => on.Shape.IsIn(centre) && on.Shape.DistanceTo(centre) > Overlap))
            return true;

        // A typed wheel has no edge. When a thin plate cuts it between its two rims, far from each border of the plate, the line between the two centres goes through the plate.
        if (of.Shape is { Corners.Length: 0, Rounds: [{ Axis: not null } one, { Axis: not null } two] })
        {
            var (from, to) = (on.Own(of.World(one.Centre)), on.Own(of.World(two.Centre)));

            // The centre of a rim can lie exactly in a face of the other part, so this look is a little more inside the wheel.
            var inner = (to - from) * Math.Min(0.5, 3 * Overlap / (to - from).Length());
            if (IsDeep(on.Shape, from + inner) || IsDeep(on.Shape, to - inner))
                return true;
            for (var face = 0; face < on.Shape.Faces.Length; face++)
            {
                var (first, last) = (on.Height(face, from), on.Height(face, to));
                if (first < 0 != last < 0 && Math.Min(Math.Abs(first), Math.Abs(last)) > Overlap && on.Shape.Inside(face, from + (to - from) * (first / (first - last)), Overlap) is not null)
                    return true;
            }
        }
        Vector3D[] there = [.. of.Shape.Corners.Select(corner => on.Own(of.World(corner)))];
        double[][] heights = [.. on.Shape.Faces.Select((_, face) => there.Select(at => on.Height(face, at)).ToArray())];
        foreach (var edge in of.Shape.Edges)
        {
            // An edge in a face of the other part can be a rounding outside its box.
            if (!AreNear(Box(there[edge.From], there[edge.To]), on.Shape.Box, Overlap))
                continue;

            // Where the edge meets the faces of the other part. Between two of these places it is inside or outside, and its middle says which one.
            var crossings = new List<double> { 0, 1 };
            for (var face = 0; face < heights.Length; face++)
            {
                var (from, to) = (heights[face][edge.From], heights[face][edge.To]);
                if (from < 0 != to < 0 && from / (from - to) is var at && on.Shape.Inside(face, there[edge.From] + (there[edge.To] - there[edge.From]) * at, Overlap) is not null)
                    crossings.Add(at);
            }
            crossings.Sort();
            for (var i = 1; i < crossings.Count; i++)
            {
                var middle = there[edge.From] + (there[edge.To] - there[edge.From]) * ((crossings[i - 1] + crossings[i]) / 2);
                if (on.Shape.IsIn(middle) && on.Shape.DistanceTo(middle) > Overlap)
                    return true;

                // The edges of two equal parts can lie exactly in the faces of each other, so this look is 3 * Overlap below the two faces of the edge.
                var (left, right) = (of.Shape.Faces[edge.Left].Normal, of.Shape.Faces[edge.Right].Normal);
                if (IsDeep(on.Shape, middle - on.Way(of.Body.Turn * (left + right)) * (3 * Overlap / Math.Max(1e-3, 1 + left.Dot(right)))))
                    return true;
            }
        }
        return false;
    }

    // Two parts that only touch can overlap by a little, so a place that is moved inside its own part has this larger limit.
    private static bool IsDeep(SolidShape shape, Vector3D place) => shape.IsIn(place) && shape.DistanceTo(place) > 2 * Overlap;

    private static (Vector3D Low, Vector3D High) Box(Vector3D one, Vector3D two) =>
        (new(Math.Min(one.X, two.X), Math.Min(one.Y, two.Y), Math.Min(one.Z, two.Z)), new(Math.Max(one.X, two.X), Math.Max(one.Y, two.Y), Math.Max(one.Z, two.Z)));

    private static (Vector3D Low, Vector3D High) Box(Vector3D[] at) =>
        at.Length == 0 ? default : (new(at.Min(one => one.X), at.Min(one => one.Y), at.Min(one => one.Z)), new(at.Max(one => one.X), at.Max(one => one.Y), at.Max(one => one.Z)));

    private static bool AreNear((Vector3D Low, Vector3D High) one, (Vector3D Low, Vector3D High) two, double reach) =>
        one.Low.X <= two.High.X + reach && two.Low.X <= one.High.X + reach && one.Low.Y <= two.High.Y + reach && two.Low.Y <= one.High.Y + reach
        && one.Low.Z <= two.High.Z + reach && two.Low.Z <= one.High.Z + reach;
}
