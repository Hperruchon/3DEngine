namespace Design.Mechanics.Ground;

// One flat face. Its loops go around with the material on their left, as a person sees it from outside: an outer loop turns to the left, a hole to the right.
public sealed record ShapeFace(string Name, Vector3D Normal, IReadOnlyList<IReadOnlyList<int>> Loops);

// A true ball (no axis), or a true circle at the end of a cylinder or of a cone.
public sealed record ShapeRound(string Name, Vector3D Centre, double Radius, Vector3D? Axis = null)
{
    // The smallest direction x place, in m.
    public double Lowest(Vector3D direction) => Centre.Dot(direction) - Radius * (Axis is { } axis ? axis.Cross(direction).Length() : direction.Length());
}

// A curved face that is not a whole ball, with a ball around it. Only its circles can touch, and only on a flat face that goes past this ball.
public sealed record ShapeCurve(string Name, Vector3D Centre, double Reach);

// The real shape of a part, in m, from its mass centre and in its own axes (docs/design/sheets/sol-chocs-marche.md, section 6.6).
public sealed class SolidShape
{
    // Tiles whose corners are all this near to one plane are one flat face, in m: half of the gap where two parts touch. The numbers of an STL file have a rounding.
    private const double SamePlane = 5e-8;

    // The sine and the cosine of 15 degrees. Faces that turn by less than this from one to the next can be a drawing of a round face.
    private const double RoundSine = 0.25881904510252074;
    private const double RoundCosine = 0.96592582628906831;

    // The directions of the lines that say if a place is inside: no part has a face along each of them.
    private static readonly Vector3D[] Lines = [new(0.36, 0.48, 0.8), new(-0.64, 0.6, 0.48), new(0.6, -0.8, 0.05), new(-0.28, -0.05, -0.96)];

    // onCurve      the corners that are on a curved face. Its circles touch in their place.
    // asksRound    nobody said if small turns between two faces are a drawing of a round face.
    public SolidShape(
        IReadOnlyList<Vector3D> corners, IReadOnlyList<ShapeFace> faces, IReadOnlyList<ShapeRound>? rounds = null, IReadOnlyList<ShapeCurve>? curves = null,
        IReadOnlySet<int>? onCurve = null, bool asksRound = false)
    {
        (Corners, Rounds, Curves, AsksRound) = ([.. corners], [.. rounds ?? []], [.. curves ?? []], asksRound);
        OnCurve = [.. corners.Select((_, i) => onCurve?.Contains(i) == true)];
        if (!faces.All(face => Math.Abs(face.Normal.Length() - 1) < 1e-9 && face.Loops.Count > 0 && face.Loops.All(loop => loop.Count > 2 && loop.All(at => at >= 0 && at < Corners.Length))))
            throw new ArgumentException("A normal has the length 1, and a loop has three corners or more of the list.", nameof(faces));
        if (!Rounds.All(round => round.Radius > 0 && double.IsFinite(round.Radius) && (round.Axis is not { } axis || Math.Abs(axis.Length() - 1) < 1e-9)))
            throw new ArgumentException("A round has a radius above 0, and its axis has the length 1.", nameof(rounds));
        if (Curves.Length == 0 && Rounds.Any(round => round.Axis is not null))
            throw new ArgumentException("A circle is at the end of a curved face, and the list of the curved faces is empty.", nameof(curves));

        var sides = new Dictionary<(int From, int To), int>();
        for (var tile = 0; tile < faces.Count; tile++)
        {
            foreach (var (from, to) in Around(faces[tile]))
                if (!sides.TryAdd((from, to), tile))
                    throw new ArgumentException("Two faces go along one edge in the same direction.", nameof(faces));
        }
        if (sides.Keys.Any(side => !sides.ContainsKey((side.To, side.From)) && !(OnCurve[side.From] && OnCurve[side.To])))
            throw new ArgumentException("An edge has one face only: the shape is open.", nameof(faces));

        // The largest tile gives the plane of a flat face.
        var (of, whole) = (new int[faces.Count], new List<SolidFace>());
        Array.Fill(of, -1);
        foreach (var first in Enumerable.Range(0, faces.Count).OrderByDescending(tile => Around(faces[tile]).Aggregate(default(Vector3D), (sum, side) =>
            sum + (Corners[side.From] - Corners[faces[tile].Loops[0][0]]).Cross(Corners[side.To] - Corners[faces[tile].Loops[0][0]])).Dot(faces[tile].Normal)).ThenBy(tile => tile))
        {
            if (of[first] >= 0)
                continue;
            var (normal, start) = (faces[first].Normal, Corners[faces[first].Loops[0][0]]);
            var (tiles, next) = (new List<int>(), new Queue<int>([first]));
            of[first] = whole.Count;
            while (next.TryDequeue(out var tile))
            {
                tiles.Add(tile);
                foreach (var (from, to) in Around(faces[tile]))
                {
                    if (sides.TryGetValue((to, from), out var other) && of[other] < 0 && faces[other].Normal.Dot(normal) > 0.5
                        && faces[other].Loops.All(loop => loop.All(at => Math.Abs((Corners[at] - start).Dot(normal)) < SamePlane)))
                    {
                        of[other] = whole.Count;
                        next.Enqueue(other);
                    }
                }
            }
            (int From, int To)[] border = [.. tiles.SelectMany(tile => Around(faces[tile])).Where(side => !sides.TryGetValue((side.To, side.From), out var other) || of[other] != whole.Count)];
            Vector3D[] at = [.. border.Select(side => Corners[side.From])];
            whole.Add(new(faces[first].Name, normal, start, border,
                new(at.Min(one => one.X), at.Min(one => one.Y), at.Min(one => one.Z)), new(at.Max(one => one.X), at.Max(one => one.Y), at.Max(one => one.Z))));
        }
        Faces = [.. whole];
        Edges = [.. sides.Where(side => side.Key.From < side.Key.To && sides.TryGetValue((side.Key.To, side.Key.From), out var other) && of[other] != of[side.Value]).OrderBy(side => side.Key)
            .Select(side => EdgeOf(side.Key.From, side.Key.To, of[side.Value], of[sides[(side.Key.To, side.Key.From)]]))];

        // For each corner: the edges that leave it, with their directions, and the faces around it.
        (Ways, Sides, var ends) = ([.. Corners.Select(_ => new List<Vector3D>())], [.. Corners.Select(_ => new HashSet<int>())], Corners.Select(_ => new List<int>()).ToArray());
        for (var i = 0; i < Edges.Length; i++)
        {
            var edge = Edges[i];
            Ways[edge.From].Add(edge.Along);
            Ways[edge.To].Add(-edge.Along);
            foreach (var end in new[] { edge.From, edge.To })
            {
                Sides[end].UnionWith([edge.Left, edge.Right]);
                if (edge.LooksRound)
                    ends[end].Add(i);
            }
        }
        RoundEdges = ends;
        outside = [.. Edges.Where(edge => edge.IsConvex).Select(edge => (Math.Min(edge.Left, edge.Right), Math.Max(edge.Left, edge.Right)))];
        IsCorner = [.. Sides.Select((around, i) => !OnCurve[i] && around.Count > 1)];
        HasRoundEdge = [.. Faces.Select((_, i) => Edges.Any(edge => edge.LooksRound && (edge.Left == i || edge.Right == i)))];
        if (Corners.Length > 0)
            Box = (new(Corners.Min(at => at.X), Corners.Min(at => at.Y), Corners.Min(at => at.Z)), new(Corners.Max(at => at.X), Corners.Max(at => at.Y), Corners.Max(at => at.Z)));
        Size = Corners.Select(corner => corner.Length()).Concat(Rounds.Select(round => round.Centre.Length() + round.Radius)).DefaultIfEmpty(0).Max();
        this.tiles = faces;
    }

    private static IEnumerable<(int From, int To)> Around(ShapeFace face) => face.Loops.SelectMany(loop => loop.Select((from, i) => (from, loop[(i + 1) % loop.Count])));

    private SolidShape(Vector3D point, Vector3D normal, string name)
        : this([point], [])
        => (Faces, HasRoundEdge, IsPlane) = ([new(name, normal, point, [], default, default)], [false], true);

    // A floor: one flat face with no border.
    public static SolidShape Plane(Vector3D point, Vector3D normal, string name = "floor") => new(point, normal.Unit(), name);

    // The flat faces. The tiles of one plane are one face.
    internal SolidFace[] Faces { get; }

    internal ShapeRound[] Rounds { get; }

    // The lowest place of the shape along a direction, in m: the smallest direction x place. Each place of the real part is above it or at it.
    public double Lowest(Vector3D direction) => Corners.Where((_, i) => !OnCurve[i]).Select(corner => corner.Dot(direction))
        .Concat(Rounds.Select(round => round.Lowest(direction)))
        .DefaultIfEmpty(double.PositiveInfinity).Min();

    // The faces that are not wholly inside a ball or a wheel, as their corners (with the radius 0) and their circles. The other faces are only the drawing of this ball or this wheel, or are
    // behind its surface: a ball and a wheel have no hollow, so a face with all its corners inside is inside.
    // given      one ball, or the two circles of a wheel, at the same place and in the same axes as this shape.
    // tolerance  a corner this far outside is still inside, in m.
    public IReadOnlyList<ShapeRound> Beside(SolidShape given, double tolerance)
    {
        var (first, last) = (given.Rounds[0], given.Rounds[^1]);
        var middle = (first.Centre + last.Centre) * 0.5;
        var (most, half) = (first.Radius + tolerance, (last.Centre - first.Centre).Length() / 2 + tolerance);
        bool IsInside(ShapeRound one)
        {
            var from = one.Centre - middle;
            if (first.Axis is { } axle)
            {
                // The farthest place of a circle that is not parallel to the wheel is nearer than this.
                var along = from.Dot(axle);
                return (from - axle * along).Length() + one.Radius <= most && Math.Abs(along) + one.Radius * (one.Axis?.Cross(axle).Length() ?? 1) <= half;
            }
            if (one.Axis is not { } own)
                return from.Length() + one.Radius <= most;
            var over = from.Dot(own);
            return new Vector3D(over, (from - own * over).Length() + one.Radius, 0).Length() <= most;
        }

        return [.. tiles.Select(tile => tile.Loops.SelectMany(loop => loop).Distinct().Select(corner => new ShapeRound(tile.Name, Corners[corner], 0)).ToList())
            .Concat(Rounds.GroupBy(round => round.Name).Select(face => face.ToList())).Where(face => !face.All(IsInside)).SelectMany(face => face)];
    }

    // The same shape, seen from another place of the part.
    public SolidShape From(Vector3D origin) => new(
        [.. Corners.Select(corner => corner - origin)], tiles, [.. Rounds.Select(round => round with { Centre = round.Centre - origin })],
        [.. Curves.Select(curve => curve with { Centre = curve.Centre - origin })], Enumerable.Range(0, Corners.Length).Where(i => OnCurve[i]).ToHashSet(), AsksRound);

    internal bool AsksRound { get; }

    internal bool IsPlane { get; }

    internal Vector3D[] Corners { get; }

    internal bool[] OnCurve { get; }

    internal ShapeCurve[] Curves { get; }

    internal ShapeEdge[] Edges { get; }

    internal List<Vector3D>[] Ways { get; }

    internal HashSet<int>[] Sides { get; }

    internal List<int>[] RoundEdges { get; }

    // A true corner: more than one face is around it, and it is not on a curved face.
    internal bool[] IsCorner { get; }

    // An edge of the face can be a line of a round face that was drawn with flat ones.
    internal bool[] HasRoundEdge { get; }

    // How far a place is inside of the border of a face, in m, when both are seen along the normal. Below 0: outside. Null: further outside than the reach.
    internal double? Inside(int face, Vector3D place, double reach)
    {
        if (IsPlane)
            return double.PositiveInfinity;
        var normal = Faces[face].Normal;
        var at = place - normal * normal.Dot(place - Faces[face].Start);
        var (low, high) = (Faces[face].Low, Faces[face].High);
        var past = reach + SamePlane;
        if (at.X < low.X - past || at.Y < low.Y - past || at.Z < low.Z - past || at.X > high.X + past || at.Y > high.Y + past || at.Z > high.Z + past)
            return null;
        var (isIn, nearest) = (false, double.PositiveInfinity);
        foreach (var (first, last) in Faces[face].Border)
        {
            var (from, to) = (Corners[first], Corners[last]);
            nearest = Math.Min(nearest, (at - Nearest(from, to, at)).Length());

            // A line from the place crosses the border an odd count of times when the place is inside. It is drawn on the side of the largest number of the normal.
            var ((ax, ay), (bx, by), (x, y)) = (Drawn(from, normal), Drawn(to, normal), Drawn(at, normal));
            if (ay > y != by > y && x < ax + (y - ay) * (bx - ax) / (by - ay))
                isIn = !isIn;
        }
        return isIn ? nearest : nearest > reach ? null : -nearest;
    }

    // If a place is inside of the part: a line from it goes through the faces an odd count of times. A line that passes
    // near a border, or near a round face, does not count. With no other line the answer is yes, and there is no number.
    internal bool IsIn(Vector3D place)
    {
        foreach (var way in Lines)
        {
            var (count, isClear) = (0, !Curves.Any(curve => (Nearest(place, place + way * (2 * Size + place.Length()), curve.Centre) - curve.Centre).Length() < curve.Reach));
            for (var face = 0; face < Faces.Length && isClear; face++)
            {
                var (rise, height) = (Faces[face].Normal.Dot(way), Faces[face].Normal.Dot(Faces[face].Start - place));
                if (Math.Abs(rise) < 1e-6 || height / rise <= 0 || Inside(face, place + way * (height / rise), SamePlane) is not { } border)
                    continue;
                (count, isClear) = (border >= 0 ? count + 1 : count, Math.Abs(border) > SamePlane);
            }
            if (isClear)
                return count % 2 == 1;
        }
        return true;
    }

    // How far a place is from the nearest face or edge, in m.
    internal double DistanceTo(Vector3D place)
    {
        var nearest = double.PositiveInfinity;
        foreach (var edge in Edges)
            nearest = Math.Min(nearest, (Nearest(Corners[edge.From], Corners[edge.To], place) - place).Length());
        for (var face = 0; face < Faces.Length; face++)
        {
            var height = Math.Abs(Faces[face].Normal.Dot(place - Faces[face].Start));
            if (height < nearest && Inside(face, place, 0) >= 0)
                nearest = height;
        }
        return nearest;
    }

    // The place of a straight line between two others that is nearest to a place.
    internal static Vector3D Nearest(Vector3D from, Vector3D to, Vector3D place)
    {
        var way = to - from;
        return from + way * Math.Clamp((place - from).Dot(way) / way.Dot(way), 0, 1);
    }

    // Two faces that meet at a convex edge. A corner of another part on this edge touches one of them, not both.
    internal bool MeetOutside(int one, int two) => outside.Contains((Math.Min(one, two), Math.Max(one, two)));

    // The box around the corners.
    internal (Vector3D Low, Vector3D High) Box { get; }

    // The distance from the mass centre to the furthest place.
    internal double Size { get; }

    // A place whose outside direction is this one can be a place of a round face that was drawn with flat ones.
    internal bool LooksRound(int edge, Vector3D outside) =>
        Edges[edge].LooksRound && (Faces[Edges[edge].Left].Normal.Dot(outside) > RoundCosine || Faces[Edges[edge].Right].Normal.Dot(outside) > RoundCosine);

    private readonly HashSet<(int, int)> outside;
    private readonly IReadOnlyList<ShapeFace> tiles;

    private static (double X, double Y) Drawn(Vector3D at, Vector3D normal) =>
        Math.Abs(normal.X) >= Math.Abs(normal.Y) && Math.Abs(normal.X) >= Math.Abs(normal.Z) ? (at.Y, at.Z) : Math.Abs(normal.Y) >= Math.Abs(normal.Z) ? (at.Z, at.X) : (at.X, at.Y);

    private ShapeEdge EdgeOf(int from, int to, int left, int right)
    {
        var (way, first, second) = (Corners[to] - Corners[from], Faces[left].Normal, Faces[right].Normal);
        var along = way.Unit();
        var (intoLeft, intoRight) = (first.Cross(along), along.Cross(second));
        var turn = first.Dot(second) > 0 ? first.Cross(second).Length() : 1;
        var isConvex = intoLeft.Dot(second) < 0;
        return new(from, to, along, way.Length(), left, right, intoLeft, intoRight, turn, isConvex, AsksRound && isConvex && turn < RoundSine);
    }
}

// An edge between two flat faces. Into: across the edge, along each face and into it. Turn: the sine of the turn between the two faces, 1 from a right angle.
internal readonly record struct ShapeEdge(
    int From, int To, Vector3D Along, double Length, int Left, int Right, Vector3D IntoLeft, Vector3D IntoRight, double Turn, bool IsConvex, bool LooksRound);

// A flat face. Start: a place on it. Border: the edges around it and around its holes. Low and High: the box around it.
internal sealed record SolidFace(string Name, Vector3D Normal, Vector3D Start, (int From, int To)[] Border, Vector3D Low, Vector3D High);
