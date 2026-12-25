using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Design.Tests.Mechanics.Solids;

// A part of the tests of the solid: its lines, its full bricks, its material, its supports and its loads. Dense() is the second way to its movements. It
// shares only the numbers of the nodes with the solver: the integrals of each brick are sums over 27 points of Gauss, and the equations are solved
// all together, by the largest pivot.
internal sealed class BrickPart
{
    private static readonly double[] GaussPlaces = [-Math.Sqrt(0.6), 0, Math.Sqrt(0.6)];
    private static readonly double[] GaussWeights = [5.0 / 9, 8.0 / 9, 5.0 / 9];
    private static readonly double[] FaceWeights = [1.0 / 6, 4.0 / 6, 1.0 / 6];

    private readonly double[][] lines;
    private readonly Func<int, int, int, bool> isFull;
    private readonly double stiffness;
    private readonly double contraction;

    public Grid Grid { get; }

    // At 3 x node + direction, the stiffness of the spring that holds it, or 0.
    public double[] Held { get; }

    public List<Spring> Springs { get; } = [];

    public double[] Loads { get; private set; }

    public BrickPart(double[] x, double[] y, double[] z, double stiffness, double contraction, Func<int, int, int, bool>? isFull = null)
    {
        (lines, this.stiffness, this.contraction, this.isFull) = ([x, y, z], stiffness, contraction, isFull ?? ((_, _, _) => true));
        Grid = new(x, y, z, isFull);
        (Held, Loads) = (new double[3 * Grid.NodeCount], new double[3 * Grid.NodeCount]);
    }

    public static double[] Lines(double length, int bricks) => [.. Enumerable.Range(0, bricks + 1).Select(line => length * line / bricks)];

    public IEnumerable<int> NodesWhere(Func<Vector3D, bool> isThere) => Enumerable.Range(0, Grid.NodeCount).Where(node => isThere(Grid.PlaceMm(node)));

    // A spring at each node, 10000 times as stiff as a cube of the smallest side of the bricks.
    public BrickPart Hold(Func<Vector3D, bool> isThere, params int[] directions)
    {
        foreach (var node in NodesWhere(isThere).Where(Grid.HasMaterial))
            foreach (var direction in directions.Length == 0 ? [0, 1, 2] : directions)
                Hold(node, direction);
        return this;
    }

    public void Hold(int node, int direction)
    {
        if (Held[3 * node + direction] > 0)
            return;
        var smallest = lines.Min(along => along.Zip(along.Skip(1)).Min(pair => pair.Second - pair.First));
        Held[3 * node + direction] = 10000 * stiffness * smallest;
        var directions = new Vector3D[] { new(1, 0, 0), new(0, 1, 0), new(0, 0, 1) };
        Springs.Add(new(new(BrickOf(node), Grid.PlaceMm(node), directions[direction], 1), directions[direction], Held[3 * node + direction]));
    }

    // A full brick that has the node.
    private int BrickOf(int node)
    {
        var place = Grid.PlaceMm(node);
        double[] along = [place.X, place.Y, place.Z];
        int[] bricks = [.. lines.Select(line => line.Length - 1)];
        return Enumerable.Range(0, bricks[0] * bricks[1] * bricks[2]).First(brick =>
        {
            int[] its = [brick % bricks[0], brick / bricks[0] % bricks[1], brick / bricks[0] / bricks[1]];
            return isFull(its[0], its[1], its[2]) && Enumerable.Range(0, 3).All(axis => along[axis] >= lines[axis][its[axis]] && along[axis] <= lines[axis][its[axis] + 1]);
        });
    }

    // An even pressure in N/mm2, in any direction, on the last or the first face along x, y or z. A flat face of 9 nodes takes 1, 4 and 1 sixths each way.
    public BrickPart Press(int direction, bool last, Vector3D pressure)
    {
        var (one, other) = ((direction + 1) % 3, (direction + 2) % 3);
        var brick = new int[3];
        brick[direction] = last ? lines[direction].Length - 2 : 0;
        for (brick[one] = 0; brick[one] < lines[one].Length - 1; brick[one]++)
            for (brick[other] = 0; brick[other] < lines[other].Length - 1; brick[other]++)
                for (var node = 0; node < 9 && isFull(brick[0], brick[1], brick[2]); node++)
                {
                    var place = new int[3];
                    place[direction] = last ? 2 * brick[direction] + 2 : 0;
                    (place[one], place[other]) = (2 * brick[one] + node % 3, 2 * brick[other] + node / 3);
                    var part = pressure * (Size(one, brick[one]) * Size(other, brick[other]) * FaceWeights[node % 3] * FaceWeights[node / 3]);
                    var at = 3 * Grid.Node(place[0], place[1], place[2]);
                    (Loads[at], Loads[at + 1], Loads[at + 2]) = (Loads[at] + part.X, Loads[at + 1] + part.Y, Loads[at + 2] + part.Z);
                }
        return this;
    }

    public BrickPart Unload()
    {
        Loads = new double[Loads.Length];
        return this;
    }

    public HeldSolid? Solid(out SolidFault? fault, int threads = 1) => HeldSolid.Of(Grid, Springs, stiffness, contraction, threads, out fault);

    public SolidMovement Move(int threads = 1)
    {
        var solid = Solid(out var fault, threads);
        Assert.Null(fault);
        var movement = solid!.Move(Loads, out fault);
        Assert.Null(fault);
        return movement!;
    }

    // The mean over the area of the last face along x, with the weights of its nodes.
    public double MeanAtTheEnd(double[] movements, int direction)
    {
        var (sum, area) = (0.0, 0.0);
        for (var k = 0; k < lines[2].Length - 1; k++)
            for (var j = 0; j < lines[1].Length - 1; j++)
                for (var node = 0; node < 9; node++)
                {
                    var part = Size(1, j) * Size(2, k) * FaceWeights[node % 3] * FaceWeights[node / 3];
                    sum += part * movements[3 * Grid.Node(Grid.Nodes(0) - 1, 2 * j + node % 3, 2 * k + node / 3) + direction];
                    area += part;
                }
        return sum / area;
    }

    public double[] Dense()
    {
        var size = Held.Length;
        var matrix = new double[size, size + 1];
        for (var k = 0; k < lines[2].Length - 1; k++)
            for (var j = 0; j < lines[1].Length - 1; j++)
                for (var i = 0; i < lines[0].Length - 1; i++)
                    if (isFull(i, j, k))
                        AddBrick(matrix, i, j, k);
        for (var row = 0; row < size; row++)
        {
            matrix[row, size] = Loads[row];
            // An empty place moves by 0.
            matrix[row, row] += matrix[row, row] == 0 ? 1 : Held[row];
        }

        for (var step = 0; step < size; step++)
        {
            var best = Enumerable.Range(step, size - step).MaxBy(row => Math.Abs(matrix[row, step]));
            for (var column = step; column <= size; column++)
                (matrix[step, column], matrix[best, column]) = (matrix[best, column], matrix[step, column]);
            for (var row = step + 1; row < size; row++)
            {
                var factor = matrix[row, step] / matrix[step, step];
                for (var column = step; factor != 0 && column <= size; column++)
                    matrix[row, column] -= factor * matrix[step, column];
            }
        }
        var answer = new double[size];
        for (var row = size - 1; row >= 0; row--)
        {
            answer[row] = matrix[row, size];
            for (var column = row + 1; column < size; column++)
                answer[row] -= matrix[row, column] * answer[column];
            answer[row] /= matrix[row, row];
        }
        return answer;
    }

    // Stress from strain, then the work of the stress of one node on the strain of the other, at each point of Gauss.
    private void AddBrick(double[,] matrix, int i, int j, int k)
    {
        double[] size = [Size(0, i), Size(1, j), Size(2, k)];
        var shear = stiffness / (2 * (1 + contraction));
        var side = stiffness * contraction / ((1 + contraction) * (1 - 2 * contraction));
        for (var point = 0; point < 27; point++)
        {
            int[] at = [point % 3, point / 3 % 3, point / 9];
            var weight = size[0] * size[1] * size[2] / 8 * GaussWeights[at[0]] * GaussWeights[at[1]] * GaussWeights[at[2]];
            var slopes = new double[27][];
            for (var node = 0; node < 27; node++)
            {
                int[] its = [node % 3, node / 3 % 3, node / 9];
                slopes[node] = [.. Enumerable.Range(0, 3).Select(along => Enumerable.Range(0, 3)
                    .Aggregate(1.0, (product, axis) => product * (axis == along ? Slope(its[axis], GaussPlaces[at[axis]]) * 2 / size[axis] : Value(its[axis], GaussPlaces[at[axis]]))))];
            }
            for (var b = 0; b < 27; b++)
                for (var direction = 0; direction < 3; direction++)
                {
                    var stress = new double[3, 3];
                    for (var axis = 0; axis < 3; axis++)
                    {
                        stress[axis, axis] += side * slopes[b][direction];
                        stress[axis, direction] += shear * slopes[b][axis];
                        stress[direction, axis] += shear * slopes[b][axis];
                    }
                    for (var a = 0; a < 27; a++)
                        for (var row = 0; row < 3; row++)
                            matrix[3 * NodeOf(a) + row, 3 * NodeOf(b) + direction] += weight * (stress[row, 0] * slopes[a][0] + stress[row, 1] * slopes[a][1] + stress[row, 2] * slopes[a][2]);
                }
        }

        int NodeOf(int node) => Grid.Node(2 * i + node % 3, 2 * j + node / 3 % 3, 2 * k + node / 9);
    }

    private double Size(int direction, int brick) => lines[direction][brick + 1] - lines[direction][brick];

    // The three curves of the second order, with the nodes at -1, 0 and 1.
    private static double Value(int curve, double at) => curve switch { 0 => at * (at - 1) / 2, 1 => 1 - at * at, _ => at * (at + 1) / 2 };

    private static double Slope(int curve, double at) => curve switch { 0 => at - 0.5, 1 => -2 * at, _ => at + 0.5 };
}
