namespace Design.Mechanics.Solid;

// Why a part has no number.
public enum SolidFault
{
    // The part, or a piece of it, can move with no effort. The person must say where the part is held.
    NotHeld,

    // Two bricks touch at an edge or at a corner only. One node for the two would make the part too stiff. Row S8.4 gives each one its own node.
    TouchesAtAnEdgeOnly,

    // The part is held, but the rounding of the numbers is too large beside the answer. A very thin part does this.
    NotAccurate,
}

// MovementsMm: at 3 x node + direction, the movement of each node, not a number where the grid has no material. SupportsN: the force of the support on
// each held movement, and 0 on each other. BalanceError: what the supports and the loads
// leave, as a part of the loads, for the worst piece.
public sealed record SolidMovement(double[] MovementsMm, double[] SupportsN, double BalanceError);

// A solid part that is held at some nodes, ready for its loads (docs/design/sheets/resistance.md, sections B3 and B4). Small movements, one material that is
// the same in each direction. The factor is made one time, and each load is then a cheap solution. No number comes out when the part is not held.
public sealed class HeldSolid
{
    // The limits of section B4. FreeMovements() already found each piece that is not held, thus a number past a limit here is the rounding.
    private const double SmallestPivot = 1e-12;
    private const double LargestBalanceError = 1e-6;

    // The solver solves again for what its answer leaves of the load. The result shows the size of the error, as a part of the largest movement of the piece. On bars of
    // 10 to 1000 bricks with an exact answer, the true error was at most nine times this result.
    private const double LargestCorrection = 1e-6;

    private readonly Grid grid;
    private readonly bool[] held;
    private readonly double stiffnessMPa;
    private readonly double sideContraction;
    private readonly List<Front> fronts;

    // The nodes of each piece of the part. A large movement of one piece must not hide the rounding of another one, thus the limits judge each piece.
    private readonly int[][] pieces;

    private HeldSolid(Grid grid, bool[] held, double stiffnessMPa, double sideContraction)
    {
        (this.grid, this.held, this.stiffnessMPa, this.sideContraction) = (grid, held, stiffnessMPa, sideContraction);
        fronts = Front.Of(grid, held);
        pieces = NodesOfPieces(grid);
    }

    // held: at 3 x node + direction, true where the part cannot move. The answer has the same bits for each number of threads.
    public static HeldSolid? Of(Grid grid, bool[] held, double stiffnessMPa, double sideContraction, int threads, out SolidFault? fault)
    {
        if (held.Length != 3 * grid.NodeCount)
            throw new ArgumentException("The supports do not have the size of the grid.", nameof(held));
        if (!(stiffnessMPa > 0 && double.IsFinite(stiffnessMPa)))
            throw new ArgumentOutOfRangeException(nameof(stiffnessMPa), "The stiffness of a material is above 0.");
        if (!(sideContraction >= 0 && sideContraction < 0.5))
            throw new ArgumentOutOfRangeException(nameof(sideContraction), "The side contraction is from 0 to less than 0.5.");
        ArgumentOutOfRangeException.ThrowIfLessThan(threads, 1);

        fault = grid.TouchesAtAnEdgeOnly() ? SolidFault.TouchesAtAnEdgeOnly : FreeMovements(grid, held) > 0 ? SolidFault.NotHeld : null;
        if (fault is not null)
            return null;
        var solid = new HeldSolid(grid, [.. held], stiffnessMPa, sideContraction);
        Front.Remove(solid.fronts, threads, solid.StiffnessOf);

        if (solid.PivotRatio > SmallestPivot)
            return solid;
        fault = SolidFault.NotAccurate;
        return null;
    }

    private double PivotRatio => fronts.Min(front => front.SmallestPivot) / fronts.Max(front => front.LargestPivot);

    private (int[] Movements, double[] Matrix) StiffnessOf(int brick)
    {
        var matrix = new double[Element27.Movements * Element27.Movements];
        Element27.Stiffness(grid.SizeMm(brick), stiffnessMPa, sideContraction, matrix);
        return ([.. grid.NodesOf(brick).SelectMany(node => new[] { 3 * node, 3 * node + 1, 3 * node + 2 })], matrix);
    }

    // Of the six movements of a stiff body, three moves and three turns, the count of those that the supports do not stop. Two pieces of the part that
    // share no face move each on its own: the answer is the count of the piece that is the most free.
    public static int FreeMovements(Grid grid, bool[] held) => NodesOfPieces(grid).Max(nodes => FreeMovements(grid, held, nodes));

    private static int[][] NodesOfPieces(Grid grid) => [.. grid.Pieces().Select(piece => piece.SelectMany(grid.NodesOf).Distinct().Order().ToArray())];

    private static int FreeMovements(Grid grid, bool[] held, int[] nodes)
    {
        var (centre, half) = Extent(grid, nodes);
        // Each held movement stops one line of the six movements. The sum of the squares of the lines has the same free movements.
        var stops = new double[6, 6];
        foreach (var movement in nodes.SelectMany(node => new[] { 3 * node, 3 * node + 1, 3 * node + 2 }).Where(movement => held[movement]))
        {
            var arm = (grid.PlaceMm(movement / 3) - centre) * (1 / half);
            double[] line = (movement % 3) switch
            {
                0 => [1, 0, 0, 0, arm.Z, -arm.Y],
                1 => [0, 1, 0, -arm.Z, 0, arm.X],
                _ => [0, 0, 1, arm.Y, -arm.X, 0],
            };
            for (var row = 0; row < 6; row++)
                for (var column = 0; column < 6; column++)
                    stops[row, column] += line[row] * line[column];
        }
        return 6 - Rank(stops);
    }

    // The largest number that is left on the diagonal goes first. A number below 1e-12 of the first one is a rounding, or supports on less than a
    // millionth of the part.
    private static int Rank(double[,] matrix)
    {
        var first = 0.0;
        var open = Enumerable.Range(0, matrix.GetLength(0)).ToList();
        while (open.Count > 0)
        {
            var pivot = open.MaxBy(row => matrix[row, row]);
            var number = matrix[pivot, pivot];
            first = Math.Max(first, number);
            if (!(number > 1e-12 * first))
                break;
            open.Remove(pivot);
            foreach (var row in open)
                foreach (var column in open)
                    matrix[row, column] -= matrix[row, pivot] * matrix[pivot, column] / number;
        }
        return matrix.GetLength(0) - open.Count;
    }

    // loadsN: at 3 x node + direction, the force on each node. The force on a held movement goes to its support.
    public SolidMovement? Move(double[] loadsN, out SolidFault? fault)
    {
        if (loadsN.Length != held.Length)
            throw new ArgumentException("The loads do not have the size of the grid.", nameof(loadsN));
        for (var movement = 0; movement < loadsN.Length; movement++)
            if (!double.IsFinite(loadsN[movement]) || loadsN[movement] != 0 && !grid.HasMaterial(movement / 3))
                throw new ArgumentException("A load is not a number, or it is where the grid has no material.", nameof(loadsN));

        var movements = Solve(loadsN);
        var left = Left(loadsN, movements);
        var supports = new double[held.Length];
        for (var movement = 0; movement < held.Length; movement++)
            if (held[movement])
                (supports[movement], left[movement]) = (-left[movement], 0);
        var correction = Solve(left);
        var balance = Largest([.. pieces.Select(nodes => BalanceError(loadsN, supports, nodes))]);
        var isExact = pieces.All(nodes => Largest(Of(correction, nodes)) <= LargestCorrection * Largest(Of(movements, nodes)));
        fault = balance <= LargestBalanceError && isExact ? null : SolidFault.NotAccurate;
        if (fault is not null)
            return null;
        for (var node = 0; node < grid.NodeCount; node++)
            if (!grid.HasMaterial(node))
                movements.AsSpan(3 * node, 3).Fill(double.NaN);
        return new(movements, supports, balance);
    }

    private double[] Solve(double[] loads)
    {
        var answer = new double[loads.Length];
        for (var movement = 0; movement < loads.Length; movement++)
            answer[movement] = held[movement] ? 0 : loads[movement];
        foreach (var front in fronts)
            front.Forward(answer);
        foreach (var front in Enumerable.Reverse(fronts))
            front.Backward(answer);
        return answer;
    }

    // The loads less the forces of the bricks, one brick after the other. On a held movement, this is what the support must take.
    private double[] Left(double[] loads, double[] movements)
    {
        double[] left = [.. loads];
        for (var brick = 0; brick < grid.BrickCount; brick++)
        {
            if (!grid.IsFull(brick))
                continue;
            var (its, matrix) = StiffnessOf(brick);
            for (var row = 0; row < its.Length; row++)
                for (var column = 0; column < its.Length; column++)
                    left[its[row]] -= matrix[row * its.Length + column] * movements[its[column]];
        }
        return left;
    }

    // The three sums of the forces on a piece, and the three sums of the moments about its middle. The largest one, as a part of the sum of the sizes of
    // the loads. A moment counts for the half of the longest diagonal.
    private double BalanceError(double[] loads, double[] supports, int[] nodes)
    {
        var (centre, half) = Extent(grid, nodes);
        var (forces, moments, all) = (new Vector3D(0, 0, 0), new Vector3D(0, 0, 0), 0.0);
        foreach (var node in nodes)
        {
            var load = new Vector3D(loads[3 * node], loads[3 * node + 1], loads[3 * node + 2]);
            var force = load + new Vector3D(supports[3 * node], supports[3 * node + 1], supports[3 * node + 2]);
            forces += force;
            moments += (grid.PlaceMm(node) - centre).Cross(force);
            all += load.Length();
        }
        return all == 0 ? 0 : Math.Max(Largest([forces.X, forces.Y, forces.Z]), Largest([moments.X, moments.Y, moments.Z]) / half) / all;
    }

    // The middle of the box around a piece, and the half of the longest diagonal of this box.
    private static (Vector3D Centre, double Half) Extent(Grid grid, int[] nodes)
    {
        var places = nodes.Select(grid.PlaceMm).ToList();
        var least = new Vector3D(places.Min(place => place.X), places.Min(place => place.Y), places.Min(place => place.Z));
        var most = new Vector3D(places.Max(place => place.X), places.Max(place => place.Y), places.Max(place => place.Z));
        return (least + (most - least) * 0.5, ((most - least) * 0.5).Length());
    }

    private static double[] Of(double[] numbers, int[] nodes) => [.. nodes.SelectMany(node => new[] { numbers[3 * node], numbers[3 * node + 1], numbers[3 * node + 2] })];

    // Not a number when one of the numbers is not a number.
    private static double Largest(double[] numbers) => numbers.Aggregate(0.0, (largest, number) => Math.Max(largest, Math.Abs(number)));
}
