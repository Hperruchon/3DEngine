using Design.Core.Drawing;
using Design.Kernel;
using Design.Mechanics.Bars;

namespace Design.Core.Queries;

// ADR-0407 (row S4.2, TASK-0820): the thin zones of a solid. Two flat faces that look away from each other, with material between them, give the
// thickness h. The corners of the solid cut the plane of these faces into cells, and a line through the middle of each cell gives the thickness of
// the material there. A cell with 2 h or more holds the zone; a thinner one is a part of the zone.
internal sealed class ThinZones
{
    // The work of one body, as a count of edges and cells. Above it the list is not complete.
    private const long WorkLimit = 200_000_000;

    // A holder that is higher than this many thicknesses counts as this high. The corners farther away then need no cell.
    private const double FarthestHolder = 10;

    // One cell of the plane needs about as much memory and time as this many edges.
    private const long CellWork = 50;

    // Below 3 thicknesses from one side to the other, a zone is a block (resistance.md, A7).
    private const double Shortest = 3;

    private const double Near = SolidSlices.Near;

    // What is next to a side of a zone: air, a thicker part, or a wider part with the same thickness.
    private enum Next { Air, Holder, Wider }

    private sealed record Face(double[][] Corners, int[][] Loops, double[] Normal, double Offset, FaceTag Tag, bool Round);

    // The material on the line through one cell, from Low to High, and its faces. The zone lies between 0 and its thickness.
    private readonly record struct Cell(double Low, double High, int LowFace, int HighFace, bool Thick, bool Several)
    {
        public bool IsAir => High <= Low;
    }

    // The holder at one side: how far it goes out from the zone, its height, and its length along the side. Null when the side has a free part.
    internal sealed record Holder(double Width, double Height, double Span);

    // One zone. Bend goes out of the zone, so the thickness is the smallest size. For a zone with two opposite holders or one, Length goes from the held side. Whole
    // says that the zone is a rectangle with one thickness, and that each side is held on its whole length or is free.
    // Linked says that thick material joins the holders of all held sides (item 2).
    internal sealed record Zone(string Kind, int HeldEdges, double Length, double Width, double Thickness, double? Thinnest, FaceTag Face, FaceTag Opposite,
        double[] Middle, IReadOnlyList<string> Shape, IReadOnlyList<Holder> Along, IReadOnlyList<Holder> Across, bool Linked);

    private sealed record Found(Zone Zone, Grid Grid, bool[,] Set, double Area, double SeedArea);

    private readonly List<Face> _faces = [];
    private readonly CancellationToken _ct;
    private long _work;

    private ThinZones(Brep brep, IReadOnlyDictionary<FaceTag, SideCurve> curves, CancellationToken ct)
    {
        _ct = ct;
        // The numbers go from the first corner of the solid, so a body far from the origin keeps its small sizes.
        var origin = brep.Vertices[0];
        var places = brep.Vertices.Select(vertex => Numbers((vertex - origin).ToDoubles())).ToArray();
        foreach (var face in brep.Faces)
        {
            var normal = Unit(Numbers(face.Plane.Normal.ToDoubles()));
            _faces.Add(new(places, [.. face.Loops.Select(loop => loop.Vertices.ToArray())], normal, Dot(normal, places[face.Loops[0].Vertices[0]]), face.Tag, curves.ContainsKey(face.Tag)));
        }
    }

    // The zones, the largest one first. Complete is false when the solid needs too much work.
    public static (IReadOnlyList<Zone> Zones, bool Complete) Find(KernelSolid solid, IReadOnlyDictionary<FaceTag, SideCurve> curves, CancellationToken ct)
    {
        var brep = Brep.Of(solid);
        if (brep.Faces.Count == 0)
            return ([], true);
        var origin = Numbers(brep.Vertices[0].ToDoubles());
        var (found, complete) = new ThinZones(brep, curves, ct).Run();
        return ([.. found.Select(zone => zone with { Middle = Add(zone.Middle, origin) })], complete);
    }

    private (IReadOnlyList<Zone> Zones, bool Complete) Run()
    {
        var planes = Planes();
        var found = new List<Found>();
        var complete = true;
        for (var a = 0; a < planes.Count && complete; a++)
            for (var b = a + 1; b < planes.Count && complete; b++)
            {
                _ct.ThrowIfCancellationRequested();
                var (one, other) = (_faces[planes[a][0]], _faces[planes[b][0]]);
                // The two normals look away from each other, and the material is between the planes.
                var thickness = one.Offset + other.Offset;
                if (Dot(one.Normal, other.Normal) > -1 + 1e-9 || Length(Cross(one.Normal, other.Normal)) > 1e-9 || thickness <= Near || !MayBeThin(planes[a], planes[b], thickness))
                    continue;
                if (_work > WorkLimit)
                    complete = false;
                else
                    complete = Pair(planes[a], planes[b], thickness, found);
            }

        // The two faces of a zone and the two sides of a step can give the same zone. The one with the most cells of its own thickness stays. A small zone in a large one stays too.
        var kept = new List<Found>();
        foreach (var one in found.OrderByDescending(one => one.SeedArea).ThenByDescending(one => one.Area))
        {
            _ct.ThrowIfCancellationRequested();
            if (_work > WorkLimit)
            {
                complete = false;
                break;
            }
            if (!kept.Any(other => Shared(one, other) > one.Area / 2 && (Math.Abs(one.Zone.Thickness - other.Zone.Thickness) <= Near || one.Area > other.Area / 2)))
                kept.Add(one);
        }
        return ([.. kept.OrderByDescending(one => one.Area).Select(one => one.Zone)], complete);
    }

    // The flat faces of each plane, one plane for each side.
    private List<List<int>> Planes()
    {
        var planes = new List<List<int>>();
        for (var i = 0; i < _faces.Count; i++)
        {
            if (_faces[i].Round)
                continue;
            var plane = planes.FirstOrDefault(plane => Math.Abs(_faces[plane[0]].Offset - _faces[i].Offset) <= Near && Dot(_faces[plane[0]].Normal, _faces[i].Normal) > 0
                && Length(Cross(_faces[plane[0]].Normal, _faces[i].Normal)) <= 1e-9);
            _work += planes.Count;
            if (plane is null)
                planes.Add([i]);
            else
                plane.Add(i);
        }
        return planes;
    }

    // Two planes with a small common box have no thin zone.
    private bool MayBeThin(List<int> one, List<int> other, double thickness)
    {
        var (u, v) = Axes(one, other);
        ((double Low, double High) U, (double Low, double High) V) Box(List<int> faces) => (Range(faces, u), Range(faces, v));
        var (first, second) = (Box(one), Box(other));
        var (wide, high) = (Math.Min(first.U.High, second.U.High) - Math.Max(first.U.Low, second.U.Low), Math.Min(first.V.High, second.V.High) - Math.Max(first.V.Low, second.V.Low));
        return Math.Min(wide, high) > Near && Math.Max(wide, high) >= thickness;
    }

    private (double Low, double High) Range(List<int> faces, double[] axis)
    {
        var (low, high) = (double.MaxValue, double.MinValue);
        foreach (var corner in faces.SelectMany(face => _faces[face].Loops[0]))
        {
            var place = Dot(_faces[0].Corners[corner], axis);
            (low, high) = (Math.Min(low, place), Math.Max(high, place));
            _work++;
        }
        return (low, high);
    }

    // The directions of the cells: the one with the most length of edges on the two planes, and the one square to it.
    private (double[] U, double[] V) Axes(List<int> one, List<int> other)
    {
        var normal = _faces[one[0]].Normal;
        var edges = new List<(double[] Way, double Length)>();
        foreach (var loop in one.Concat(other).SelectMany(face => _faces[face].Loops))
            for (var i = 0; i < loop.Length; i++)
            {
                var step = Subtract(_faces[0].Corners[loop[(i + 1) % loop.Length]], _faces[0].Corners[loop[i]]);
                var length = Length(step);
                if (length <= Near)
                    continue;
                var way = Unit(step);
                var known = edges.FindIndex(edge => Math.Min(Math.Abs(Dot(edge.Way, way)), Length(Cross(edge.Way, way))) < 1e-7);
                _work += edges.Count;
                if (known < 0)
                    edges.Add((way, length));
                else
                    edges[known] = (edges[known].Way, edges[known].Length + length);
            }
        var u = edges.MaxBy(edge => edge.Length).Way;
        u = Unit(Subtract(u, Times(normal, Dot(u, normal))));
        return (u, Cross(normal, u));
    }

    // The cells of two planes. W goes along the first normal, and the second plane is at 0.
    private sealed class Grid(double[] u, double[] v, double[] w, double zero, double thickness, List<double> us, List<double> vs)
    {
        public double[] U { get; } = u;
        public double[] V { get; } = v;
        public double[] W { get; } = w;
        public double Zero { get; } = zero;
        public double Thickness { get; } = thickness;
        public List<double> Us { get; } = us;
        public List<double> Vs { get; } = vs;
        public Cell[,] Cells { get; } = new Cell[us.Count - 1, vs.Count - 1];
        // The material of a cell that has more than the piece in Cells, or another one, near the zone.
        public Dictionary<(int I, int J), List<(double Low, double High)>> Others { get; } = [];

        // The cells with a sloped or round face near the zone, at any height.
        public bool[,] SlopedAnywhere { get; } = new bool[us.Count - 1, vs.Count - 1];

        public int Columns => Us.Count - 1;
        public int Rows => Vs.Count - 1;

        // The cells with a sloped or round face near the material of the zone. The line in the middle does not speak for such a cell.
        public bool[,] Sloped { get; } = new bool[us.Count - 1, vs.Count - 1];

        public double Area(int i, int j) => (Us[i + 1] - Us[i]) * (Vs[j + 1] - Vs[j]);

        public double[] Place(double a, double b, double c) => Add(Add(Times(U, a), Times(V, b)), Times(W, c + Zero));
    }

    private bool Pair(List<int> one, List<int> other, double thickness, List<Found> found)
    {
        if (Cut(one, other, thickness) is not { } grid)
            return _work <= WorkLimit;

        var done = new bool[grid.Columns, grid.Rows];
        for (var i = 0; i < grid.Columns; i++)
            for (var j = 0; j < grid.Rows; j++)
            {
                if (done[i, j] || !IsSeed(grid, i, j))
                    continue;
                var whole = Flood(grid, i, j, null);
                Each(whole, (a, b) => done[a, b] = true);
                var rest = (bool[,])whole.Clone();
                foreach (var arm in Arms(grid, rest, false).Concat(Arms(grid, rest, true)).ToList())
                    Add(grid, arm, whole, true, found);
                while (First(rest) is { } start)
                {
                    var part = Flood(grid, start.I, start.J, rest);
                    Each(part, (a, b) => rest[a, b] = false);
                    Add(grid, part, whole, false, found);
                }
            }
        return true;
    }

    private Grid? Cut(List<int> one, List<int> other, double thickness)
    {
        var (u, v) = Axes(one, other);
        var w = _faces[one[0]].Normal;
        var zero = -_faces[other[0]].Offset;
        var corners = _faces[0].Corners;
        var places = corners.Select(corner => (U: Dot(corner, u), V: Dot(corner, v), W: Dot(corner, w) - zero)).ToArray();
        _work += corners.Length * 3L;
        var (bottom, top) = (-FarthestHolder * thickness, (FarthestHolder + 1) * thickness);
        var near = Enumerable.Range(0, _faces.Count).Where(face => _faces[face].Loops[0].Min(corner => places[corner].W) < top && _faces[face].Loops[0].Max(corner => places[corner].W) > bottom).ToList();
        var used = near.SelectMany(face => _faces[face].Loops.SelectMany(loop => loop)).Distinct().ToList();
        var (us, vs) = (Stations(used.Select(corner => places[corner].U)), Stations(used.Select(corner => places[corner].V)));
        _work += CellWork * us.Count * vs.Count;
        if (_work > WorkLimit)
            return null;
        var grid = new Grid(u, v, w, zero, thickness, us, vs);

        // Along each column of cells, the edges of each face give the pieces of the line in this face.
        var hits = new List<(double Low, double High, int Face, bool Enters)>();
        var crossings = new List<double>();
        var events = new List<(double W, bool Enters, int Face)>();
        for (var i = 0; i < grid.Columns; i++)
        {
            _ct.ThrowIfCancellationRequested();
            if (_work > WorkLimit)
                return null;
            // Not the exact middle: a line there can touch a corner of a symmetric part.
            var across = grid.Us[i] + ((grid.Us[i + 1] - grid.Us[i]) * 0.4871);
            hits.Clear();
            for (var face = 0; face < _faces.Count; face++)
            {
                var slope = Dot(_faces[face].Normal, w);
                if (Math.Abs(slope) < 1e-9)
                    continue;
                crossings.Clear();
                foreach (var loop in _faces[face].Loops)
                    for (var k = 0; k < loop.Length; k++)
                    {
                        var (from, to) = (places[loop[k]], places[loop[(k + 1) % loop.Length]]);
                        if (from.U > across != to.U > across)
                            crossings.Add(from.V + ((to.V - from.V) * ((across - from.U) / (to.U - from.U))));
                    }
                _work += _faces[face].Loops.Sum(loop => loop.Length);
                crossings.Sort();
                for (var k = 0; k + 1 < crossings.Count; k += 2)
                    hits.Add((crossings[k], crossings[k + 1], face, slope < 0));
            }
            for (var j = 0; j < grid.Rows; j++)
            {
                var along = grid.Vs[j] + ((grid.Vs[j + 1] - grid.Vs[j]) * 0.4871);
                events.Clear();
                _work += hits.Count;
                foreach (var hit in hits)
                    if (hit.Low < along && along <= hit.High)
                    {
                        var normal = _faces[hit.Face].Normal;
                        events.Add(((_faces[hit.Face].Offset - (Dot(normal, u) * across) - (Dot(normal, v) * along)) / Dot(normal, w) - zero, hit.Enters, hit.Face));
                    }
                List<(double Low, double High)> pieces = [];
                grid.Cells[i, j] = Material(events, thickness, pieces);
                if (pieces.Count > 1 || (pieces.Count == 1 && grid.Cells[i, j].IsAir))
                    grid.Others[(i, j)] = pieces;
            }
        }
        Slope(grid, places, bottom, top);
        return _work <= WorkLimit ? grid : null;
    }

    // The piece of material on a line that shares the most with the zone.
    private static Cell Material(List<(double W, bool Enters, int Face)> events, double thickness, List<(double Low, double High)> all)
    {
        events.Sort((a, b) => a.W != b.W ? a.W.CompareTo(b.W) : b.Enters.CompareTo(a.Enters));
        var (depth, pieces) = (0, 0);
        var (from, best) = (default((double W, int Face)), default(Cell));
        double most = Near;
        foreach (var (w, enters, face) in events)
        {
            if (enters && depth++ == 0)
                from = (w, face);
            if (enters || --depth != 0)
                continue;
            all.Add((from.W, w));
            var shared = Math.Min(w, thickness) - Math.Max(from.W, 0);
            if (shared <= Near)
                continue;
            pieces++;
            if (shared > most)
                (most, best) = (shared, new(from.W, w, from.Face, face, w - from.W >= (2 * thickness) - Near, false));
        }
        return best with { Several = pieces > 1 };
    }

    private void Slope(Grid grid, (double U, double V, double W)[] places, double bottom, double top)
    {
        foreach (var face in _faces)
        {
            var (a, b, c) = (Math.Abs(Dot(face.Normal, grid.U)), Math.Abs(Dot(face.Normal, grid.V)), Math.Abs(Dot(face.Normal, grid.W)));
            if (Math.Max(a, Math.Max(b, c)) > 1 - 1e-12 && face.Loops.All(loop => Straight(loop, places)))
                continue;
            var corners = face.Loops[0].Select(corner => places[corner]).ToList();
            var (low, high) = (corners.Min(corner => corner.W), corners.Max(corner => corner.W));
            if (low >= top || high <= bottom)
                continue;
            var (firstU, lastU, firstV, lastV) = (corners.Min(corner => corner.U), corners.Max(corner => corner.U), corners.Min(corner => corner.V), corners.Max(corner => corner.V));
            for (var i = 0; i < grid.Columns; i++)
                if (grid.Us[i + 1] > firstU + Near && grid.Us[i] < lastU - Near)
                    for (var j = 0; j < grid.Rows; j++)
                    {
                        _work++;
                        if (grid.Vs[j + 1] <= firstV + Near || grid.Vs[j] >= lastV - Near)
                            continue;
                        grid.SlopedAnywhere[i, j] = true;
                        // A face above or below the material of this cell changes nothing.
                        var (from, to) = grid.Cells[i, j] is { IsAir: false } cell ? (cell.Low, cell.High) : (0, grid.Thickness);
                        grid.Sloped[i, j] |= high > from - Near && low < to + Near;
                    }
        }
    }

    // Each edge of a loop goes along one direction of the cells.
    private static bool Straight(int[] loop, (double U, double V, double W)[] places)
    {
        for (var k = 0; k < loop.Length; k++)
        {
            var (from, to) = (places[loop[k]], places[loop[(k + 1) % loop.Length]]);
            if ((Math.Abs(from.U - to.U) > Near ? 1 : 0) + (Math.Abs(from.V - to.V) > Near ? 1 : 0) + (Math.Abs(from.W - to.W) > Near ? 1 : 0) > 1)
                return false;
        }
        return true;
    }

    private static List<double> Stations(IEnumerable<double> places)
    {
        var stations = new List<double>();
        foreach (var place in places.Order())
            if (stations.Count == 0 || place - stations[^1] > Near)
                stations.Add(place);
        return stations;
    }

    private static bool IsSeed(Grid grid, int i, int j)
        => grid.Cells[i, j] is { IsAir: false } cell && Math.Abs(cell.Low) <= Near && Math.Abs(cell.High - grid.Thickness) <= Near;

    // The two cells have material that touches.
    private static bool Touch(Cell a, Cell b) => !a.IsAir && !b.IsAir && Math.Min(a.High, b.High) - Math.Max(a.Low, b.Low) > Near;

    private bool[,] Flood(Grid grid, int i, int j, bool[,]? inside)
    {
        _work += (long)grid.Columns * grid.Rows;
        var set = new bool[grid.Columns, grid.Rows];
        var next = new Stack<(int I, int J)>([(i, j)]);
        set[i, j] = true;
        while (next.TryPop(out var at))
            foreach (var (a, b) in new[] { (at.I - 1, at.J), (at.I + 1, at.J), (at.I, at.J - 1), (at.I, at.J + 1) })
                if (a >= 0 && b >= 0 && a < grid.Columns && b < grid.Rows && !set[a, b] && inside?[a, b] != false && !grid.Cells[a, b].Thick && Touch(grid.Cells[at.I, at.J], grid.Cells[a, b]))
                {
                    set[a, b] = true;
                    next.Push((a, b));
                }
        return set;
    }

    // The narrow arms in the plane of a zone, between two slots or a slot and an edge. An arm has two free sides, a width of at most half of its length (ADR-0803), and
    // one end or two ends in a part that is at least two times as wide. The arms leave the set.
    private List<bool[,]> Arms(Grid grid, bool[,] set, bool turned)
    {
        var (count, rows) = turned ? (grid.Rows, grid.Columns) : (grid.Columns, grid.Rows);
        var (us, vs) = turned ? (grid.Vs, grid.Us) : (grid.Us, grid.Vs);
        bool In(int i, int j) => i >= 0 && j >= 0 && i < count && j < rows && (turned ? set[j, i] : set[i, j]);
        Cell At(int i, int j) => i < 0 || j < 0 || i >= count || j >= rows ? default : turned ? grid.Cells[j, i] : grid.Cells[i, j];

        var runs = new List<(int From, int To)>[count];
        for (var i = 0; i < count; i++)
        {
            runs[i] = [];
            for (var j = 0; j < rows; j++)
                if (In(i, j))
                {
                    if (runs[i].Count > 0 && runs[i][^1].To == j && Touch(At(i, j - 1), At(i, j)))
                        runs[i][^1] = (runs[i][^1].From, j + 1);
                    else
                        runs[i].Add((j, j + 1));
                }
        }
        double Wide((int From, int To) run) => vs[run.To] - vs[run.From];
        bool Free(int i, (int From, int To) run) => !Touch(At(i, run.From - 1), At(i, run.From)) && !Touch(At(i, run.To), At(i, run.To - 1));
        List<int> Links(int i, int run, int to) => to < 0 || to >= count ? [] :
            [.. Enumerable.Range(0, runs[to].Count).Where(other => Enumerable.Range(0, rows).Any(j => j >= runs[i][run].From && j < runs[i][run].To && j >= runs[to][other].From && j < runs[to][other].To && Touch(At(i, j), At(to, j))))];

        var arms = new List<bool[,]>();
        var seen = new HashSet<(int I, int Run)>();
        for (var i = 0; i < count; i++)
            for (var run = 0; run < runs[i].Count; run++)
            {
                if (!Free(i, runs[i][run]) || !seen.Add((i, run)))
                    continue;
                var chain = new List<(int I, int Run)> { (i, run) };
                double after = 0;
                while (true)
                {
                    var (at, current) = chain[^1];
                    var links = Links(at, current, at + 1);
                    _work += rows;
                    if (links.Count == 0)
                        break;
                    after = links.Sum(link => Wide(runs[at + 1][link]));
                    if (links.Count > 1 || Links(at + 1, links[0], at).Count > 1 || !Free(at + 1, runs[at + 1][links[0]]) || after >= 2 * Wide(runs[at][current]) || 2 * after <= Wide(runs[at][current]))
                        break;
                    after = 0;
                    chain.Add((at + 1, links[0]));
                    seen.Add((at + 1, links[0]));
                }
                var before = Links(i, run, i - 1).Sum(link => Wide(runs[i - 1][link]));
                double Long((int I, int Run) piece) => us[piece.I + 1] - us[piece.I];
                var main = Most(chain.Select(piece => (Wide(runs[piece.I][piece.Run]), Long(piece))));
                // The round corners at the end belong to the wide part.
                while (after > 0 && chain.Count > 0 && Wide(runs[chain[^1].I][chain[^1].Run]) > main + Near)
                    chain.RemoveAt(chain.Count - 1);
                while (before > 0 && chain.Count > 0 && Wide(runs[chain[0].I][chain[0].Run]) > main + Near)
                    chain.RemoveAt(0);
                var length = chain.Sum(Long);
                if (Math.Max(before, after) < 2 * main - Near || length < 2 * main - Near || length < Shortest * grid.Thickness - Near)
                    continue;
                var arm = new bool[grid.Columns, grid.Rows];
                foreach (var piece in chain)
                    for (var j = runs[piece.I][piece.Run].From; j < runs[piece.I][piece.Run].To; j++)
                        (turned ? ref arm[j, piece.I] : ref arm[piece.I, j]) = true;
                arms.Add(arm);
            }
        foreach (var arm in arms)
            Each(arm, (a, b) => set[a, b] = false);
        return arms;
    }

    // One side of a zone, line by line: where it is, and what is next to it.
    private sealed record Side(double Place, double HeldPart, bool OnePlace, bool HasArm, bool SmallContact, Holder? Holder, IReadOnlyList<(int I, int J)> Cells);

    private void Add(Grid grid, bool[,] set, bool[,] whole, bool arm, List<Found> found)
    {
        Side[] sides = [SideOf(grid, set, whole, arm, false, -1), SideOf(grid, set, whole, arm, false, 1), SideOf(grid, set, whole, arm, true, -1), SideOf(grid, set, whole, arm, true, 1)];
        var (across, up) = (sides[1].Place - sides[0].Place, sides[3].Place - sides[2].Place);
        if (across <= Near || up <= Near)
            return;
        var held = sides.Select(side => side.HeldPart > 0.5 + 1e-9).ToArray();
        var edges = held.Count(side => side);
        var (byU, byV) = ((held[0] ? 1 : 0) + (held[1] ? 1 : 0), (held[2] ? 1 : 0) + (held[3] ? 1 : 0));
        // The first size goes from holder to holder, or from the holder to the free end.
        var alongU = byU == byV ? across >= up : byU > byV;
        var (length, width) = alongU ? (across, up) : (up, across);
        var kind = (edges, Math.Abs(byU - byV)) switch
        {
            (0, _) => ThinZoneWords.Plate,
            (1, _) => ThinZoneWords.Tongue,
            (2, 2) => ThinZoneWords.Bridge,
            (2, _) => ThinZoneWords.Corner,
            (3, _) => ThinZoneWords.Wall,
            _ => ThinZoneWords.Panel,
        };
        var thickness = grid.Thickness;
        if (length < (Shortest * thickness) - Near || width < (kind is ThinZoneWords.Tongue or ThinZoneWords.Bridge ? 1 : Shortest) * thickness - Near)
            return;

        double area = 0, seeds = 0, inside = 0;
        double? thinnest = double.MaxValue;
        bool sloped = false, steps = false;
        var (faces, opposites) = (new Dictionary<int, double>(), new Dictionary<int, double>());
        Each(set, (i, j) =>
        {
            var (cell, size) = (grid.Cells[i, j], grid.Area(i, j));
            area += size;
            sloped |= grid.Sloped[i, j];
            thinnest = Math.Min(thinnest!.Value, cell.High - cell.Low);
            if (grid.Us[i] >= sides[0].Place - Near && grid.Us[i + 1] <= sides[1].Place + Near && grid.Vs[j] >= sides[2].Place - Near && grid.Vs[j + 1] <= sides[3].Place + Near)
                inside += size;
            if (!IsSeed(grid, i, j) || cell.Several)
                steps = true;
            if (!IsSeed(grid, i, j))
                return;
            seeds += size;
            faces[cell.HighFace] = faces.GetValueOrDefault(cell.HighFace) + size;
            opposites[cell.LowFace] = opposites.GetValueOrDefault(cell.LowFace) + size;
        });
        if (faces.Count == 0)
            return;

        var shape = new List<string>();
        var full = across * up;
        if (inside < full * (1 - 1e-9) || area > full * (1 + 1e-9) || sides.Any(side => !side.OnePlace))
            shape.Add(ThinZoneWords.NotRectangle);
        if (sloped || Beside(grid, set))
            shape.Add(ThinZoneWords.Sloped);
        if (steps)
            shape.Add(ThinZoneWords.Steps);
        if (sides.Any(side => side.HasArm || side.SmallContact || side.HeldPart is > 1e-9 and < 1 - 1e-9))
            shape.Add(ThinZoneWords.PartlyHeld);
        if (sides.Where((side, k) => held[k] && side.Holder is null).Any())
            shape.Add(ThinZoneWords.ThinHolder);
        Holder[] Of(int first) => [.. new[] { first, first + 1 }.Where(k => held[k] && sides[k].Holder is not null).Select(k => sides[k].Holder!)];
        var middle = grid.Place((sides[0].Place + sides[1].Place) / 2, (sides[2].Place + sides[3].Place) / 2, thickness / 2);
        var zone = new Zone(kind, edges, length, width, thickness, sloped ? null : thinnest, _faces[faces.MaxBy(face => face.Value).Key].Tag, _faces[opposites.MaxBy(face => face.Value).Key].Tag,
            middle, shape, Of(alongU ? 0 : 2), Of(alongU ? 2 : 0),
            kind is ThinZoneWords.Bridge or ThinZoneWords.Panel && shape.Count == 0
                && Linked(grid, [.. sides.Where((_, k) => held[k]).SelectMany(side => side.Cells)], kind == ThinZoneWords.Panel ? Math.Max(length, width) : width));
        found.Add(new(zone, grid, set, area, seeds));
    }

    // A sloped face in a cell next to the zone: the holder there can be another one than the line in the middle says.
    private static bool Beside(Grid grid, bool[,] set)
    {
        var beside = false;
        Each(set, (i, j) =>
        {
            for (var a = Math.Max(0, i - 1); a <= Math.Min(grid.Columns - 1, i + 1); a++)
                for (var b = Math.Max(0, j - 1); b <= Math.Min(grid.Rows - 1, j + 1); b++)
                    beside |= grid.Sloped[a, b];
        });
        return beside;
    }

    private static Side SideOf(Grid grid, bool[,] set, bool[,] whole, bool arm, bool turned, int step)
    {
        var (count, rows) = turned ? (grid.Rows, grid.Columns) : (grid.Columns, grid.Rows);
        var (us, vs) = turned ? (grid.Vs, grid.Us) : (grid.Us, grid.Vs);
        bool In(bool[,] cells, int i, int j) => i >= 0 && i < count && (turned ? cells[j, i] : cells[i, j]);
        Cell At(int i, int j) => i < 0 || i >= count ? default : turned ? grid.Cells[j, i] : grid.Cells[i, j];
        bool Bad(int i, int j) => turned ? grid.Sloped[j, i] : grid.Sloped[i, j];

        var places = new List<(double Place, double Length)>();
        double all = 0, held = 0;
        var holder = new List<(int I, int J)>();
        var (thick, arms, small) = (true, false, false);
        // What is made can be thinner than what is drawn, so a smaller contact can be no contact.
        var contact = HeldBar.MadeSize(grid.Thickness).Low ?? grid.Thickness;
        for (var j = 0; j < rows; j++)
        {
            var i = step < 0 ? 0 : count - 1;
            while (i >= 0 && i < count && !In(set, i, j))
                i -= step;
            if (i < 0 || i >= count)
                continue;
            var length = vs[j + 1] - vs[j];
            places.Add((step < 0 ? us[i] : us[i + 1], length));
            all += length;
            var next = i + step;
            var kind = !Touch(At(i, j), At(next, j)) ? Next.Air : At(next, j).Thick ? Next.Holder : In(whole, next, j) ? Next.Wider : Next.Air;
            // The wide part holds an arm. An arm does not hold the wide part, but the side is not free there.
            arms |= !arm && kind == Next.Wider;
            if (kind == Next.Air || (!arm && kind == Next.Wider))
                continue;
            held += length;
            small |= Math.Min(At(i, j).High, At(next, j).High) - Math.Max(At(i, j).Low, At(next, j).Low) < contact - Near;
            thick &= kind == Next.Holder;
            holder.Add((next, j));
        }
        var place = Most(places);
        var one = places.All(at => Math.Abs(at.Place - place) <= Near);
        return new(place, held / all, one, arms, small, thick && one && held > all * (1 - 1e-9) ? HolderOf() : null, [.. holder.Select(at => turned ? (at.J, at.I) : (at.I, at.J))]);

        // The part of the holder that is the same along the whole side, and how far it goes on past the two ends of the side.
        Holder HolderOf()
        {
            var (low, high) = (holder.Max(at => At(at.I, at.J).Low), holder.Min(at => At(at.I, at.J).High));
            (low, high) = (Math.Max(low, -FarthestHolder * grid.Thickness), Math.Min(high, (FarthestHolder + 1) * grid.Thickness));
            var start = holder[0].I;
            bool Same(int i, int j) => i >= 0 && i < count && j >= 0 && j < rows && !Bad(i, j) && At(i, j) is { IsAir: false } cell && cell.Low <= low + Near && cell.High >= high - Near;
            var end = start;
            while (holder.All(at => Same(end, at.J)))
                end += step;
            var (first, last) = (holder[0].J, holder[^1].J);
            bool Row(int j) => Enumerable.Range(Math.Min(start, end - step), Math.Abs(end - start)).All(i => Same(i, j));
            if (end == start)
                return new(0, high - low, 0);
            while (Row(first - 1))
                first--;
            while (Row(last + 1))
                last++;
            return new(step < 0 ? us[start + 1] - us[end + 1] : us[end] - us[start], high - low, vs[last + 1] - vs[first]);
        }
    }

    // A block at the end of a bar holds nothing when nothing holds the block. So thick material must join all holders, past the zone: a column of it, H
    // high and as wide as W along and across, can move from each holder to each other one. H is 2, 4 or 8 thicknesses, and W is at least one. Such a
    // column is at least 10 times as stiff as the zone. Farther than FarthestHolder, and in a cell with a slope, no material counts.
    private bool Linked(Grid grid, (int I, int J)[] holders, double zoneWidth)
        => new[] { 2, 4, 8 }.Any(high => Linked(grid, holders, high * grid.Thickness, Math.Max(grid.Thickness, 10 * zoneWidth / (high * high * high)) - (10 * Near)));

    private bool Linked(Grid grid, (int I, int J)[] holders, double high, double wide)
    {
        var (lowU, lowV) = (Places(grid.Us, wide), Places(grid.Vs, wide));
        if (lowU.Count == 0 || lowV.Count == 0)
            return false;
        _work += (long)lowU.Count * lowV.Count;
        if (_work > WorkLimit)
            return false;
        var (bottom, top) = (-FarthestHolder * grid.Thickness, (FarthestHolder + 1) * grid.Thickness);
        var groups = new List<int>();
        int Group(int at)
        {
            while (groups[at] != at)
                at = groups[at] = groups[groups[at]];
            return at;
        }
        var touched = holders.Distinct().ToDictionary(cell => cell, _ => new List<int>());
        var columns = new List<(double Low, double High, int Group)>[lowU.Count, lowV.Count];
        for (var a = 0; a < lowU.Count; a++)
        {
            _ct.ThrowIfCancellationRequested();
            for (var b = 0; b < lowV.Count; b++)
            {
                List<(double Low, double High)> free = [(bottom, top)];
                for (var i = lowU[a].From; i <= lowU[a].To && free.Count > 0; i++)
                    for (var j = lowV[b].From; j <= lowV[b].To && free.Count > 0; j++)
                    {
                        _work++;
                        if (free.Count == 1 && !grid.SlopedAnywhere[i, j] && !grid.Others.ContainsKey((i, j)))
                        {
                            var (low, up) = (Math.Max(free[0].Low, grid.Cells[i, j].Low), Math.Min(free[0].High, grid.Cells[i, j].High));
                            if (up - low >= high - Near)
                                free[0] = (low, up);
                            else
                                free.Clear();
                            continue;
                        }
                        free = [.. free.SelectMany(one => MaterialOf(grid, i, j).Select(other => (Low: Math.Max(one.Low, other.Low), High: Math.Min(one.High, other.High)))).Where(piece => piece.High - piece.Low >= high - Near)];
                    }
                if (_work > WorkLimit)
                    return false;
                columns[a, b] = [];
                foreach (var (from, to) in free)
                {
                    var group = groups.Count;
                    groups.Add(group);
                    columns[a, b].Add((from, to, group));
                    foreach (var other in (a > 0 ? columns[a - 1, b] : []).Concat(b > 0 ? columns[a, b - 1] : []))
                        if (Math.Min(to, other.High) - Math.Max(from, other.Low) >= high - Near)
                            groups[Group(other.Group)] = Group(group);
                    if (Math.Min(to, grid.Thickness) - Math.Max(from, 0) > Near)
                        for (var i = lowU[a].From; i <= lowU[a].To; i++)
                            for (var j = lowV[b].From; j <= lowV[b].To; j++)
                                if (touched.TryGetValue((i, j), out var list))
                                    list.Add(group);
                }
            }
        }
        return touched.Values.Select(list => list.Select(Group).ToHashSet()).Aggregate((one, other) => [.. one.Intersect(other)]).Count > 0;
    }

    private static IEnumerable<(double Low, double High)> MaterialOf(Grid grid, int i, int j)
        => grid.SlopedAnywhere[i, j] ? [] : grid.Others.TryGetValue((i, j), out var pieces) ? pieces : grid.Cells[i, j] is { IsAir: false } cell ? [(cell.Low, cell.High)] : [];

    // The places of a square between the stations: for each one, the first and the last cell that it covers.
    private static List<(int From, int To)> Places(List<double> stations, double wide)
    {
        var last = stations[^1] - wide;
        var starts = Stations(stations.Concat(stations.Select(place => place - wide)).Where(place => place >= stations[0] && place <= last));
        return [.. starts.Zip(starts.Skip(1), (from, to) => (from + to) / 2).Select(place => (Index(stations, place), Index(stations, place + wide)))];
    }

    // The value with the most length.
    private static double Most(IEnumerable<(double Value, double Length)> all)
    {
        var sums = new List<(double Value, double Length)>();
        foreach (var (value, length) in all.OrderBy(one => one.Value))
            if (sums.Count > 0 && value - sums[^1].Value <= Near)
                sums[^1] = (sums[^1].Value, sums[^1].Length + length);
            else
                sums.Add((value, length));
        return sums.MaxBy(one => one.Length).Value;
    }

    // The area of a zone that is also in another one.
    private double Shared(Found one, Found other)
    {
        double shared = 0;
        Each(one.Set, (i, j) =>
        {
            _work++;
            var cell = one.Grid.Cells[i, j];
            var place = one.Grid.Place((one.Grid.Us[i] + one.Grid.Us[i + 1]) / 2, (one.Grid.Vs[j] + one.Grid.Vs[j + 1]) / 2, (cell.Low + cell.High) / 2);
            var (a, b) = (Index(other.Grid.Us, Dot(place, other.Grid.U)), Index(other.Grid.Vs, Dot(place, other.Grid.V)));
            var height = Dot(place, other.Grid.W) - other.Grid.Zero;
            if (a >= 0 && b >= 0 && other.Set[a, b] && other.Grid.Cells[a, b] is var there && height > there.Low - Near && height < there.High + Near)
                shared += one.Grid.Area(i, j);
        });
        return shared;
    }

    private static int Index(List<double> stations, double place)
    {
        var at = stations.BinarySearch(place);
        at = at < 0 ? ~at - 1 : at;
        return at >= 0 && at < stations.Count - 1 ? at : -1;
    }

    private static void Each(bool[,] set, Action<int, int> act)
    {
        for (var i = 0; i < set.GetLength(0); i++)
            for (var j = 0; j < set.GetLength(1); j++)
                if (set[i, j])
                    act(i, j);
    }

    private static (int I, int J)? First(bool[,] set)
    {
        for (var i = 0; i < set.GetLength(0); i++)
            for (var j = 0; j < set.GetLength(1); j++)
                if (set[i, j])
                    return (i, j);
        return null;
    }

    private static double[] Numbers((double X, double Y, double Z) place) => [place.X, place.Y, place.Z];

    private static double Dot(double[] a, double[] b) => (a[0] * b[0]) + (a[1] * b[1]) + (a[2] * b[2]);

    private static double[] Cross(double[] a, double[] b) => [(a[1] * b[2]) - (a[2] * b[1]), (a[2] * b[0]) - (a[0] * b[2]), (a[0] * b[1]) - (a[1] * b[0])];

    private static double Length(double[] a) => Math.Sqrt(Dot(a, a));

    private static double[] Times(double[] a, double times) => [a[0] * times, a[1] * times, a[2] * times];

    private static double[] Unit(double[] a) => Times(a, 1 / Length(a));

    private static double[] Add(double[] a, double[] b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];

    private static double[] Subtract(double[] a, double[] b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
}
