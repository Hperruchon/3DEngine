using Design.Contracts.Geometry;
using Design.Kernel;
using Design.Mechanics;
using Design.Values;

namespace Design.Core.FreeForm;

/// <summary>What the free skin leaves of one zone.</summary>
/// <param name="Depth">The useful depth of a cut that opens on the skin, in mm, or null when there is no such depth.</param>
/// <param name="Reason">Null, "useful-depth" when the needed depth is the missing value, or "unknown-depth" when no depth can be given.</param>
internal sealed record ZoneState(UnfreedZone Zone, Verdict Verdict, double? Depth, string? Reason);

/// <summary>
/// The control of the joined mesh against the exact parts (docs/design/sheets/forme-libre.md, 3.7). It reads the mesh that the backend made,
/// and never trusts the order of the booleans. All lengths are in mm.
/// </summary>
internal static class ZoneCheck
{
    /// <summary>The largest distance from an exact corner to its plane. Past it, the backend moved an exact face.</summary>
    private const double OnPlane = 1e-7;

    /// <summary>A loss of area below this width times the edge of the face is rounding.</summary>
    private const double EdgeWidth = 1e-6;

    /// <summary>A depth that is shorter by less than this is whole.</summary>
    private const double ShorterBy = 0.001;

    /// <summary>The state of each zone, or the reason why the form is refused.</summary>
    public static (IReadOnlyList<ZoneState>? Zones, string? Fault) Of(MixedShape shape, BodyTrace trace, MixedSources sources)
    {
        var points = Enumerable.Range(0, trace.Mesh.VertexCount).Select(i =>
            new Vector3D(trace.Mesh.Positions[3 * i], trace.Mesh.Positions[(3 * i) + 1], trace.Mesh.Positions[(3 * i) + 2])).ToArray();
        var corners = trace.Mesh.Indices;

        // 1. Each exact triangle lies on one plane of its part, and faces the right way.
        var voids = Flats(shape.Voids, flip: true);
        var added = Flats(shape.Added, flip: false);
        var kept = Flats(shape.Kept, flip: false);
        var exact = new Dictionary<PlaneR, List<Vector3D[]>>();
        for (var t = 0; t < trace.Mesh.TriangleCount; t++)
        {
            var source = trace.Sources[t];
            var part = source == sources.Voids ? voids : source == sources.Added ? added : source == sources.Kept ? kept : null;
            if (part is null)
                continue;
            Vector3D[] triangle = [points[corners[3 * t]], points[corners[(3 * t) + 1]], points[corners[(3 * t) + 2]]];
            var normal = (triangle[1] - triangle[0]).Cross(triangle[2] - triangle[0]);
            var plane = part.Where(flat => normal.Length() < 1e-9 || normal.Dot(flat.Normal) > 0).MinBy(flat => triangle.Max(point => Math.Abs(flat.Over(point))));
            if (plane is null || triangle.Any(point => !(Math.Abs(plane.Over(point)) <= OnPlane)))
                return (null, "the program that joins the meshes moved an exact face" + At(triangle[0]));
            if (part == kept)
                continue;
            if (!exact.TryGetValue(plane.Plane, out var list))
                exact.Add(plane.Plane, list = []);
            list.Add(triangle);
        }

        // 2. The part stays in as many pieces as the exact one.
        var pieces = MeshPiece.All(trace.Mesh).Where(piece => piece.Volume > 0).OrderBy(piece => piece.Volume).ToList();
        if (pieces.Count != MeshPiece.All(Exact(shape.Reference)).Count(piece => piece.Volume > 0))
            return (null, pieces.Count == 0 ? "no matter stays" : "the form cuts the part in two" + At((pieces[0].Low + pieces[0].High) * 0.5));

        // 3. The skin meets the zones along as many closed lines as the base does. One more line is a new hole in a wall.
        var onBase = MixedShape.Planes(shape.Base).ToHashSet();
        var rim = Loops(points, corners, t => trace.Sources[t] == sources.Voids || trace.Sources[t] == sources.Added);
        var (rings, faces) = (Brep.Rings(shape.Reference), shape.Reference.Polygons);
        var expected = Loops([.. rings.Vertices.Select(MeshPiece.Point)],
            [.. rings.Rings.SelectMany(ring => Enumerable.Range(1, ring.Count - 2).SelectMany(i => new[] { (uint)ring[0], (uint)ring[i], (uint)ring[i + 1] }))],
            [.. rings.Rings.SelectMany((ring, face) => Enumerable.Repeat(!onBase.Contains(faces[face].Plane.Canonical()), ring.Count - 2))]);
        if (rim.Count != expected.Count)
            return (null, "the form cuts into an exact zone" + At(rim.Count == 0 ? points[0] : rim.MinBy(loop => expected.Count == 0 ? 0 : -expected.Min(other =>
                loop.Min(point => other.Min(near => (near - point).Length()))))![0]));

        // 4. Each exact face of the base is still there. What a zone loses decides its word.
        var states = new List<ZoneState>();
        var bases = onBase.Select(plane => new Flat(plane)).ToList();
        var walls = faces.Where(face => !onBase.Contains(face.Plane.Canonical())).ToList();
        var found = new double[walls.Count];
        foreach (var zone in shape.Zones)
        {
            var pieceList = new List<(Flat Flat, List<Vector3D> Piece)>();
            foreach (var (polygon, plane) in (zone.Removed?.Polygons.Select(polygon => (polygon, polygon.Plane.Flipped().Canonical())) ?? [])
                .Concat(zone.Added?.Polygons.Select(polygon => (polygon, polygon.Plane.Canonical())) ?? []))
            {
                for (var i = 0; i < walls.Count; i++)
                {
                    if (walls[i].Plane.Canonical() != plane)
                        continue;
                    var flat = new Flat(plane);
                    var piece = flat.Clip(Doubles(walls[i]), Doubles(polygon));
                    var area = flat.Area(piece);
                    if (area <= 0)
                        continue;
                    found[i] += area;
                    pieceList.Add((flat, piece));
                }
            }

            var axis = zone.Axes.Select(MeshPiece.Point).Select(way => way * (1 / way.Length())).ToList();
            var hurt = new List<Flat>();
            foreach (var face in pieceList.GroupBy(piece => piece.Flat.Plane))
            {
                var flat = face.First().Flat;
                // Two cuts whose numbers differ only by rounding leave a skin of no thickness between them. It is no matter, and the mesh has none.
                var nothing = walls.Where(wall => new Flat(wall.Plane).Normal.Dot(flat.Normal) < -1 + 1e-12)
                    .Select(Doubles).Where(wall => wall.All(point => Math.Abs(flat.Over(point)) <= OnPlane)).ToList();
                double Area(List<Vector3D> piece) => flat.Area(piece) - nothing.Sum(wall => flat.Area(flat.Clip(piece, wall)));
                var before = face.Sum(piece => Area(piece.Piece));
                var after = exact.TryGetValue(face.Key, out var triangles) ? face.Sum(piece => triangles.Sum(triangle => Area(flat.Clip(piece.Piece, triangle)))) : 0;
                if (before - after <= EdgeWidth * 2 * Math.Sqrt(Math.PI * Math.Max(before, 0)))
                    continue;
                if (axis.Count == 0 || !flat.Along(zone.Axes[0]))
                    return (null, $"the form cuts into an exact face of the step {zone.Name}" + At(face.First().Piece[0]));
                hurt.Add(flat);
            }

            // Matter that a later step puts back into the cut can close it, so the walls do not say how deep a thing goes in.
            var filled = zone.Removed is not null && shape.Added is not null && PlanarBoolean.Intersect(zone.Removed, shape.Added) is not null;
            states.Add(filled ? new ZoneState(zone, hurt.Count == 0 ? Verdict.Good : Verdict.Depends, null, hurt.Count == 0 ? null : "unknown-depth")
                : State(zone, axis, pieceList, hurt, rim, bases));
        }

        // A face that no zone made cannot be there. If the parts and the reference disagree, nothing is good.
        for (var i = 0; i < walls.Count; i++)
        {
            var area = new Flat(walls[i].Plane.Canonical()).Area(Doubles(walls[i]));
            if (Math.Abs(area - found[i]) > EdgeWidth * 2 * Math.Sqrt(Math.PI * area))
                return (null, "an exact face belongs to no step or to two steps" + At(Doubles(walls[i])[0]));
        }

        return (states, null);
    }

    /// <summary>The word for a depth that the person needs.</summary>
    public static Verdict Enough(ZoneState state, double needed) =>
        state.Depth is { } depth ? needed <= depth ? Verdict.Good : Verdict.Refused : Verdict.Depends;

    private static ZoneState State(UnfreedZone zone, List<Vector3D> axis, List<(Flat Flat, List<Vector3D> Piece)> faces, List<Flat> hurt, IEnumerable<IReadOnlyList<Vector3D>> rim, List<Flat> bases)
    {
        if (axis.Count == 0)
            return new ZoneState(zone, Verdict.Good, null, null);
        if (axis.Count > 2 || (axis.Count == 2 && !(axis[0].Dot(axis[1]) < -1 + 1e-12)))
            return hurt.Count == 0 ? new ZoneState(zone, Verdict.Good, null, null) : new ZoneState(zone, Verdict.Depends, null, "unknown-depth");

        // The two ends of the depth: what the base gives, then the first corner of a rim on a side of the cut.
        var way = axis[0];
        var sides = faces.Where(face => face.Flat.Along(zone.Axes[0])).ToList();
        if (sides.Count == 0)
            return new ZoneState(zone, hurt.Count == 0 ? Verdict.Good : Verdict.Depends, null, hurt.Count == 0 ? null : "unknown-depth");
        var ends = faces.Where(face => !face.Flat.Along(zone.Axes[0])).SelectMany(face => face.Piece).Select(point => point.Dot(way)).ToList();
        var all = sides.SelectMany(face => face.Piece).Select(point => point.Dot(way)).ToList();
        // A cut with one opening and no floor goes into another cut, for example from below into a pocket.
        var floor = axis.Count == 1 && ends.Count > 0;
        var (low, high) = (floor ? ends.Max() : all.Min(), all.Max());
        var (start, stop) = (low, high);
        var mouths = rim.Select(loop => sides.SelectMany(face => loop.Where(point => face.Flat.Holds(face.Piece, point, OnPlane)).Select(point => (face.Flat.Plane, Place: point.Dot(way)))).ToList())
            .Where(mouth => mouth.Count > 0).Select(mouth => (Low: mouth.Min(point => point.Place), High: mouth.Max(point => point.Place), Sides: mouth.Select(point => point.Plane).ToHashSet())).ToList();
        if (floor)
        {
            stop = mouths.Select(mouth => mouth.Low).Append(stop).Min();
        }
        else if (mouths.Count == 1 && ExactEnd(sides, mouths[0].Sides, way, low, high, bases) is { } upper)
        {
            (start, stop) = upper ? (Math.Max(start, mouths[0].High), stop) : (start, Math.Min(stop, mouths[0].Low));
        }
        else
        {
            // Each mouth of a through cut is one closed line round all its sides, and one line is above the other on each side. A pull can move a line
            // past the middle of the depth, so the middle does not say which mouth it is. Two mouths that overlap leave no depth.
            if (mouths.Count != 2 || !mouths[0].Sides.SetEquals(mouths[1].Sides))
                return new ZoneState(zone, hurt.Count == 0 ? Verdict.Good : Verdict.Depends, null, hurt.Count == 0 ? null : "unknown-depth");
            var (under, over) = mouths[0].High <= mouths[1].Low ? (mouths[0], mouths[1]) : (mouths[1], mouths[0]);
            (start, stop) = (Math.Max(start, under.High), Math.Min(stop, over.Low));
        }

        var depth = Math.Max(0, stop - start);
        return high - low - depth <= ShorterBy && (hurt.Count == 0 || depth > 0)
            ? new ZoneState(zone, Verdict.Good, depth, null)
            : new ZoneState(zone, Verdict.Depends, depth, "useful-depth");
    }

    /// <summary>
    /// Whether the exact end of a cut with one mouth on the skin is the upper one, for example the end in the floor of a pocket. Null when that is not
    /// certain: each wall must be a whole rectangle between the two ends, and only the other end lies on the base.
    /// </summary>
    private static bool? ExactEnd(List<(Flat Flat, List<Vector3D> Piece)> sides, HashSet<PlaneR> mouth, Vector3D way, double low, double high, List<Flat> bases)
    {
        if (!mouth.SetEquals(sides.Select(face => face.Flat.Plane)))
            return null;
        foreach (var wall in sides.GroupBy(face => face.Flat.Plane))
        {
            var across = wall.First().Flat.Normal.Cross(way);
            var places = wall.SelectMany(face => face.Piece).Select(point => point.Dot(across)).ToList();
            var width = places.Max() - places.Min();
            if (!(Math.Abs((width * (high - low)) - wall.Sum(face => face.Flat.Area(face.Piece))) <= EdgeWidth * (width + high - low)))
                return null;
        }

        List<bool> OnBase(double end) => [.. sides.SelectMany(face => face.Piece).Where(point => Math.Abs(point.Dot(way) - end) <= OnPlane)
            .Select(point => bases.Any(flat => Math.Abs(flat.Over(point)) <= OnPlane))];
        var (under, over) = (OnBase(low), OnBase(high));
        return under.All(on => on) && !over.Contains(true) ? true : over.All(on => on) && !under.Contains(true) ? false : null;
    }

    private static string At(Vector3D point) => FormattableString.Invariant($", near ({point.X:0.###}, {point.Y:0.###}, {point.Z:0.###})");

    private static List<Vector3D> Doubles(KernelPolygon polygon) => [.. polygon.Vertices.Select(MeshPiece.Point)];

    private static Tessellation Exact(KernelSolid solid)
    {
        var (points, triangles) = ExactMesh.Of(solid);
        return new Tessellation(points, [.. triangles.Select(i => (uint)i)]);
    }

    private static List<Flat> Flats(KernelSolid? solid, bool flip) => solid is null ? [] :
        [.. solid.Polygons.Select(polygon => (flip ? polygon.Plane.Flipped() : polygon.Plane).Canonical()).Distinct().Select(plane => new Flat(plane))];

    /// <summary>The lines between the triangles of the zones and the others. Two edges with one common corner are in one line.</summary>
    private static List<List<Vector3D>> Loops(Vector3D[] points, uint[] corners, Func<int, bool> zone) =>
        Loops(points, corners, [.. Enumerable.Range(0, corners.Length / 3).Select(zone)]);

    private static List<List<Vector3D>> Loops(Vector3D[] points, uint[] corners, bool[] zone)
    {
        // Corners that differ only by rounding are one corner, and a triangle between them is no face.
        var weld = new Weld(OnPlane);
        var ids = corners.Select(corner => weld.Id(points[corner])).ToArray();
        var edges = new Dictionary<(int, int), int>();
        for (var i = 0; i < corners.Length; i++)
        {
            var first = i - (i % 3);
            if (ids[first] == ids[first + 1] || ids[first + 1] == ids[first + 2] || ids[first + 2] == ids[first])
                continue;
            var (a, b) = (ids[i], ids[i % 3 == 2 ? i - 2 : i + 1]);
            var edge = a < b ? (a, b) : (b, a);
            edges[edge] = edges.GetValueOrDefault(edge) | (zone[i / 3] ? 1 : 2);
        }

        var groups = new Groups(weld.Places.Count);
        var mixed = edges.Where(edge => edge.Value == 3).Select(edge => edge.Key).ToList();
        foreach (var (a, b) in mixed)
            groups.Join(a, b);
        return [.. mixed.SelectMany(edge => new[] { edge.Item1, edge.Item2 }).Distinct().GroupBy(groups.Of).Select(group => group.Select(i => weld.Places[i]).ToList())];
    }
}

/// <summary>Gives one number to the points that are nearer to each other than a distance.</summary>
internal sealed class Weld(double distance)
{
    private readonly Dictionary<Vector3D, int> _same = [];
    private readonly Dictionary<(long, long, long), List<int>> _cells = [];

    public List<Vector3D> Places { get; } = [];

    public int Id(Vector3D point)
    {
        if (_same.TryGetValue(point, out var known))
            return known;
        var size = 1000 * distance;
        (long, long, long) Cell(double x, double y, double z) =>
            ((long)Math.Floor((point.X + (x * distance)) / size), (long)Math.Floor((point.Y + (y * distance)) / size), (long)Math.Floor((point.Z + (z * distance)) / size));

        // The cells are much larger than the distance: nearly each point looks in one cell only.
        var id = -1;
        var cells = new HashSet<(long, long, long)>();
        for (var i = 0; i < 8; i++)
            cells.Add(Cell((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
        foreach (var cell in cells)
            foreach (var near in _cells.GetValueOrDefault(cell) ?? [])
                if ((Places[near] - point).Length() <= distance)
                    id = id < 0 ? near : Math.Min(id, near);
        if (id < 0)
        {
            id = Places.Count;
            Places.Add(point);
            var own = Cell(0, 0, 0);
            if (!_cells.TryGetValue(own, out var list))
                _cells.Add(own, list = []);
            list.Add(id);
        }

        return _same[point] = id;
    }
}

/// <summary>One plane in doubles, seen along its largest axis so that its front turns to the left.</summary>
internal sealed class Flat
{
    private readonly int _axis;
    private readonly double _offset;

    public Flat(PlaneR plane)
    {
        Plane = plane;
        var normal = MeshPiece.Point(plane.Normal);
        var length = normal.Length();
        (Normal, _offset) = (normal * (1 / length), plane.Offset.ToDouble() / length);
        var (x, y, z) = (Math.Abs(Normal.X), Math.Abs(Normal.Y), Math.Abs(Normal.Z));
        _axis = x >= y && x >= z ? 0 : y >= z ? 1 : 2;
    }

    public PlaneR Plane { get; }

    public Vector3D Normal { get; }

    public double Over(Vector3D point) => Normal.Dot(point) - _offset;

    /// <summary>Whether the plane holds a direction.</summary>
    public bool Along(Vector3R way) => Plane.Normal.Dot(way).IsZero;

    public double Area(IReadOnlyList<Vector3D> polygon)
    {
        var sum = 0.0;
        for (var i = 2; i < polygon.Count; i++)
            sum += (polygon[i - 1] - polygon[0]).Cross(polygon[i] - polygon[0]).Dot(Normal);
        return Math.Abs(sum) / 2;
    }

    /// <summary>The part of a convex polygon inside another convex polygon of the same plane.</summary>
    public List<Vector3D> Clip(IReadOnlyList<Vector3D> polygon, IReadOnlyList<Vector3D> by)
    {
        var left = polygon.ToList();
        var turn = Turn(by);
        for (var i = 0; i < by.Count && left.Count > 0; i++)
        {
            var (from, to) = (by[i], by[(i + 1) % by.Count]);
            var next = new List<Vector3D>();
            for (var k = 0; k < left.Count; k++)
            {
                var (a, b) = (left[k], left[(k + 1) % left.Count]);
                var (sa, sb) = (turn * Side(from, to, a), turn * Side(from, to, b));
                if (sa >= 0)
                    next.Add(a);
                if ((sa > 0 && sb < 0) || (sa < 0 && sb > 0))
                    next.Add(a + ((b - a) * (sa / (sa - sb))));
            }

            left = next;
        }

        return left;
    }

    /// <summary>Whether a point lies on the plane and inside a convex polygon of it, or nearer than the tolerance.</summary>
    public bool Holds(IReadOnlyList<Vector3D> polygon, Vector3D point, double tolerance)
    {
        if (!(Math.Abs(Over(point)) <= tolerance))
            return false;
        var turn = Turn(polygon);
        for (var i = 0; i < polygon.Count; i++)
        {
            var (from, to) = (polygon[i], polygon[(i + 1) % polygon.Count]);
            if (turn * Side(from, to, point) < -tolerance * (to - from).Length())
                return false;
        }

        return true;
    }

    private double Turn(IReadOnlyList<Vector3D> polygon)
    {
        var sum = 0.0;
        for (var i = 2; i < polygon.Count; i++)
            sum += Side(polygon[0], polygon[i - 1], polygon[i]);
        return sum < 0 ? -1 : 1;
    }

    private double Side(Vector3D from, Vector3D to, Vector3D point)
    {
        var ((ax, ay), (bx, by)) = (Seen(to - from), Seen(point - from));
        return (ax * by) - (ay * bx);
    }

    private (double, double) Seen(Vector3D v) => _axis == 0 ? (v.Y, v.Z) : _axis == 1 ? (v.Z, v.X) : (v.X, v.Y);
}

/// <summary>One closed piece of a mesh. A hollow inside a piece is a piece of its own with a negative volume.</summary>
internal sealed record MeshPiece(Vector3D Low, Vector3D High, double Volume)
{
    public static Vector3D Point(Vector3R point)
    {
        var (x, y, z) = point.ToDoubles();
        return new Vector3D(x, y, z);
    }

    public static List<MeshPiece> All(Tessellation mesh)
    {
        var weld = new Dictionary<Vector3D, int>();
        var ids = Enumerable.Range(0, mesh.VertexCount).Select(i =>
        {
            var point = new Vector3D(mesh.Positions[3 * i], mesh.Positions[(3 * i) + 1], mesh.Positions[(3 * i) + 2]);
            return weld.TryGetValue(point, out var id) ? id : weld[point] = weld.Count;
        }).ToArray();
        var places = weld.OrderBy(pair => pair.Value).Select(pair => pair.Key).ToArray();
        var groups = new Groups(places.Length);
        for (var i = 0; i < mesh.Indices.Length; i += 3)
        {
            groups.Join(ids[mesh.Indices[i]], ids[mesh.Indices[i + 1]]);
            groups.Join(ids[mesh.Indices[i]], ids[mesh.Indices[i + 2]]);
        }

        return [.. Enumerable.Range(0, mesh.TriangleCount).GroupBy(t => groups.Of(ids[mesh.Indices[3 * t]])).Select(piece =>
        {
            var triangles = piece.Select(t => (A: places[ids[mesh.Indices[3 * t]]], B: places[ids[mesh.Indices[(3 * t) + 1]]], C: places[ids[mesh.Indices[(3 * t) + 2]]])).ToList();
            var all = triangles.SelectMany(t => new[] { t.A, t.B, t.C }).ToList();
            var from = all[0];
            return new MeshPiece(new Vector3D(all.Min(p => p.X), all.Min(p => p.Y), all.Min(p => p.Z)), new Vector3D(all.Max(p => p.X), all.Max(p => p.Y), all.Max(p => p.Z)),
                triangles.Sum(t => (t.A - from).Dot((t.B - from).Cross(t.C - from))) / 6);
        })];
    }
}

/// <summary>Which numbers are joined, directly or through others.</summary>
internal sealed class Groups(int count)
{
    private readonly int[] _next = [.. Enumerable.Range(0, count)];

    public int Of(int item)
    {
        while (_next[item] != item)
            item = _next[item] = _next[_next[item]];
        return item;
    }

    public void Join(int first, int second) => _next[Of(first)] = Of(second);
}
