using Design.Mechanics;

namespace Design.Core.FreeForm;

// One level of a cage: the Catmull-Clark step and the limit places (sheet forme-libre, section 3.1). Each new place is an old place plus a sum of
// differences, so a flat face stays flat bit for bit. The order of each sum is the order of the edges, then of the faces, so each platform gives
// the same bits.
internal sealed class CageNet
{
    private readonly int[] _edgeOfCorner;
    private readonly int[] _cornerCreases;
    private readonly List<Edge> _edges;

    // The corners of the face f are those from Starts[f] to Starts[f + 1]. The crease of a corner is the crease of the edge that starts there.
    public CageNet(Vector3D[] points, int[] starts, int[] corners, int[] cornerCreases)
    {
        (Points, Starts, Corners, _cornerCreases) = (points, starts, corners, cornerCreases);
        _edgeOfCorner = new int[corners.Length];
        _edges = new List<Edge>(corners.Length / 2);
        var known = new Dictionary<(int, int), int>(corners.Length / 2);
        for (var face = 0; face < Faces; face++)
            for (var i = starts[face]; i < starts[face + 1]; i++)
            {
                var (a, b) = (corners[i], corners[After(face, i)]);
                if (known.Remove((b, a), out var edge))
                    _edges[edge] = _edges[edge] with { Right = face };
                else
                {
                    known[(a, b)] = edge = _edges.Count;
                    _edges.Add(new(a, b, face, -1, cornerCreases[i]));
                }
                _edgeOfCorner[i] = edge;
            }
    }

    // The new points of a step are the points of the edges, then the points of the faces: the edge e has the index Points.Length + e.
    internal readonly record struct Edge(int A, int B, int Left, int Right, int Crease);

    public Vector3D[] Points { get; }

    public int[] Starts { get; }

    public int[] Corners { get; }

    public int Faces => Starts.Length - 1;

    public IReadOnlyList<Edge> Edges => _edges;

    public int LargestCrease => _edges.Max(edge => edge.Crease == Cage.Sharp ? 0 : edge.Crease);

    public int MostEdgesAtAPoint
    {
        get
        {
            var count = new int[Points.Length];
            foreach (var point in Corners)
                count[point]++;
            return count.Max();
        }
    }

    public CageNet Refine()
    {
        var (vertices, edges) = (Points.Length, _edges.Count);
        var places = new Vector3D[vertices + edges + Faces];
        for (var face = 0; face < Faces; face++)
        {
            var first = Points[Corners[Starts[face]]];
            var sum = default(Vector3D);
            for (var i = Starts[face] + 1; i < Starts[face + 1]; i++)
                sum += Points[Corners[i]] - first;
            places[vertices + edges + face] = first + Divided(sum, Starts[face + 1] - Starts[face]);
        }
        for (var e = 0; e < edges; e++)
        {
            var edge = _edges[e];
            var a = Points[edge.A];
            places[vertices + e] = edge.Crease > 0
                ? a + Divided(Points[edge.B] - a, 2)
                : a + Divided(Points[edge.B] - a + (places[vertices + edges + edge.Left] - a) + (places[vertices + edges + edge.Right] - a), 4);
        }
        var (count, creased, toEdges, toCreased) = AroundEachPoint();
        var toFaces = new Vector3D[vertices];
        for (var face = 0; face < Faces; face++)
            for (var i = Starts[face]; i < Starts[face + 1]; i++)
                toFaces[Corners[i]] += places[vertices + edges + face] - Points[Corners[i]];
        for (var v = 0; v < vertices; v++)
            places[v] = count[v] == 0 || creased[v] > 2 ? Points[v]
                : creased[v] == 2 ? Points[v] + Divided(toCreased[v], 8)
                : Points[v] + Divided(toEdges[v] + toFaces[v], (double)count[v] * count[v]);

        var (corners, creases) = (new int[4 * Corners.Length], new int[4 * Corners.Length]);
        for (var face = 0; face < Faces; face++)
            for (var i = Starts[face]; i < Starts[face + 1]; i++)
            {
                var before = i == Starts[face] ? Starts[face + 1] - 1 : i - 1;
                corners[4 * i] = Corners[i];
                corners[4 * i + 1] = vertices + _edgeOfCorner[i];
                corners[4 * i + 2] = vertices + edges + face;
                corners[4 * i + 3] = vertices + _edgeOfCorner[before];
                creases[4 * i] = Softer(_cornerCreases[i]);
                creases[4 * i + 3] = Softer(_cornerCreases[before]);
            }
        return new CageNet(places, [.. Enumerable.Range(0, Corners.Length + 1).Select(face => 4 * face)], corners, creases);
    }

    // The places of the points on the smooth surface. The net has faces of four corners only, and no crease from 1 to 4 is left.
    public Vector3D[] Limit()
    {
        if (LargestCrease > 0 || Corners.Length != 4 * Faces)
            throw new InvalidOperationException("The limit places need faces of four corners and creases that are used up.");
        var (count, creased, toEdges, toCreased) = AroundEachPoint();
        var toOpposite = new Vector3D[Points.Length];
        for (var i = 0; i < Corners.Length; i++)
            toOpposite[Corners[i]] += Points[Corners[i ^ 2]] - Points[Corners[i]];
        // The corner of each such point that comes before a given neighbour.
        var turn = Enumerable.Range(0, Corners.Length).Where(i => creased[Corners[i]] == 1).ToDictionary(i => (Corners[i], Corners[Beside(i, 1)]));
        var ends = turn.Values.Where(i => _cornerCreases[i] > 0).ToDictionary(i => Corners[i], i => AtTheEndOfACrease(i, count[Corners[i]], turn));
        return [.. Points.Select((point, v) => count[v] == 0 || creased[v] > 2 ? point
            : creased[v] == 2 ? point + Divided(toCreased[v], 6)
            : creased[v] == 1 ? ends[v]
            : point + Divided(toEdges[v] * 4 + toOpposite[v], (double)count[v] * (count[v] + 5)))];
    }

    // One sharp edge ends here, so the smooth limit mask is not correct (ADR-0872). The point and its ring follow the rules of Refine.
    // The ring is held as steps from the point, and it becomes at least a third smaller each time: after 100 times no bit is left.
    private Vector3D AtTheEndOfACrease(int corner, int count, Dictionary<(int, int), int> turn)
    {
        var point = Points[Corners[corner]];
        var (edges, faces, moved) = (new Vector3D[count], new Vector3D[count], default(Vector3D));
        for (var i = 0; i < count; i++)
        {
            (edges[i], faces[i]) = (Points[Corners[Beside(corner, 1)]] - point, Points[Corners[corner ^ 2]] - point);
            corner = turn[(Corners[corner], Corners[Beside(corner, 3)])];
        }
        for (var time = 0; time < 100; time++)
        {
            var sum = default(Vector3D);
            for (var i = 0; i < count; i++)
                sum += edges[i];
            for (var i = 0; i < count; i++)
                sum += faces[i] = Divided(edges[i] + edges[(i + 1) % count] + faces[i], 4);
            var step = Divided(sum, (double)count * count);
            moved += step;
            for (var i = 0; i < count; i++)
                edges[i] = (i == 0 ? Divided(edges[0], 2) : Divided(edges[i] + faces[i - 1] + faces[i], 4)) - step;
            for (var i = 0; i < count; i++)
                faces[i] -= step;
        }
        return point + moved;
    }

    private static int Beside(int corner, int steps) => (corner & ~3) | ((corner + steps) & 3);

    private (int[] Count, int[] Creased, Vector3D[] ToEdges, Vector3D[] ToCreased) AroundEachPoint()
    {
        var (count, creased) = (new int[Points.Length], new int[Points.Length]);
        var (toEdges, toCreased) = (new Vector3D[Points.Length], new Vector3D[Points.Length]);
        foreach (var edge in _edges)
            foreach (var (from, to) in ((int, int)[])[(edge.A, edge.B), (edge.B, edge.A)])
            {
                var step = Points[to] - Points[from];
                count[from]++;
                toEdges[from] += step;
                if (edge.Crease > 0)
                {
                    creased[from]++;
                    toCreased[from] += step;
                }
            }
        return (count, creased, toEdges, toCreased);
    }

    private int After(int face, int corner) => corner + 1 == Starts[face + 1] ? Starts[face] : corner + 1;

    private static int Softer(int crease) => crease is >= 1 and <= 4 ? crease - 1 : crease;

    private static Vector3D Divided(Vector3D sum, double by) => new(sum.X / by, sum.Y / by, sum.Z / by);
}
