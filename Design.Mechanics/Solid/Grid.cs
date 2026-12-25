namespace Design.Mechanics.Solid;

// A small piece of the surface of a part: its brick, its place, the direction out of the material, of length 1, and its area. EndsOnLines: the place that it
// comes from covers each face of a brick fully or not at all, so a finer grid has the same place. False when nobody looked.
public readonly record struct SurfacePoint(int Brick, Vector3D PlaceMm, Vector3D Outward, double AreaMm2, bool EndsOnLines = false);

// A solid part as bricks between straight lines in its own frame (docs/design/sheets/resistance.md, section B3). A brick is full or empty. Each
// brick has 27 nodes: its corners, the middles of its edges and faces, and its centre. Two bricks that touch share their nodes.
public sealed class Grid
{
    // Outside these lengths, the squares and the products of the solver can leave the range of the numbers.
    private const double ThinnestBrickMm = 1e-6;
    private const double FarthestLineMm = 1e6;

    // A point on the face of a brick can be outside it by the rounding of its place, as a part of the brick.
    private const double Outside = 1e-9;

    // How far inside a face its corners are looked at, as a part of the half of the face.
    private const double Inside = 1e-6;

    private readonly double[][] lines;
    private readonly bool[] full;

    // Lengths in mm. The lines of each direction go up, by a millionth of a mm or more, and none is more than 1 km from 0. The part is full where isFull says so, for the numbers of a brick along x, y and z.
    public Grid(double[] x, double[] y, double[] z, Func<int, int, int, bool>? isFull = null)
    {
        lines = [[.. x], [.. y], [.. z]];
        foreach (var direction in lines)
            if (direction.Length < 2 || !direction.All(line => Math.Abs(line) <= FarthestLineMm)
                || direction.Zip(direction.Skip(1)).Any(pair => !(pair.Second - pair.First >= ThinnestBrickMm)))
                throw new ArgumentException("The lines of a grid are two or more, they go up, and they are less than 1 km from 0.");
        full = new bool[checked(Bricks(0) * Bricks(1) * Bricks(2))];
        for (var brick = 0; brick < full.Length; brick++)
        {
            var (i, j, k) = PlaceOfBrick(brick);
            full[brick] = isFull?.Invoke(i, j, k) ?? true;
        }
        if (!full.Contains(true))
            throw new ArgumentException("The grid has no full brick.", nameof(isFull));
    }

    // Each line and each middle between two lines has a node: 2 n + 1 nodes for n bricks. The number of a node goes up along x first, then y, then z.
    public int NodeCount => checked(Nodes(0) * Nodes(1) * Nodes(2));

    public int Nodes(int direction) => 2 * Bricks(direction) + 1;

    public int Node(int i, int j, int k) => i + Nodes(0) * (j + Nodes(1) * k);

    public Vector3D PlaceMm(int node)
    {
        var (i, j, k) = Along(node);
        return new(Coordinate(0, i), Coordinate(1, j), Coordinate(2, k));
    }

    // False for a node with only empty bricks around it. It has no movement.
    public bool HasMaterial(int node) => FullBricksAround(node).Any();

    internal int Bricks(int direction) => lines[direction].Length - 1;

    internal int BrickCount => full.Length;

    internal bool IsFull(int brick) => full[brick];

    internal int Brick(int i, int j, int k) => i + Bricks(0) * (j + Bricks(1) * k);

    internal (int I, int J, int K) PlaceOfBrick(int brick) => (brick % Bricks(0), brick / Bricks(0) % Bricks(1), brick / Bricks(0) / Bricks(1));

    internal Vector3D SizeMm(int brick)
    {
        var (i, j, k) = PlaceOfBrick(brick);
        return new(lines[0][i + 1] - lines[0][i], lines[1][j + 1] - lines[1][j], lines[2][k + 1] - lines[2][k]);
    }

    // The same part with each brick cut in two equal parts in each direction.
    public Grid Halved()
    {
        var halved = lines.Select(along => (double[])[.. along.Zip(along.Skip(1)).SelectMany(pair => new[] { pair.First, Middle(pair.First, pair.Second) }), along[^1]]).ToArray();
        return new(halved[0], halved[1], halved[2], (i, j, k) => full[Brick(i / 2, j / 2, k / 2)]);
    }

    // The brick of the grid before Halved() that holds this brick.
    internal int BrickBefore(int brick, Grid coarse) => PlaceOfBrick(brick) is var (i, j, k) ? coarse.Brick(i / 2, j / 2, k / 2) : -1;

    internal bool IsHalfOf(Grid coarse) => coarse.Halved() is var halved && lines.Zip(halved.lines).All(pair => pair.First.SequenceEqual(pair.Second)) && full.SequenceEqual(halved.full);

    // The 27 nodes of a brick, along x first, then y, then z. Their numbers go up.
    internal int[] NodesOf(int brick)
    {
        var (i, j, k) = PlaceOfBrick(brick);
        var nodes = new int[Element27.Nodes];
        for (var node = 0; node < nodes.Length; node++)
            nodes[node] = Node(2 * i + node % 3, 2 * j + node / 3 % 3, 2 * k + node / 9);
        return nodes;
    }

    // The points of each face of a full brick that no other full brick covers, where isThere says so for the middle of the face and its direction out of
    // the material. The other eight points of the face, a little inside it, say if the place ends between two lines. So the whole place must be in isThere: a
    // caller that removes points later hides an end from this look. A face has nine points with 1, 4 and 1 sixths each way, thus the sums of a load that
    // changes evenly over the face are exact.
    public SurfacePoint[] Surface(Func<Vector3D, Vector3D, bool> isThere)
    {
        var (points, endsOnLines) = (new List<SurfacePoint>(), true);
        foreach (var brick in Enumerable.Range(0, BrickCount).Where(IsFull))
            for (var face = 0; face < 6; face++)
            {
                var (direction, side) = (face / 2, face % 2);
                int[] next = [.. Along(PlaceOfBrick(brick))];
                next[direction] += 2 * side - 1;
                var isCovered = next[direction] >= 0 && next[direction] < Bricks(direction) && IsFull(Brick(next[0], next[1], next[2]));
                double[] axis = [0, 0, 0];
                axis[direction] = 2 * side - 1;
                var outward = new Vector3D(axis[0], axis[1], axis[2]);
                var nodes = NodesOf(brick).Where((_, node) => Along((node % 3, node / 3 % 3, node / 9))[direction] == 2 * side).ToArray();
                if (isCovered)
                    continue;
                var middle = PlaceMm(nodes[4]);
                var isIn = isThere(middle, outward);
                endsOnLines = endsOnLines && nodes.All(node => isThere(PlaceMm(node) + (middle - PlaceMm(node)) * Inside, outward) == isIn);
                if (!isIn)
                    continue;
                var (first, last) = (PlaceMm(nodes[0]), PlaceMm(nodes[8]));
                double[] sizes = [last.X - first.X, last.Y - first.Y, last.Z - first.Z];
                var area = sizes[(direction + 1) % 3] * sizes[(direction + 2) % 3];
                for (var node = 0; node < nodes.Length; node++)
                    points.Add(new(brick, PlaceMm(nodes[node]), outward, area * (node % 2 == 1 ? 4 : node == 4 ? 16 : 1) / 36));
            }
        return [.. points.Select(point => point with { EndsOnLines = endsOnLines })];
    }

    // The part of the movement of each node of the brick in the movement of the point.
    internal double[] Parts(SurfacePoint point)
    {
        if (point.Brick < 0 || point.Brick >= BrickCount || !IsFull(point.Brick))
            throw new ArgumentException("The point is in no full brick.", nameof(point));
        var from = PlaceMm(NodesOf(point.Brick)[0]);
        var (at, size) = (point.PlaceMm - from, SizeMm(point.Brick));
        var place = new Vector3D(at.X / size.X, at.Y / size.Y, at.Z / size.Z);
        if (!(place.X >= -Outside && place.X <= 1 + Outside && place.Y >= -Outside && place.Y <= 1 + Outside && place.Z >= -Outside && place.Z <= 1 + Outside))
            throw new ArgumentException("The point is outside its brick.", nameof(point));
        return Element27.Parts(place);
    }

    // The full bricks that have this node: one to eight places.
    internal IEnumerable<int> FullBricksAround(int node)
    {
        var (i, j, k) = Along(node);
        for (var c = Math.Max(0, (k - 1) / 2); c <= Math.Min(k / 2, Bricks(2) - 1); c++)
            for (var b = Math.Max(0, (j - 1) / 2); b <= Math.Min(j / 2, Bricks(1) - 1); b++)
                for (var a = Math.Max(0, (i - 1) / 2); a <= Math.Min(i / 2, Bricks(0) - 1); a++)
                    if (full[Brick(a, b, c)])
                        yield return Brick(a, b, c);
    }

    // True when two full bricks share a node, and no row of full bricks around this node goes from one to the other through faces. The two bricks touch
    // at an edge or at a corner only. One node for the two would tie them together, and the part would look too stiff.
    internal bool TouchesAtAnEdgeOnly() => Enumerable.Range(0, NodeCount).Any(node =>
    {
        var around = FullBricksAround(node).ToHashSet();
        return around.Count > 1 && Reach(around).Count < around.Count;
    });

    // The full bricks in pieces. In one piece, a row of full bricks goes from each brick to each other one through faces.
    internal List<List<int>> Pieces()
    {
        var left = Enumerable.Range(0, BrickCount).Where(IsFull).ToHashSet();
        var pieces = new List<List<int>>();
        while (left.Count > 0)
        {
            pieces.Add(Reach(left));
            left.ExceptWith(pieces[^1]);
        }
        return pieces;
    }

    // The bricks of the set that a row through faces ties to its first one.
    private List<int> Reach(HashSet<int> bricks)
    {
        var reached = new List<int> { bricks.Min() };
        var seen = reached.ToHashSet();
        for (var next = 0; next < reached.Count; next++)
        {
            var (i, j, k) = PlaceOfBrick(reached[next]);
            foreach (var (a, b, c) in new[] { (i - 1, j, k), (i + 1, j, k), (i, j - 1, k), (i, j + 1, k), (i, j, k - 1), (i, j, k + 1) })
                if (a >= 0 && a < Bricks(0) && b >= 0 && b < Bricks(1) && c >= 0 && c < Bricks(2) && bricks.Contains(Brick(a, b, c)) && seen.Add(Brick(a, b, c)))
                    reached.Add(Brick(a, b, c));
        }
        return reached;
    }

    private static int[] Along((int I, int J, int K) place) => [place.I, place.J, place.K];

    private (int I, int J, int K) Along(int node) => (node % Nodes(0), node / Nodes(0) % Nodes(1), node / Nodes(0) / Nodes(1));

    private double Coordinate(int direction, int node)
    {
        var from = lines[direction][node / 2];
        return node % 2 == 0 ? from : Middle(from, lines[direction][node / 2 + 1]);
    }

    private static double Middle(double from, double to) => from + (to - from) / 2;
}
