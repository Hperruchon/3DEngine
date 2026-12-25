using Design.Core.Drawing;
using Design.Kernel;
using Design.Mechanics.Bars;

namespace Design.Core.Queries;

// ADR-0803 item 2 (row S4.1, TASK-1617): a solid cut across a line. The vertices of the solid give the stations along the line. Between two
// stations, each cut has the same corners on the same edges, and each corner moves along its edge at a constant speed. So the edges join the
// pieces of a cut, and no rounded point does. A station is exact until its last step.
internal sealed class SolidSlices
{
    // Two places nearer than this, in mm, are one place (registry.md, section 11.5). A solid that was turned has such vertices.
    internal const double Near = 1e-6;

    // One region of a cut between two stations: its outlines, as edges in their order, with the face from each edge to the next one.
    internal sealed record Region(int Slab, IReadOnlyList<IReadOnlyList<(int Edge, int Face)>> Outlines)
    {
        public IEnumerable<int> Faces => Outlines.SelectMany(outline => outline.Select(side => side.Face)).Distinct();
    }

    private readonly Brep _brep;
    private readonly Vector3R _origin;
    private readonly double[] _axis, _across, _along;
    private readonly double _length;
    private readonly (double S, double U, double V)[] _places;
    private readonly int[] _rank;
    private readonly (int Low, int High)[] _edges;
    private readonly List<int>[] _edgesOf;
    private readonly (int Low, int High)[] _faces;
    private readonly (double S, double U, double V)[] _normals;
    private readonly double[] _growth;
    private readonly SectionPoint?[] _centres;
    private readonly Dictionary<int, IReadOnlyList<Region>> _known = [];
    private readonly List<double> _stations = [];

    // The work of the cuts, as a count of edges.
    public long Work { get; private set; }

    public IReadOnlyList<double> Stations => _stations;

    // The place V of a cut goes along the force, less its part along the line.
    public SolidSlices(Brep brep, IReadOnlyDictionary<FaceTag, SideCurve> curves, Vector3R origin, Vector3R axis, (double X, double Y, double Z) force)
    {
        (_brep, _origin) = (brep, origin);
        double[] line = Numbers(axis.ToDoubles());
        _length = Math.Sqrt(Dot(line, line));
        _axis = Unit(line);
        var push = Numbers(force);
        var part = Dot(push, _axis);
        _along = Unit([push[0] - part * _axis[0], push[1] - part * _axis[1], push[2] - part * _axis[2]]);
        _across = [_along[1] * _axis[2] - _along[2] * _axis[1], _along[2] * _axis[0] - _along[0] * _axis[2], _along[0] * _axis[1] - _along[1] * _axis[0]];

        _places = [.. brep.Vertices.Select(vertex => Place(vertex, axis))];
        _rank = new int[_places.Length];
        foreach (var vertex in Enumerable.Range(0, _places.Length).OrderBy(vertex => _places[vertex].S))
        {
            if (_stations.Count == 0 || _places[vertex].S - _stations[^1] > Near)
                _stations.Add(_places[vertex].S);
            _rank[vertex] = _stations.Count - 1;
        }

        _edges = [.. brep.Edges.Select(edge => _rank[edge.From] <= _rank[edge.To] ? (edge.From, edge.To) : (edge.To, edge.From))];
        _edgesOf = [.. brep.Faces.Select(_ => new List<int>())];
        for (var edge = 0; edge < _edges.Length; edge++)
        {
            foreach (var face in brep.Edges[edge].Faces)
                _edgesOf[face].Add(edge);
        }
        _faces = [.. brep.Faces.Select(face => (face.Loops[0].Vertices.Min(vertex => _rank[vertex]), face.Loops[0].Vertices.Max(vertex => _rank[vertex])))];
        _normals = [.. brep.Faces.Select(face =>
        {
            var normal = Unit(Numbers(face.Plane.Normal.ToDoubles()));
            return (Dot(normal, _axis), Dot(normal, _across), Dot(normal, _along));
        })];
        _growth = [.. _normals.Select(normal => normal.S / Math.Sqrt(normal.U * normal.U + normal.V * normal.V))];

        // The centre of each round face around the line, a cylinder or a cone.
        _centres = [.. brep.Faces.Select(face =>
        {
            if (!curves.TryGetValue(face.Tag, out var curve) || curve.Kind == SideCurveKind.Sphere)
                return (SectionPoint?)null;
            var (s, u, v) = Direction(curve.Axis);
            if (u * u + v * v > Near * Near * s * s)
                return null;
            var centre = Place(curve.Base, axis);
            return new(centre.U, centre.V);
        })];
    }

    private static double[] Numbers((double X, double Y, double Z) v) => [v.X, v.Y, v.Z];

    private static double Dot(double[] a, double[] b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];

    private static double[] Unit(double[] v)
    {
        var length = Math.Sqrt(Dot(v, v));
        return [v[0] / length, v[1] / length, v[2] / length];
    }

    // The place of a point: along the line from the origin, across the force, and along the force.
    public (double S, double U, double V) Place(Vector3R point, Vector3R axis)
    {
        var from = point - _origin;
        var numbers = Numbers(from.ToDoubles());
        return (from.Dot(axis).ToDouble() / _length, Dot(numbers, _across), Dot(numbers, _along));
    }

    public (double S, double U, double V) Direction(Vector3R direction)
    {
        var numbers = Numbers(direction.ToDoubles());
        return (Dot(numbers, _axis), Dot(numbers, _across), Dot(numbers, _along));
    }

    // The way from the origin to a place, in the space of the drawing.
    public (double X, double Y, double Z) Way(double s, double u, double v)
    {
        double At(int i) => s * _axis[i] + u * _across[i] + v * _along[i];
        return (At(0), At(1), At(2));
    }

    // How fast a face goes out for each mm toward the held end, which is against the line.
    public double Growth(int face) => _growth[face];

    // True when the outside of one face looks away from the outside of the other one.
    public bool Opposite(int a, int b) => _normals[a].U * _normals[b].U + _normals[a].V * _normals[b].V < 0;

    public (double S, double U, double V) Normal(int face) => _normals[face];

    public (double S, double U, double V) On(int face) => _places[_brep.Faces[face].Loops[0].Vertices[0]];

    // The slab that ends at a station or holds it, from the side of the held end: the slab i is between the stations i and i + 1. Below 0 when
    // the solid has nothing there.
    public int SlabBelow(double station)
    {
        for (var i = _stations.Count - 2; i >= 0; i--)
        {
            if (_stations[i] < station - (2 * Near))
                return _stations[i + 1] >= station - (2 * Near) ? i : -1;
        }
        return -1;
    }

    private SectionPoint At(int edge, double station)
    {
        var (a, b) = (_places[_edges[edge].Low], _places[_edges[edge].High]);
        var part = Math.Clamp((station - a.S) / (b.S - a.S), 0, 1);
        return new(a.U + (b.U - a.U) * part, a.V + (b.V - a.V) * part);
    }

    // The cut of a region at a station of its slab, or at one of its two ends. It has the true circles, or the flat facets of the solid.
    public Section? Cut(Region region, double station, bool flat = false)
        => Section.Of([.. region.Outlines.Select(outline => outline
            .SelectMany((side, i) => Round(At(side.Edge, station), At(outline[(i + 1) % outline.Count].Edge, station), flat ? null : _centres[side.Face], 3)).ToList())]);

    // The places from one place to another one, without the last. The solid has flat facets. On a round face, each half goes out to the true circle:
    // three times, so the area of a circle of 64 facets is within 0.003 %.
    private static IEnumerable<SectionPoint> Round(SectionPoint from, SectionPoint to, SectionPoint? centre, int times)
    {
        double Radius(SectionPoint place) => Math.Sqrt((place.U - centre!.Value.U) * (place.U - centre.Value.U) + (place.V - centre.Value.V) * (place.V - centre.Value.V));
        if (centre is not { } at || times == 0 || Math.Abs(Radius(from) - Radius(to)) > 2 * Near)
            return [from];
        var middle = new SectionPoint((from.U + to.U) / 2, (from.V + to.V) / 2);
        var outward = Radius(from) / Radius(middle);
        var place = new SectionPoint(at.U + (middle.U - at.U) * outward, at.V + (middle.V - at.V) * outward);
        return Round(from, place, centre, times - 1).Concat(Round(place, to, centre, times - 1));
    }

    // The sides of a cut that are on one face.
    public IEnumerable<(SectionPoint From, SectionPoint To)> SidesOn(Region region, int face, double station)
        => region.Outlines.SelectMany(outline => outline.Select((side, i) => (side.Face, From: At(side.Edge, station), To: At(outline[(i + 1) % outline.Count].Edge, station))))
            .Where(side => side.Face == face).Select(side => (side.From, side.To));

    // The regions of a slab. None when the surface of the solid is not closed there.
    public IReadOnlyList<Region> Regions(int slab)
    {
        if (slab < 0 || slab > _stations.Count - 2)
            return [];
        if (!_known.TryGetValue(slab, out var regions))
            _known.Add(slab, regions = Join(slab));
        return regions;
    }

    // The sides of a cut on one face: the material of the face is between the first and the second edge along the side, then between the third and
    // the fourth one. Seen from the free end, the outside is on the right of a side.
    private List<(int From, int To)>? Sides(int face, int slab)
    {
        var middle = (_stations[slab] + _stations[slab + 1]) / 2;
        var (_, u, v) = _normals[face];
        var crossing = _edgesOf[face].Where(edge => _rank[_edges[edge].Low] <= slab && _rank[_edges[edge].High] > slab)
            .Select(edge => (Edge: edge, Place: At(edge, middle))).OrderBy(item => item.Place.V * u - item.Place.U * v).ToList();
        Work += _edgesOf[face].Count;
        return crossing.Count % 2 == 0 ? [.. Enumerable.Range(0, crossing.Count / 2).Select(i => (crossing[2 * i].Edge, crossing[2 * i + 1].Edge))] : null;
    }

    private IReadOnlyList<Region> Join(int slab)
    {
        var next = new Dictionary<int, (int To, int Face)>();
        Work += _faces.Length / 16;
        for (var face = 0; face < _faces.Length; face++)
        {
            if (_faces[face].Low > slab || _faces[face].High <= slab)
                continue;
            if (Sides(face, slab) is not { } sides || !sides.All(side => next.TryAdd(side.From, (side.To, face))))
                return [];
        }

        var middle = (_stations[slab] + _stations[slab + 1]) / 2;
        var (outer, holes) = (new List<(List<(int, int)> Outline, Section Whole)>(), new List<List<(int Edge, int Face)>>());
        foreach (var start in next.Keys.Order().ToList())
        {
            var outline = new List<(int Edge, int Face)>();
            for (var edge = start; next.Remove(edge, out var side); edge = side.To)
                outline.Add((edge, side.Face));
            if (outline.Count == 0)
                continue;
            if (Section.Of([[.. outline.Select(side => At(side.Edge, middle))]]) is { } whole)
                outer.Add((outline, whole));
            else
                holes.Add(outline);
        }

        // A hole belongs to the smallest region around it.
        var owners = holes.Select(hole => (hole, Owner: outer.Where(item => item.Whole.Contains(At(hole[0].Edge, middle))).OrderBy(item => item.Whole.AreaMm2).FirstOrDefault().Outline)).ToList();
        return [.. outer.Select(item => new Region(slab, [item.Outline, .. owners.Where(pair => pair.Owner == item.Outline).Select(pair => pair.hole)]))];
    }

    // The material on the far side of a station, as far as it is joined to a region of the slab above the station: the area that its surface shows
    // toward the free end, its volume, and the sum of each volume times its distance to the station. If the material is joined to nothing
    // else, the area is the area of the region.
    public (double Area, double Volume, double Turn) Beyond(Region region)
    {
        var (slab, station) = (region.Slab, _stations[region.Slab]);
        var parent = Enumerable.Range(0, _places.Length).ToArray();
        int Root(int vertex)
        {
            while (parent[vertex] != vertex)
                vertex = parent[vertex] = parent[parent[vertex]];
            return vertex;
        }
        bool Above(int vertex) => _rank[vertex] > slab;

        // The parts of each outline of a face above the station. Each part starts and ends on the station, or it is a whole outline.
        var parts = new List<(int Face, IReadOnlyList<int> Vertices, bool Whole)>();
        for (var face = 0; face < _faces.Length; face++)
        {
            if (_faces[face].High <= slab)
                continue;
            var first = parts.Count;
            foreach (var loop in _brep.Faces[face].Loops.Select(loop => loop.Vertices))
            {
                var starts = Enumerable.Range(0, loop.Count).Where(i => Above(loop[i]) && !Above(loop[(i + loop.Count - 1) % loop.Count])).ToList();
                if (starts.Count == 0 && Above(loop[0]))
                    parts.Add((face, loop, true));
                foreach (var start in starts)
                {
                    var end = start;
                    while (Above(loop[(end + 1) % loop.Count]))
                        end++;
                    parts.Add((face, [.. Enumerable.Range(start - 1, end - start + 3).Select(i => loop[(i + loop.Count) % loop.Count])], false));
                }
            }

            foreach (var (_, vertices, _) in parts.Skip(first))
            {
                foreach (var vertex in vertices.Where(Above))
                    parent[Root(vertex)] = Root(vertices.First(Above));
            }
            if (_faces[face].Low <= slab)
            {
                foreach (var (from, to) in Sides(face, slab) ?? [])
                    parent[Root(_edges[from].High)] = Root(_edges[to].High);
            }

            // A whole outline above the station is a hole of the part of the face around it.
            var open = parts.Skip(first).Where(part => !part.Whole).ToList();
            foreach (var (_, vertices, _) in parts.Skip(first).Where(part => part.Whole))
            {
                var around = open.Count == 0 ? parts[first].Vertices[0]
                    : open.GroupBy(part => Root(part.Vertices[1])).OrderBy(group => Holds(face, group.Select(part => part.Vertices), vertices[0]) ? 0 : 1).First().Key;
                parent[Root(vertices[0])] = Root(around);
            }
        }

        var root = Root(_edges[region.Outlines[0][0].Edge].High);
        var (area, volume, turn) = (0.0, 0.0, 0.0);
        foreach (var (_, vertices, whole) in parts.Where(part => Root(part.Vertices.First(Above)) == root))
        {
            // The two ends of a part are on the station.
            (double X, double U, double V) Moved(int i)
            {
                var (at, u, v) = _places[vertices[i]];
                if (whole || Above(vertices[i]))
                    return (at - station, u, v);
                var (_, up, vp) = _places[vertices[i == 0 ? 1 : i - 1]];
                var part = Math.Clamp((station - at) / (_places[vertices[i == 0 ? 1 : i - 1]].S - at), 0, 1);
                return (0, u + (up - u) * part, v + (vp - v) * part);
            }

            var a = Moved(0);
            for (var i = 1; i + 1 < vertices.Count; i++)
            {
                var (b, c) = (Moved(i), Moved(i + 1));
                var shown = ((b.U - a.U) * (c.V - a.V) - (c.U - a.U) * (b.V - a.V)) / 2;
                area += shown;
                volume += shown * (a.X + b.X + c.X) / 3;
                turn += shown * (a.X * a.X + b.X * b.X + c.X * c.X + a.X * b.X + a.X * c.X + b.X * c.X) / 12;
            }
        }
        return (area, volume, turn);
    }

    // True when a vertex is inside the outlines on its face, seen along the largest part of the normal.
    private bool Holds(int face, IEnumerable<IReadOnlyList<int>> outlines, int vertex)
    {
        var (s, u, v) = _normals[face];
        var (x, y, z) = (Math.Abs(s), Math.Abs(u), Math.Abs(v));
        SectionPoint Seen(int at) => x >= y && x >= z ? new(_places[at].U, _places[at].V) : y >= z ? new(_places[at].S, _places[at].V) : new(_places[at].S, _places[at].U);
        var place = Seen(vertex);
        return outlines.Sum(outline => outline.Select((at, i) => (From: Seen(at), To: Seen(outline[(i + 1) % outline.Count])))
            .Count(side => (side.From.V > place.V) != (side.To.V > place.V)
                && place.U < side.From.U + (side.To.U - side.From.U) * (place.V - side.From.V) / (side.To.V - side.From.V))) % 2 == 1;
    }

    // True when the box is full of material: no face goes through it. The caller knows that one place of the box is inside the solid.
    public bool IsFull((double S, double U, double V) least, (double S, double U, double V) most)
    {
        double[] low = [least.S + Near, least.U + Near, least.V + Near], high = [most.S - Near, most.U - Near, most.V - Near];
        for (var face = 0; face < _faces.Length; face++)
        {
            if (_stations[_faces[face].Low] > high[0] || _stations[_faces[face].High] + Near < low[0])
                continue;
            var (nx, ny, nz) = _normals[face];
            var inside = 0.0;
            foreach (var loop in _brep.Faces[face].Loops)
            {
                var ring = loop.Vertices.Select(vertex => (double[])[_places[vertex].S, _places[vertex].U, _places[vertex].V]).ToList();
                for (var side = 0; side < 6 && ring.Count > 0; side++)
                    ring = Clip(ring, side / 2, side % 2 == 0 ? low[side / 2] : -high[side / 2], side % 2 == 0 ? 1 : -1);
                for (var i = 1; i + 1 < ring.Count; i++)
                {
                    var (a, b, c) = (ring[0], ring[i], ring[i + 1]);
                    double Part(int one, int two) => (b[one] - a[one]) * (c[two] - a[two]) - (c[one] - a[one]) * (b[two] - a[two]);
                    inside += (Part(1, 2) * nx + Part(2, 0) * ny + Part(0, 1) * nz) / 2;
                }
            }
            if (Math.Abs(inside) > Near * Near)
                return false;
        }
        return true;
    }

    // True when the solid grows faster than a slope toward the held end, in a box that starts under a station.
    public bool Grows(double slope, (double S, double U, double V) least, (double S, double U, double V) most)
        => Enumerable.Range(0, _faces.Length).Any(face => _growth[face] > slope && _stations[_faces[face].Low] < most.S - (Near / 1000) && _stations[_faces[face].High] > least.S
            && AreaOn([face], new(least.U, least.V), new(most.U, most.V)) > Near);

    // True when a wall faces a bar, in a box that starts under a station: a part of the face is in the box, and a corner of the bar is in front of it at
    // the highest place of this face there. A side that goes on along the body, or that leans out from there, has each corner behind it.
    public bool FacesWall(SectionPoint barLeast, SectionPoint barMost, (double S, double U, double V) least, (double S, double U, double V) most)
        => Enumerable.Range(0, _faces.Length).Any(face =>
        {
            if (_stations[_faces[face].Low] >= most.S - (Near / 1000) || _stations[_faces[face].High] <= least.S)
                return false;
            var (normal, on, top) = (_normals[face], On(face), Math.Min(most.S, _stations[_faces[face].High]));
            var front = new[] { (barLeast.U, barLeast.V), (barLeast.U, barMost.V), (barMost.U, barLeast.V), (barMost.U, barMost.V) }
                .Max(corner => ((top - on.S) * normal.S) + ((corner.Item1 - on.U) * normal.U) + ((corner.Item2 - on.V) * normal.V));
            if (front <= 2 * Near)
                return false;
            var ring = _brep.Faces[face].Loops[0].Vertices.Select(vertex => (double[])[_places[vertex].S, _places[vertex].U, _places[vertex].V]).ToList();
            foreach (var (axis, limit, sign) in new[] { (0, least.S, 1), (0, -most.S, -1), (1, least.U, 1), (1, -most.U, -1), (2, least.V, 1), (2, -most.V, -1) })
                ring = Clip(ring, axis, limit, sign);
            return ring.Count > 0;
        });

    // The area of some faces across the line, in a box.
    public double AreaOn(IEnumerable<int> faces, SectionPoint least, SectionPoint most)
        => faces.Sum(face => Math.Abs(_brep.Faces[face].Loops.Sum(loop => AreaIn([.. loop.Vertices.Select(vertex => new SectionPoint(_places[vertex].U, _places[vertex].V))], least, most))));

    // The area of the flat cut of a region, in a box.
    public double AreaOn(Region region, double station, SectionPoint least, SectionPoint most)
        => region.Outlines.Sum(outline => AreaIn([.. outline.Select(side => At(side.Edge, station))], least, most));

    private static double AreaIn(List<SectionPoint> ring, SectionPoint least, SectionPoint most)
    {
        var kept = ring.Select(place => (double[])[place.U, place.V]).ToList();
        foreach (var (axis, limit, sign) in new[] { (0, least.U, 1), (0, -most.U, -1), (1, least.V, 1), (1, -most.V, -1) })
            kept = Clip(kept, axis, limit, sign);
        return Enumerable.Range(1, Math.Max(0, kept.Count - 2)).Sum(i =>
            ((kept[i][0] - kept[0][0]) * (kept[i + 1][1] - kept[0][1]) - (kept[i + 1][0] - kept[0][0]) * (kept[i][1] - kept[0][1])) / 2);
    }

    private static List<double[]> Clip(List<double[]> ring, int axis, double limit, int sign)
    {
        var kept = new List<double[]>();
        for (var i = 0; i < ring.Count; i++)
        {
            var (from, to) = (ring[i], ring[(i + 1) % ring.Count]);
            var (a, b) = (sign * from[axis] - limit, sign * to[axis] - limit);
            if (a >= 0)
                kept.Add(from);
            if ((a >= 0) != (b >= 0))
                kept.Add([.. Enumerable.Range(0, from.Length).Select(k => from[k] + (to[k] - from[k]) * a / (a - b))]);
        }
        return kept;
    }
}
