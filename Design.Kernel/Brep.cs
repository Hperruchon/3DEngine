namespace Design.Kernel;

// One loop of a face: its vertices in order, counter-clockwise seen from the front of the face for the outer loop and
// clockwise for a hole.
public sealed record BrepLoop(IReadOnlyList<int> Vertices, bool Outer);

// One face: its plane, its tag (the provenance of ADR-0057 item 4), and its loops, the outer loop first.
public sealed record BrepFace(PlaneR Plane, FaceTag Tag, IReadOnlyList<BrepLoop> Loops);

// One edge between two vertices, the smaller index first, with the faces of its two coedges.
public sealed record BrepEdge(int From, int To, IReadOnlyList<int> Faces);

// ADR-0057 item 6: the topology of a solid of the kernel: the vertices, the edges and the faces with their loops, and
// the shells as sets of faces. Valid is true when each edge has one coedge in each direction, so the shells are closed.
public sealed class Brep
{
    public IReadOnlyList<Vector3R> Vertices { get; }

    public IReadOnlyList<BrepEdge> Edges { get; }

    public IReadOnlyList<BrepFace> Faces { get; }

    public IReadOnlyList<IReadOnlyList<int>> Shells { get; }

    public bool Valid { get; }

    // The count of the loops that are holes.
    public int Holes => Faces.Sum(face => face.Loops.Count(loop => !loop.Outer));

    private Brep(IReadOnlyList<Vector3R> vertices, IReadOnlyList<BrepEdge> edges, IReadOnlyList<BrepFace> faces, IReadOnlyList<IReadOnlyList<int>> shells, bool valid)
        => (Vertices, Edges, Faces, Shells, Valid) = (vertices, edges, faces, shells, valid);

    // Each polygon of the solid as a ring of vertices, where each edge has each vertex that lies on it: two polygons that touch then have the same edges.
    public static (List<Vector3R> Vertices, List<List<int>> Rings) Rings(KernelSolid solid, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(solid);

        // 1. Each vertex once, in the order of its first use. A dictionary finds a vertex; each order comes from a list.
        var vertices = new List<Vector3R>();
        var index = new Dictionary<Vector3R, int>();
        int Id(Vector3R p)
        {
            if (!index.TryGetValue(p, out var id))
            {
                id = vertices.Count;
                vertices.Add(p);
                index[p] = id;
            }
            return id;
        }

        var rings = solid.Polygons.Select(polygon => polygon.Vertices.Select(Id).ToList()).ToList();

        // ADR-0058 item 5: the rounded value of each vertex, for a filter before each exact test. Rounding to the nearest
        // keeps the order, so a vertex whose rounded value is outside the rounded box of an edge is outside its exact box.
        var rounded = vertices.Select(p => p.ToDoubles()).ToArray();
        // TASK-0446 (register entry R-0069): the vertices in the order of their rounded x, so the filter of step 2 reads only
        // the vertices in the x range of an edge. Until TASK-0446 it read each vertex for each edge.
        var byX = Enumerable.Range(0, vertices.Count).OrderBy(i => rounded[i].X).ToArray();
        var xs = byX.Select(i => rounded[i].X).ToArray();

        // 2. Each edge of each polygon gets each vertex that lies on it exactly, so the pieces of the partition meet at
        // their vertices and no T-junction stays.
        for (var r = 0; r < rings.Count; r++)
        {
            var ring = rings[r];
            var split = new List<int>();
            for (var i = 0; i < ring.Count; i++)
            {
                stop.ThrowIfCancellationRequested();
                var (a, b) = (ring[i], ring[(i + 1) % ring.Count]);
                split.Add(a);
                split.AddRange(Between(vertices, rounded, byX, xs, a, b));
            }
            rings[r] = split;
        }

        return (vertices, rings);
    }

    public static Brep Of(KernelSolid solid)
    {
        var (vertices, rings) = Rings(solid);

        // 3. The pieces of one plane and one tag are one face; a pair of opposite edges inside it cancels. TASK-0446: a
        // dictionary finds the group of a plane and a tag; the groups keep the order of their first polygon.
        var groups = new List<(PlaneR Plane, FaceTag Tag, List<int> Rings)>();
        var groupOf = new Dictionary<(PlaneR Plane, FaceTag Tag), int>();
        for (var r = 0; r < rings.Count; r++)
        {
            var polygon = solid.Polygons[r];
            if (!groupOf.TryGetValue((polygon.Plane, polygon.Tag), out var group))
            {
                groupOf[(polygon.Plane, polygon.Tag)] = groups.Count;
                groups.Add((polygon.Plane, polygon.Tag, [r]));
            }
            else
            {
                groups[group].Rings.Add(r);
            }
        }

        var faces = new List<(PlaneR Plane, FaceTag Tag, List<List<int>> Loops)>();
        foreach (var (plane, tag, members) in groups)
        {
            var directed = new List<(int From, int To)>();
            foreach (var r in members)
            {
                var ring = rings[r];
                for (var i = 0; i < ring.Count; i++)
                {
                    var edge = (ring[i], ring[(i + 1) % ring.Count]);
                    var opposite = directed.IndexOf((edge.Item2, edge.Item1));
                    if (opposite >= 0)
                        directed.RemoveAt(opposite);
                    else
                        directed.Add(edge);
                }
            }

            faces.Add((plane, tag, Loops(directed, vertices, plane.Normal)));
        }

        // 4. A vertex where each loop that holds it goes straight on is not a corner: it goes, so an edge that the
        // partition split is one edge again. ADR-0058 item 5: each pass removes each straight vertex that it finds. A
        // removal does not change whether a neighbour goes straight on, because the neighbour keeps its direction.
        var removed = true;
        while (removed)
        {
            removed = false;
            var straightVertices = new List<int>();
            var uses = new Dictionary<int, List<(int Face, int Loop, int At)>>();
            for (var f = 0; f < faces.Count; f++)
            {
                for (var l = 0; l < faces[f].Loops.Count; l++)
                {
                    var loop = faces[f].Loops[l];
                    for (var i = 0; i < loop.Count; i++)
                    {
                        if (!uses.TryGetValue(loop[i], out var list))
                            uses[loop[i]] = list = [];
                        list.Add((f, l, i));
                    }
                }
            }

            foreach (var vertex in Enumerable.Range(0, vertices.Count))
            {
                if (!uses.TryGetValue(vertex, out var list) || list.Count == 0)
                    continue;
                var straight = list.All(use =>
                {
                    var loop = faces[use.Face].Loops[use.Loop];
                    var (prev, next) = (loop[(use.At + loop.Count - 1) % loop.Count], loop[(use.At + 1) % loop.Count]);
                    return loop.Count > 3 && (vertices[vertex] - vertices[prev]).Cross(vertices[next] - vertices[vertex]).IsZero;
                });
                if (straight)
                    straightVertices.Add(vertex);
            }

            if (straightVertices.Count == 0)
                continue;
            var gone = straightVertices.ToHashSet();
            foreach (var face in faces)
            {
                foreach (var loop in face.Loops)
                    loop.RemoveAll(gone.Contains);
            }
            removed = true;
        }

        // 5. The edges, with the faces of their coedges, and the check that each edge has one coedge in each direction.
        // TASK-0446: a dictionary finds an edge by its two vertices; the edges keep the order of their first coedge.
        var edges = new List<(int From, int To, List<int> Faces, int Forward, int Backward)>();
        var edgeOf = new Dictionary<(int Low, int High), int>();
        for (var f = 0; f < faces.Count; f++)
        {
            foreach (var loop in faces[f].Loops)
            {
                for (var i = 0; i < loop.Count; i++)
                {
                    var (a, b) = (loop[i], loop[(i + 1) % loop.Count]);
                    var (low, high) = a < b ? (a, b) : (b, a);
                    if (!edgeOf.TryGetValue((low, high), out var e))
                    {
                        edges.Add((low, high, [], 0, 0));
                        e = edges.Count - 1;
                        edgeOf[(low, high)] = e;
                    }
                    var edge = edges[e];
                    edge.Faces.Add(f);
                    edges[e] = a < b ? edge with { Forward = edge.Forward + 1 } : edge with { Backward = edge.Backward + 1 };
                }
            }
        }

        var valid = edges.All(edge => edge.Forward == 1 && edge.Backward == 1);

        // The vertices that no loop holds after step 4 stay out of the index of the result.
        var used = faces.SelectMany(face => face.Loops.SelectMany(loop => loop)).Distinct().Order().ToList();
        var renumber = used.Select((old, i) => (old, i)).ToDictionary(pair => pair.old, pair => pair.i);

        // 6. A cut can split one face into regions that do not touch, with one plane and one tag. Each outer loop is a
        // face, with the holes that it contains, so each face of the result has one outer loop.
        var regions = new List<(int Group, BrepFace Face)>();
        for (var f = 0; f < faces.Count; f++)
        {
            var face = faces[f];
            var loops = face.Loops.Select(loop => (Loop: loop, Outer: Area(vertices, loop, face.Plane).Sign > 0)).ToList();
            var outers = loops.Where(loop => loop.Outer).Select(loop => loop.Loop).ToList();
            foreach (var outer in outers)
            {
                var holes = loops.Where(loop => !loop.Outer && Owner(vertices, outers, loop.Loop, face.Plane) == outer).Select(loop => loop.Loop);
                regions.Add((f, new BrepFace(face.Plane, face.Tag, [.. new[] { outer }.Concat(holes)
                    .Select((loop, i) => new BrepLoop([.. loop.Select(v => renumber[v])], i == 0))])));
            }
        }

        // The faces of an edge and of a shell are the faces after the split: the face whose loops hold the edge. TASK-0446:
        // the regions of each group, in their order, so a search reads the regions of one group only.
        var regionsOf = new List<int>[faces.Count];
        for (var f = 0; f < faces.Count; f++)
            regionsOf[f] = [];
        for (var i = 0; i < regions.Count; i++)
            regionsOf[regions[i].Group].Add(i);
        int FaceOf(int group, int from, int to)
        {
            foreach (var i in regionsOf[group])
            {
                foreach (var loop in regions[i].Face.Loops)
                {
                    for (var j = 0; j < loop.Vertices.Count; j++)
                    {
                        var (a, b) = (loop.Vertices[j], loop.Vertices[(j + 1) % loop.Vertices.Count]);
                        if ((a == from && b == to) || (a == to && b == from))
                            return i;
                    }
                }
            }
            throw new InvalidOperationException("An edge has no face.");
        }

        var finalEdges = edges.Select(edge => new BrepEdge(renumber[edge.From], renumber[edge.To],
            [.. edge.Faces.Distinct().SelectMany(group => new[] { FaceOf(group, renumber[edge.From], renumber[edge.To]) }).Distinct()])).ToList();

        // 7. The shells: the faces after the split that share edges, in the order of their first face. A cut can split a
        // body into two solids, and one face of the input can then lie on both, so the shells come after step 6.
        // TASK-0446: the edges of each face, in the order of the edges, so a step of the walk reads the edges of one face only.
        var edgesOf = new List<BrepEdge>[regions.Count];
        for (var f = 0; f < regions.Count; f++)
            edgesOf[f] = [];
        foreach (var edge in finalEdges)
        {
            foreach (var face in edge.Faces.Distinct())
                edgesOf[face].Add(edge);
        }

        var shellOf = new int[regions.Count];
        Array.Fill(shellOf, -1);
        var finalShells = new List<IReadOnlyList<int>>();
        for (var f = 0; f < regions.Count; f++)
        {
            if (shellOf[f] >= 0)
                continue;
            var shell = new List<int>();
            var stack = new Stack<int>([f]);
            shellOf[f] = finalShells.Count;
            while (stack.Count > 0)
            {
                var face = stack.Pop();
                shell.Add(face);
                foreach (var edge in edgesOf[face])
                {
                    foreach (var other in edge.Faces.Where(other => shellOf[other] < 0))
                    {
                        shellOf[other] = finalShells.Count;
                        stack.Push(other);
                    }
                }
            }
            shell.Sort();
            finalShells.Add(shell);
        }

        return new Brep([.. used.Select(i => vertices[i])], finalEdges, [.. regions.Select(item => item.Face)], finalShells, valid);
    }

    // ADR-0304 item 10 (TASK-0668): the B-Rep with one vertex for all vertices that are nearer to each other than the distance, for a file of doubles. The
    // cuts of a turned body leave such vertices, because their planes have a rounding. An edge or a face with no size left goes away. It gives
    // null when the result is not the same solid: an edge has not one coedge in each direction, the solid gets one hole
    // less or touches itself, a shell goes away, or two faces fold on each other, as the two sides of a plate with no thickness.
    public Brep? Joined(double distance)
    {
        var points = Vertices.Select(vertex => vertex.ToDoubles()).ToArray();
        var to = Enumerable.Range(0, points.Length).ToArray();
        int Root(int v) => to[v] == v ? v : Root(to[v]);
        var byX = Enumerable.Range(0, points.Length).OrderBy(v => points[v].X).ToArray();
        for (var i = 0; i < byX.Length; i++)
        {
            for (var j = i + 1; j < byX.Length && points[byX[j]].X - points[byX[i]].X <= distance; j++)
            {
                var (p, q, a, b) = (points[byX[i]], points[byX[j]], Root(byX[i]), Root(byX[j]));
                if (Math.Abs(p.Y - q.Y) <= distance && Math.Abs(p.Z - q.Z) <= distance)
                    to[Math.Max(a, b)] = Math.Min(a, b);
            }
        }

        if (Enumerable.Range(0, points.Length).All(v => to[v] == v))
            return this;
        var faces = new List<BrepFace>();
        var faceTo = new Dictionary<int, int>();
        for (var f = 0; f < Faces.Count; f++)
        {
            var loops = Faces[f].Loops.Select(loop => new BrepLoop(Without([.. loop.Vertices.Select(Root)]), loop.Outer)).ToList();
            if (loops.First(loop => loop.Outer).Vertices.Count == 0)
                continue;

            faceTo[f] = faces.Count;
            faces.Add(Faces[f] with { Loops = [.. loops.Where(loop => loop.Vertices.Count > 0)] });
        }

        var used = faces.SelectMany(face => face.Loops.SelectMany(loop => loop.Vertices)).Distinct().Order().ToList();
        var renumber = used.Select((old, i) => (old, i)).ToDictionary(pair => pair.old, pair => pair.i);
        faces = [.. faces.Select(face => face with { Loops = [.. face.Loops.Select(loop => loop with { Vertices = [.. loop.Vertices.Select(v => renumber[v])] })] })];
        var edges = new List<(int From, int To)>();
        var coedges = new Dictionary<(int, int), int>();
        for (var f = 0; f < faces.Count; f++)
        {
            foreach (var loop in faces[f].Loops)
            {
                for (var i = 0; i < loop.Vertices.Count; i++)
                {
                    var (a, b) = (loop.Vertices[i], loop.Vertices[(i + 1) % loop.Vertices.Count]);
                    if (!coedges.TryAdd((a, b), f))
                        return null;
                    if (!coedges.ContainsKey((b, a)))
                        edges.Add((Math.Min(a, b), Math.Max(a, b)));
                }
            }
        }

        var normals = faces.Select(face => Unit(face.Plane.Normal)).ToArray();
        foreach (var (a, b) in edges)
        {
            if (!coedges.TryGetValue((a, b), out var one) || !coedges.TryGetValue((b, a), out var other))
                return null;
            var (n, m) = (normals[one], normals[other]);
            if (Math.Abs(n.X + m.X) + Math.Abs(n.Y + m.Y) + Math.Abs(n.Z + m.Z) < 1e-6)
                return null;
        }

        // A blind hole or a pin with no size leaves a corner that no face uses.
        if (used.Count != Enumerable.Range(0, points.Length).Count(v => to[v] == v))
            return null;
        var shells = Shells.Select(shell => (IReadOnlyList<int>)[.. shell.Where(faceTo.ContainsKey).Select(f => faceTo[f])]).ToList();
        if (shells.Any(shell => shell.Count == 0) || Turns(Vertices.Count, Edges.Count, Faces) != Turns(used.Count, edges.Count, faces))
            return null;
        return new Brep([.. used.Select(v => Vertices[v])], [.. edges.Select(edge => new BrepEdge(edge.From, edge.To, [coedges[edge], coedges[(edge.To, edge.From)]]))], faces, shells, true);

        static int Turns(int vertices, int edges, IReadOnlyList<BrepFace> faces) => vertices - edges + faces.Sum(face => 2 - face.Loops.Count);

        static (double X, double Y, double Z) Unit(Vector3R normal)
        {
            var (x, y, z) = normal.ToDoubles();
            var length = Math.Sqrt((x * x) + (y * y) + (z * z));
            return (x / length, y / length, z / length);
        }

        // The loop with no edge of no length, and with no way that goes to a vertex and comes back at once.
        static List<int> Without(List<int> loop)
        {
            for (var i = 0; i < loop.Count;)
            {
                var (before, after) = ((i + loop.Count - 1) % loop.Count, (i + 1) % loop.Count);
                if (loop.Count < 3)
                    return [];
                if (loop[i] == loop[after] || loop[before] == loop[after])
                {
                    loop.RemoveAt(i);
                    i = 0;
                }
                else
                {
                    i++;
                }
            }

            return loop;
        }
    }

    // The outer loop of the list that contains the midpoint of an edge of the hole, by an exact count of the crossings of a ray in the
    // plane, or the first outer loop when the list has one.
    // Finding E138 of the codebase review of 2026-11-05 (b) (TASK-0192): the first outer loop that held the hole was its
    // owner, so a hole in an island of a face went to the region around the island. The owner is the outer loop of the
    // smallest area that holds the hole.
    private static List<int>? Owner(List<Vector3R> vertices, List<List<int>> outers, List<int> hole, PlaneR plane)
    {
        if (outers.Count == 1)
            return outers[0];
        var n = plane.Normal;
        // The axis of the largest component of the normal drops out, so the projection keeps the order of the plane.
        var (ax, ay, az) = (Abs(n.X), Abs(n.Y), Abs(n.Z));
        var drop = ax >= ay && ax >= az ? 0 : ay >= az ? 1 : 2;
        (Rational U, Rational V) P(Vector3R p) => drop switch { 0 => (p.Y, p.Z), 1 => (p.Z, p.X), _ => (p.X, p.Y) };
        // Finding E142 of the codebase review of 2026-11-06 (TASK-0197): a vertex of the hole can lie on the side of its
        // region, and the count then gave "outside" for each outer loop. The midpoint of an edge of the hole is on no
        // other loop, because the loops do not cross and step 2 splits an edge at each vertex on it.
        var (first, second) = (P(vertices[hole[0]]), P(vertices[hole[1]]));
        var half = new Rational(1, 2);
        (Rational U, Rational V) point = ((first.U + second.U) * half, (first.V + second.V) * half);
        List<int>? owner = null;
        foreach (var outer in outers)
        {
            var inside = false;
            for (var i = 0; i < outer.Count; i++)
            {
                var (a, b) = (P(vertices[outer[i]]), P(vertices[outer[(i + 1) % outer.Count]]));
                if ((a.V > point.V) == (b.V > point.V))
                    continue;
                var x = a.U + ((b.U - a.U) * (point.V - a.V) / (b.V - a.V));
                if (x > point.U)
                    inside = !inside;
            }
            if (inside && (owner is null || Area(vertices, outer, plane) < Area(vertices, owner, plane)))
                owner = outer;
        }

        return owner;
    }

    private static Rational Abs(Rational value) => value.Sign < 0 ? -value : value;

    // Row B6.2 (ADR-0606): the loops of the faces of the solid with this tag, as points: each outer loop and each hole.
    public static IReadOnlyList<IReadOnlyList<Vector3R>> Loops(KernelSolid solid, FaceTag tag)
    {
        ArgumentNullException.ThrowIfNull(solid);
        var brep = Of(new KernelSolid([.. solid.Polygons.Where(polygon => polygon.Tag == tag)]));
        return [.. brep.Faces.SelectMany(face => face.Loops).Select(loop => (IReadOnlyList<Vector3R>)[.. loop.Vertices.Select(vertex => brep.Vertices[vertex])])];
    }

    // The vertices strictly between a and b on the segment ab, in their order from a. Only a vertex whose rounded value
    // is inside the rounded box of ab gets the exact test. TASK-0446: byX holds the vertices in the order of their rounded x,
    // and xs their rounded x, so the search reads only the vertices from the first x that is not less than the box.
    private static IEnumerable<int> Between(List<Vector3R> vertices, (double X, double Y, double Z)[] rounded, int[] byX, double[] xs, int a, int b)
    {
        var (pa, pb) = (vertices[a], vertices[b]);
        var (ra, rb) = (rounded[a], rounded[b]);
        var (lx, hx) = (Math.Min(ra.X, rb.X), Math.Max(ra.X, rb.X));
        var (ly, hy) = (Math.Min(ra.Y, rb.Y), Math.Max(ra.Y, rb.Y));
        var (lz, hz) = (Math.Min(ra.Z, rb.Z), Math.Max(ra.Z, rb.Z));
        bool InBox(int i)
        {
            var r = rounded[i];
            return r.X >= lx && r.X <= hx && r.Y >= ly && r.Y <= hy && r.Z >= lz && r.Z <= hz;
        }

        var (low, high) = (0, xs.Length);
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (xs[middle] < lx)
                low = middle + 1;
            else
                high = middle;
        }

        var inRange = new List<int>();
        for (var k = low; k < xs.Length && xs[k] <= hx; k++)
            inRange.Add(byX[k]);

        var d = pb - pa;
        var length = d.Dot(d);
        return inRange
            .Where(i => i != a && i != b && InBox(i) && d.Cross(vertices[i] - pa).IsZero)
            .Select(i => (Index: i, T: d.Dot(vertices[i] - pa)))
            .Where(item => item.T.Sign > 0 && item.T < length)
            .OrderBy(item => item.T)
            .Select(item => item.Index);
    }

    // The closed loops of a set of directed edges: from the first edge that no loop holds, along an edge that leaves the
    // end of the last one.
    // Finding E137 of the codebase review of 2026-11-05 (b) (TASK-0192): a hole that touches the outer boundary at a vertex
    // gives that vertex two outgoing edges, and the first edge that left it joined the hole to the outer loop on one face
    // and not on the other. At such a vertex the walk takes the first edge counter-clockwise, about the normal of the
    // face, from the edge back to the vertex before, so the outer loop and the hole stay apart. A loop closes when that
    // rule gives its first edge again.
    private static List<List<int>> Loops(List<(int From, int To)> directed, List<Vector3R> vertices, Vector3R normal)
    {
        var loops = new List<List<int>>();
        var left = new List<(int From, int To)>(directed);
        while (left.Count > 0)
        {
            var start = left[0];
            left.RemoveAt(0);
            var loop = new List<int> { start.From };
            var (from, at) = start;
            while (true)
            {
                var candidates = left.Where(edge => edge.From == at).ToList();
                if (at == start.From)
                    candidates.Add(start);
                if (candidates.Count == 0)
                    throw new InvalidOperationException("The boundary of a face is not closed.");
                var next = candidates.Count == 1 ? candidates[0] : FirstCounterClockwise(vertices, normal, from, at, candidates);
                if (next == start)
                    break;
                loop.Add(at);
                left.Remove(next);
                (from, at) = next;
            }
            loops.AddRange(Split(loop));
        }

        return loops;
    }

    // Finding E144 of the codebase review of 2026-11-06 (TASK-0197): at a vertex where two regions of a face meet, the
    // rule of FirstCounterClockwise keeps a hole apart but joins the two regions into one loop that holds the vertex two
    // times. Such a loop is two loops at that vertex: the part between the two uses, and the rest.
    private static IEnumerable<List<int>> Split(List<int> loop)
    {
        for (var j = 1; j < loop.Count; j++)
        {
            var i = loop.IndexOf(loop[j], 0, j);
            if (i < 0)
                continue;
            var inner = loop.GetRange(i, j - i);
            var rest = loop.GetRange(0, i).Concat(loop.GetRange(j, loop.Count - j)).ToList();
            return Split(inner).Concat(Split(rest));
        }

        return [loop];
    }

    // The edge whose direction comes first counter-clockwise about the normal from the direction back to the vertex
    // before: an angle in (0, 180) degrees, then in [180, 360), then 0. Each test is exact.
    private static (int From, int To) FirstCounterClockwise(List<Vector3R> vertices, Vector3R normal, int from, int at, List<(int From, int To)> candidates)
    {
        var back = vertices[from] - vertices[at];
        int Half(Vector3R d)
        {
            var turn = back.Cross(d).Dot(normal).Sign;
            return turn > 0 ? 0 : turn < 0 || back.Dot(d).Sign < 0 ? 1 : 2;
        }

        var best = candidates[0];
        foreach (var edge in candidates.Skip(1))
        {
            var (d, e) = (vertices[edge.To] - vertices[at], vertices[best.To] - vertices[at]);
            var (hd, he) = (Half(d), Half(e));
            if (hd < he || (hd == he && e.Cross(d).Dot(normal).Sign < 0))
                best = edge;
        }

        return best;
    }

    // The area of a loop along the normal of its plane, times two: positive for a counter-clockwise loop.
    private static Rational Area(List<Vector3R> vertices, List<int> loop, PlaneR plane)
    {
        var n = new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero);
        for (var i = 0; i < loop.Count; i++)
            n += vertices[loop[i]].Cross(vertices[loop[(i + 1) % loop.Count]]);
        return n.Dot(plane.Normal);
    }
}
