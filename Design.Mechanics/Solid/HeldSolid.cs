namespace Design.Mechanics.Solid;

// Why a part has no number.
public enum SolidFault
{
    // Nothing holds the part. The person must say where it is held.
    NotHeld,

    // The supports stop some movements only, or one piece of the part has no support.
    CanStillMove,

    // A wall fills its bricks so little that they have no fuller brick beside them. Smaller bricks can give an answer.
    TooThinForTheGrid,

    // A support or a load on one point, or along one line. The movement and the stress there have no limit when the bricks get smaller.
    OnOnePoint,

    // The support "axis" is not on a round face.
    NotRound,

    // The surface of the part goes through itself, or two pieces of it are on each other or touch. Nobody knows where the material is.
    CrossesItself,

    // A face of the part is so near to a line of the grid that its area is not sure. Other lines can give an answer.
    TooNearALine,

    // The corners of the part are too rounded for flat faces, and the cuts then lose a piece of a face, or faces cross. A part with more digits can have an answer.
    TooRough,

    // One brick has so many small faces that the cuts stop. Smaller bricks can give an answer.
    TooManyFaces,

    // The supports that only push do not find a place where the part stays: it lifts, it falls over or it slides.
    LiftsOff,

    // The search of the places that push did not end.
    NotEnded,

    // The stress at the edge of a support goes up with no limit when the bricks get smaller.
    BesideASupport,

    // The part is held, but the rounding of the numbers is too large beside the answer. A very thin part does this.
    NotAccurate,

    // The three grids of a study are not one part that is cut in two each time (row S8.3), or a support or a load is not on the lines of the first grid.
    GridsDoNotMatch,

    // From one grid to the next, the movement does not come closer to one value in the way of a known order, or it still changes too much.
    NotOrderly,

    // The part lifts from a piece of a support that only pushes. The place that is left changes with the bricks, so three grids do not give the error.
    LetsGoInPart,

    // A calculation of this part needs more memory than the machine gives.
    TooLarge,

    // The stress has no limit value here: two faces make a sharp inside corner.
    SharpCorner,

    // The three grids give stresses that are too far apart at this place, or the stress still grows, or the bricks are too large for a round form. The error says nothing.
    StressNotAccurate,

    // Nothing holds the part in the calculation, so nobody knows how its ends are held while it goes out to the side.
    EndsNotKnown,
}

// A support at one point of the part, as a spring along one direction of length 1. A spring of stiffness 0 holds nothing.
public readonly record struct Spring(SurfacePoint Point, Vector3D Direction, double StiffnessNPerMm);

// MovementsMm: at 3 x node + direction, the movement of each node, not a number where the grid has no material. SpringsN: the force of each spring on
// the part, along its direction. BalanceError: what the springs and the loads leave, as a part of the loads, for the worst piece.
public sealed record SolidMovement(double[] MovementsMm, double[] SpringsN, double BalanceError);

// A solid part that springs hold, ready for its loads (docs/design/sheets/resistance.md, sections B3 and B4). Small movements, one material that is
// the same in each direction or that has layers. The factor is made one time, and each load is then a cheap solution. No number comes out when the part is not held.
public sealed class HeldSolid
{
    // The limits of section B4. FreeMovements() already found each piece that is not held, thus a number past a limit here is the rounding.
    private const double SmallestPivot = 1e-12;
    private const double LargestBalanceError = 1e-6;

    // The solver solves again for what its answer leaves of the load. The result shows the size of the error, as a part of the largest movement of the piece. On bars of
    // 10 to 1000 bricks with an exact answer, the true error was at most nine times this result.
    private const double LargestCorrection = 1e-6;

    private readonly Grid grid;
    private readonly Spring[] springs;

    // The parts of the 81 movements of its copy of a brick in the movement of each spring, along the direction of the spring.
    private readonly double[][] partsOfSprings;
    private readonly ILookup<int, int> springsOfCopy;
    private readonly double stiffnessMPa;
    private readonly double sideContraction;
    private readonly double[]? layered;

    // At 27 x node + node: what goes to the stiffness of a copy of a brick, the same in each direction. Null for a part at rest.
    private readonly Func<int, double[]>? more;
    private readonly List<Front> fronts;
    private readonly Dictionary<int, (int Root, double[] Parts)> followers;

    // The nodes of each piece of the part. A large movement of one piece must not hide the rounding of another one, thus the limits judge each piece.
    private readonly int[][] pieces;

    private HeldSolid(Grid grid, Spring[] springs, double[][] partsOfSprings, double stiffnessMPa, double sideContraction, double[]? layered, Func<int, double[]>? more = null)
    {
        (this.grid, this.springs, this.partsOfSprings, this.stiffnessMPa, this.sideContraction) = (grid, springs, partsOfSprings, stiffnessMPa, sideContraction);
        (this.layered, this.more) = (layered, more);
        springsOfCopy = Enumerable.Range(0, springs.Length).ToLookup(spring => springs[spring].Point.Brick);
        followers = grid.Followers.ToDictionary(follower => follower.Node, follower => (follower.Root, follower.Parts));
        fronts = Front.Of(grid);
        pieces = NodesOfPieces(grid);
    }

    // The answer has the same bits for each number of threads. layers takes the place of the two numbers of the material.
    public static HeldSolid? Of(Grid grid, IReadOnlyList<Spring> springs, double stiffnessMPa, double sideContraction, int threads, out SolidFault? fault, LayeredMaterial? layers = null)
    {
        if (!springs.All(spring => spring.StiffnessNPerMm >= 0 && double.IsFinite(spring.StiffnessNPerMm) && Math.Abs(spring.Direction.Length() - 1) < 1e-9))
            throw new ArgumentException("A spring has a stiffness of 0 or more and a direction of length 1.", nameof(springs));
        if (!(stiffnessMPa > 0 && double.IsFinite(stiffnessMPa)))
            throw new ArgumentOutOfRangeException(nameof(stiffnessMPa), "The stiffness of a material is above 0.");
        if (!(sideContraction >= 0 && sideContraction < 0.5))
            throw new ArgumentOutOfRangeException(nameof(sideContraction), "The side contraction is from 0 to less than 0.5.");
        ArgumentOutOfRangeException.ThrowIfLessThan(threads, 1);
        double[][] parts = [.. springs.Select(spring => PartsOf(grid, spring))];

        fault = grid.Fault ?? (FreeMovements(grid, springs) == 0 ? null
            : springs.Any(spring => spring.StiffnessNPerMm > 0) ? SolidFault.CanStillMove : SolidFault.NotHeld);
        if (fault is not null)
            return null;
        var solid = new HeldSolid(grid, [.. springs], parts, stiffnessMPa, sideContraction, layers?.Stiffness());
        Front.Remove(solid.fronts, threads, solid.StiffnessOf, grid.Stop);

        if (solid.PivotRatio > SmallestPivot)
            return solid;
        fault = SolidFault.NotAccurate;
        return null;
    }

    // Gives the memory of the factor to the next calculation. No load has an answer after it.
    public void Free() => fronts.ForEach(front => front.Free());

    // True when the part comes back from each small push, with more added to its stiffness. The part itself is held.
    internal static bool Holds(Grid grid, Spring[] springs, double stiffnessMPa, double sideContraction, int threads, LayeredMaterial? layers, Func<int, double[]> more)
    {
        double[][] parts = [.. springs.Select(spring => PartsOf(grid, spring))];
        var solid = new HeldSolid(grid, springs, parts, stiffnessMPa, sideContraction, layers?.Stiffness(), more);
        Front.Remove(solid.fronts, threads, solid.StiffnessOf, default);
        return solid.fronts.TrueForAll(front => front.SmallestPivot > 0);
    }

    private static double[] PartsOf(Grid grid, Spring spring) => [.. grid.Parts(spring.Point).SelectMany(part => new[] { part * spring.Direction.X, part * spring.Direction.Y, part * spring.Direction.Z })];

    private double PivotRatio => fronts.Min(front => front.SmallestPivot) / fronts.Max(front => front.LargestPivot);

    private double[] StiffnessOfNodes(int copy)
    {
        var matrix = new double[Element27.Movements * Element27.Movements];
        Element27.Stiffness(grid.SizeMm(copy), grid.WeightsOf(copy), stiffnessMPa, sideContraction, matrix, layered);
        foreach (var spring in springsOfCopy[copy])
            for (var row = 0; row < Element27.Movements; row++)
                for (var column = 0; column < Element27.Movements && partsOfSprings[spring][row] != 0; column++)
                    matrix[row * Element27.Movements + column] += springs[spring].StiffnessNPerMm * (partsOfSprings[spring][row] * partsOfSprings[spring][column]);
        if (more?.Invoke(copy) is { } added)
            for (var pair = 0; pair < added.Length; pair++)
                for (var direction = 0; direction < 3; direction++)
                    matrix[(3 * (pair / Element27.Nodes) + direction) * Element27.Movements + 3 * (pair % Element27.Nodes) + direction] += added[pair];
        return matrix;
    }

    // The stiffness of a copy for the movements that are free. A node that follows a fuller copy gives its part to each node of that one.
    private (int[] Movements, double[] Matrix) StiffnessOf(int copy)
    {
        var (nodes, unknowns, matrix) = (grid.NodesOf(copy), grid.UnknownsOf(copy), StiffnessOfNodes(copy));
        int[] movements = [.. unknowns.SelectMany(node => new[] { 3 * node, 3 * node + 1, 3 * node + 2 })];
        if (ReferenceEquals(nodes, unknowns))
            return (movements, matrix);
        var parts = Array.ConvertAll(nodes, node => followers.TryGetValue(node, out var its) ? [.. grid.NodesOf(its.Root).Zip(its.Parts, (root, part) => (Array.BinarySearch(unknowns, root), part))]
            : new (int At, double Part)[] { (Array.BinarySearch(unknowns, node), 1) });
        // First the columns, then the rows.
        var (size, half, whole) = (movements.Length, new double[Element27.Movements * movements.Length], new double[movements.Length * movements.Length]);
        for (var row = 0; row < Element27.Movements; row++)
            for (var column = 0; column < Element27.Movements; column++)
                foreach (var (at, part) in parts[column / 3])
                    half[row * size + 3 * at + column % 3] += part * matrix[row * Element27.Movements + column];
        for (var row = 0; row < Element27.Movements; row++)
            foreach (var (at, part) in parts[row / 3])
                for (var column = 0; column < size; column++)
                    whole[(3 * at + row % 3) * size + column] += part * half[row * size + column];
        return (movements, whole);
    }

    // Of the six movements of a stiff body, three moves and three turns, the count of those that the supports do not stop. Two pieces of the part that
    // share no face move each on its own: the answer is the count of the piece that is the most free.
    public static int FreeMovements(Grid grid, IReadOnlyList<Spring> springs)
        => grid.Pieces().Max(piece =>
        {
            var (middle, half) = Extent(grid, NodesOf(grid, piece));
            var bricks = piece.ToHashSet();
            return FreeMovements(springs.Where(spring => bricks.Contains(spring.Point.Brick)), middle, half);
        });

    private static int[][] NodesOfPieces(Grid grid) => [.. grid.Pieces().Select(piece => NodesOf(grid, piece))];

    private static int[] NodesOf(Grid grid, List<int> bricks) => [.. bricks.SelectMany(grid.NodesOf).Distinct().Order()];

    internal static int FreeMovements(IEnumerable<Spring> springs, Vector3D centre, double half)
    {
        // Each spring stops one line of the six movements. The sum of the squares of the lines has the same free movements.
        var stops = new double[6, 6];
        foreach (var spring in springs.Where(spring => spring.StiffnessNPerMm > 0))
        {
            var (along, turn) = (spring.Direction, ((spring.Point.PlaceMm - centre) * (1 / half)).Cross(spring.Direction));
            double[] line = [along.X, along.Y, along.Z, turn.X, turn.Y, turn.Z];
            for (var row = 0; row < 6; row++)
                for (var column = 0; column < 6; column++)
                    stops[row, column] += line[row] * line[column];
        }
        return 6 - Rank(stops, 1e-12);
    }

    // The largest number that is left on the diagonal goes first. A number below the smallest part of the first one does not count. For
    // the free movements, 1e-12 is a rounding, or supports on less than a millionth of the part.
    internal static int Rank(double[,] matrix, double smallest)
    {
        var first = 0.0;
        var open = Enumerable.Range(0, matrix.GetLength(0)).ToList();
        while (open.Count > 0)
        {
            var pivot = open.MaxBy(row => matrix[row, row]);
            var number = matrix[pivot, pivot];
            first = Math.Max(first, number);
            if (!(number > smallest * first))
                break;
            open.Remove(pivot);
            foreach (var row in open)
                foreach (var column in open)
                    matrix[row, column] -= matrix[row, pivot] * matrix[pivot, column] / number;
        }
        return matrix.GetLength(0) - open.Count;
    }

    // loadsN: at 3 x node + direction, the force on each node.
    public SolidMovement? Move(double[] loadsN, out SolidFault? fault)
    {
        if (loadsN.Length != 3 * grid.NodeCount)
            throw new ArgumentException("The loads do not have the size of the grid.", nameof(loadsN));
        for (var movement = 0; movement < loadsN.Length; movement++)
            if (!double.IsFinite(loadsN[movement]) || loadsN[movement] != 0 && !grid.HasMaterial(movement / 3))
                throw new ArgumentException("A load is not a number, or it is where the grid has no material.", nameof(loadsN));

        var movements = Solve(loadsN);
        var left = Left(loadsN, movements);
        double[] forces = [.. springs.Select((spring, number) => -spring.StiffnessNPerMm * MovementOf(number, movements))];
        var correction = Solve(left);
        var balance = Largest([.. pieces.Select(nodes => BalanceError(loadsN, forces, nodes))]);
        var isExact = pieces.All(nodes => Largest(Of(correction, nodes)) <= LargestCorrection * Largest(Of(movements, nodes)));
        fault = balance <= LargestBalanceError && isExact ? null : SolidFault.NotAccurate;
        if (fault is not null)
            return null;
        for (var node = 0; node < grid.NodeCount; node++)
            if (!grid.HasMaterial(node))
                movements.AsSpan(3 * node, 3).Fill(double.NaN);
        return new(movements, forces, balance);
    }

    // The movement of the point of a spring along the direction of the spring.
    private double MovementOf(int spring, double[] movements)
    {
        var (sum, nodes) = (0.0, grid.NodesOf(springs[spring].Point.Brick));
        for (var movement = 0; movement < Element27.Movements; movement++)
            sum += partsOfSprings[spring][movement] * movements[3 * nodes[movement / 3] + movement % 3];
        return sum;
    }

    // The movements for these loads, with no look at the rounding.
    internal double[] Solve(double[] loads)
    {
        double[] answer = [.. loads];
        foreach (var (node, root, parts) in grid.Followers)
            for (var direction = 0; direction < 3; direction++)
            {
                foreach (var (other, part) in grid.NodesOf(root).Zip(parts))
                    answer[3 * other + direction] += part * answer[3 * node + direction];
                answer[3 * node + direction] = 0;
            }
        foreach (var front in fronts)
        {
            grid.Stop.ThrowIfCancellationRequested();
            front.Forward(answer);
        }
        foreach (var front in Enumerable.Reverse(fronts))
        {
            grid.Stop.ThrowIfCancellationRequested();
            front.Backward(answer);
        }
        foreach (var (node, root, parts) in grid.Followers)
            foreach (var (other, part) in grid.NodesOf(root).Zip(parts))
                for (var direction = 0; direction < 3; direction++)
                    answer[3 * node + direction] += part * answer[3 * other + direction];
        return answer;
    }

    // The loads less the forces of the bricks and their springs, one brick after the other.
    private double[] Left(double[] loads, double[] movements)
    {
        double[] left = [.. loads];
        for (var copy = 0; copy < grid.CopyCount; copy++)
        {
            grid.Stop.ThrowIfCancellationRequested();
            if (!grid.IsFull(copy))
                continue;
            int[] its = [.. grid.NodesOf(copy).SelectMany(node => new[] { 3 * node, 3 * node + 1, 3 * node + 2 })];
            var matrix = StiffnessOfNodes(copy);
            for (var row = 0; row < its.Length; row++)
                for (var column = 0; column < its.Length; column++)
                    left[its[row]] -= matrix[row * its.Length + column] * movements[its[column]];
        }
        return left;
    }

    // The three sums of the forces on a piece, and the three sums of the moments about its middle. The largest one, as a part of the sum of the sizes of
    // the loads. A moment counts for the half of the longest diagonal.
    private double BalanceError(double[] loads, double[] forcesOfSprings, int[] nodes)
    {
        var (centre, half) = Extent(grid, nodes);
        var (forces, moments, all) = (new Vector3D(0, 0, 0), new Vector3D(0, 0, 0), 0.0);
        foreach (var node in nodes)
        {
            var load = new Vector3D(loads[3 * node], loads[3 * node + 1], loads[3 * node + 2]);
            forces += load;
            moments += (grid.PlaceMm(node) - centre).Cross(load);
            all += load.Length();
        }
        for (var spring = 0; spring < springs.Length; spring++)
        {
            if (Array.BinarySearch(nodes, grid.NodesOf(springs[spring].Point.Brick)[0]) < 0)
                continue;
            var force = springs[spring].Direction * forcesOfSprings[spring];
            forces += force;
            moments += (springs[spring].Point.PlaceMm - centre).Cross(force);
        }
        return all == 0 ? 0 : Math.Max(Largest([forces.X, forces.Y, forces.Z]), Largest([moments.X, moments.Y, moments.Z]) / half) / all;
    }

    // The middle of the box around a piece, and the half of the longest diagonal of this box.
    internal static (Vector3D Centre, double Half) Extent(Grid grid, int[] nodes)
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
