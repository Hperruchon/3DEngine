namespace Design.Mechanics.Solid;

// A solid part as bricks between straight lines in its own frame (docs/design/sheets/resistance.md, section B3). A brick is full or empty. Each
// brick has 27 nodes: its corners, the middles of its edges and faces, and its centre. Two bricks that touch share their nodes.
public sealed class Grid
{
    // Outside these lengths, the squares and the products of the solver can leave the range of the numbers.
    private const double ThinnestBrickMm = 1e-6;
    private const double FarthestLineMm = 1e6;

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

    // The 27 nodes of a brick, along x first, then y, then z. Their numbers go up.
    internal int[] NodesOf(int brick)
    {
        var (i, j, k) = PlaceOfBrick(brick);
        var nodes = new int[Element27.Nodes];
        for (var node = 0; node < nodes.Length; node++)
            nodes[node] = Node(2 * i + node % 3, 2 * j + node / 3 % 3, 2 * k + node / 9);
        return nodes;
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

    private (int I, int J, int K) Along(int node) => (node % Nodes(0), node / Nodes(0) % Nodes(1), node / Nodes(0) / Nodes(1));

    private double Coordinate(int direction, int node)
    {
        var from = lines[direction][node / 2];
        return node % 2 == 0 ? from : from + (lines[direction][node / 2 + 1] - from) / 2;
    }
}
