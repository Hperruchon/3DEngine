namespace Design.Mechanics.Solid;

// How many times can the loads grow before the part goes out to the side (docs/design/sheets/resistance.md, section B2, level 8, and ADR-0844)? Factor: the answer of the finest grid for a
// part with a perfect form. AtLeast: the number that the errors leave. Each thin wall of the part is in it, because the answer is the easiest way out of the whole part.
public readonly record struct Buckling(double Factor, double AtLeast)
{
    // A real part is not quite straight, and a real curved wall goes out at about half of the calculated load (ADR-0844).
    private const double PerfectOverReal = 2;

    // The stresses of a calculation that does not see the push to the side must be multiplied by this number. Null: the part is not verified.
    public double? StressGrowth => AtLeast / PerfectOverReal is > 1 and var real ? real / (real - 1) : null;
}

// The three grids of a study, asked for the easiest way out. The stiffness of the part, less a growing share of its stresses, loses its hold at the answer. Small movements before that.
public sealed class BucklingStudy(IReadOnlyList<SolidQuestion> questions, IReadOnlyList<SolidAnswer> answers)
{
    // A part that carries more than this many times its loads has this number (choice).
    private const double MostTimes = 1000;

    // The error of three grids, as for a movement (GridStudy, ADR-0404), and never less than a wave that four bricks show.
    private const double SmallestRatio = 1.4142;
    private const double LargestRatio = 16;
    private const double ErrorOverStep = 1.25 / (SmallestRatio - 1);
    private const double LeastError = 0.02;
    private const double LargestError = 1.0 / 3;
    private const double NoStep = 1e-4;

    // A wall of thickness t goes out in waves. A wave of the length of four bricks h needs at least the stretch (pi^2 / 12) x (t / 4 h)^2, and a shorter one needs more. The grid does not see
    // shorter waves well, so it proves nothing above this stretch.
    private const double StretchOfFourBricks = 9.869604401089358 / 192;

    // The stiffness is the one of the part at rest. It stays right while the part moves by less than this part of its thinnest wall: a flat arch jumps through later than that.
    private const double PartOfAWall = 0.25;

    // The push of a pressure keeps its direction here. A real one turns with the wall, and a ring then goes out at 3 / 4 of the calculated number.
    private const double TurningPush = 0.75;

    // The sides of a wall look away from each other up to 15 degrees, as in ThinMaterial.
    private const double Straight = 0.9659;

    private const int MostSteps = 80;
    private const double Settled = 1e-7;
    private const double JustBelow = 0.999;

    public Buckling? Lowest(int threads, out SolidFault? fault)
    {
        // The ends of a free part are held by other parts, in a way that the part does not know. An end that can go to the side makes the answer four times smaller, or more.
        fault = questions[2].Free is null ? null : SolidFault.EndsNotKnown;
        if (fault is not null)
            return null;
        var times = new double[3];
        for (var grid = 0; grid < 3; grid++)
        {
            var push = new SidePush(questions[grid], answers[grid].MovementsMm);
            if (Held(questions[grid], threads, null, out fault) is not { } solid)
                return null;
            var most = MostOf(solid, push);
            solid = null;
            times[grid] = most is null ? double.NaN : most > 0 ? 1 / most.Value : double.PositiveInfinity;
            // The search can miss a way out. A part that still holds just below the answer has no easier one.
            if (grid == 2 && !HeldSolid.Holds(questions[grid].Grid, questions[grid].Springs(), questions[grid].StiffnessMPa, questions[grid].SideContraction, threads, questions[grid].Layers,
                copy => push.Of(copy, JustBelow * Math.Min(times[2], MostTimes))))
                times[grid] = double.NaN;
        }
        if (times.All(one => one >= MostTimes))
            Array.Fill(times, MostTimes);
        if (ErrorOf(times) is not { } error)
        {
            fault = SolidFault.NotOrderly;
            return null;
        }
        var least = Math.Min(times[2] - error, SeenByTheGrid());
        return new(Math.Min(times[2], MostTimes), questions[2].Loads.Any(load => load is PressureLoad) ? TurningPush * least : least);
    }

    private static HeldSolid? Held(SolidQuestion question, int threads, Func<int, double[]>? push, out SolidFault? fault)
        => HeldSolid.Of(question.Grid, question.Springs(), question.StiffnessMPa, question.SideContraction, threads, out fault, question.Layers);

    // A part has more stiffness on a coarse grid, so the number goes down from grid to grid. Null: it does not come closer to one value.
    private static double? ErrorOf(double[] times)
    {
        var (first, last) = (Math.Abs(times[1] - times[0]), Math.Abs(times[2] - times[1]));
        if (!(last <= Math.Max(first / SmallestRatio, NoStep * times[2])))
            return null;
        var isOneWay = (times[1] - times[0]) * (times[2] - times[1]) >= 0;
        var error = Math.Max(LeastError * times[2], ErrorOverStep * Math.Max(last, isOneWay ? first / LargestRatio : first));
        return error <= LargestError * times[2] ? error : null;
    }

    // The search of Lanczos: each step gives the pushed part a new way that has no share of the ways before it. The largest number of the small table is one over the times.
    // A search that did not settle gives a number of times that is too large, and Lowest() then finds a part that does not hold. Null: the numbers are lost.
    private static double? MostOf(HeldSolid solid, SidePush push)
    {
        var forces = push.AnyForces();
        var ways = new List<(double[] Way, double[] Forces)>();
        var (across, along) = (new List<double>(), new List<double>());
        var (before, settled) = (double.NaN, 0);
        for (var step = 0; step < MostSteps; step++)
        {
            var way = solid.Solve(forces);
            var own = 0.0;
            for (var pass = 0; pass < 2; pass++)
                for (var one = 0; one < ways.Count; one++)
                {
                    var share = Dot(way, ways[one].Forces);
                    own += one == ways.Count - 1 ? share : 0;
                    Take(way, ways[one].Way, share);
                    Take(forces, ways[one].Forces, share);
                }
            var length = Math.Sqrt(Math.Max(0, Dot(way, forces)));
            if (step > 0)
            {
                along.Add(own);
                var most = LargestOf(along, across);
                settled = Math.Abs(most - before) <= Settled * Math.Max(most, 1 / MostTimes) ? settled + 1 : 0;
                before = most;
                if (settled == 3 || !(length > Settled * Math.Abs(most)))
                    return most;
                across.Add(length);
            }
            if (!(length > 0 && double.IsFinite(length)))
                return null;
            way = Array.ConvertAll(way, number => number / length);
            ways.Add((way, Array.ConvertAll(forces, number => number / length)));
            forces = push.On(way);
        }
        return before;
    }

    private static double Dot(double[] one, double[] other)
    {
        var sum = 0.0;
        for (var at = 0; at < one.Length; at++)
            sum += one[at] * other[at];
        return sum;
    }

    private static void Take(double[] from, double[] what, double share)
    {
        for (var at = 0; at < from.Length; at++)
            from[at] -= share * what[at];
    }

    // The largest own value of a table with numbers on its diagonal and beside it. The table less a number has a pivot above 0 as long as an own value is above this number.
    private static double LargestOf(List<double> along, List<double> across)
    {
        var size = along.Max(Math.Abs) + 2 * across.Append(0).Max();
        var (low, high) = (-size, size);
        for (var half = 0; half < 60; half++)
        {
            var (middle, pivot, isAbove) = (low + (high - low) / 2, 1.0, false);
            for (var row = 0; row < along.Count && !isAbove; row++)
            {
                pivot = along[row] - middle - (row == 0 ? 0 : across[row - 1] * across[row - 1] / pivot);
                isAbove = pivot >= 0;
            }
            (low, high) = isAbove ? (middle, high) : (low, middle);
        }
        return high;
    }

    // The largest number of times that the finest grid can prove: its bricks see the waves of each pressed wall, and the part keeps its form.
    private double SeenByTheGrid()
    {
        var (question, movements) = (questions[2], answers[2].MovementsMm);
        var grid = question.Grid;
        var stress = new StressField(grid, movements, question.StiffnessMPa, question.SideContraction, question.Layers?.Stiffness());
        var softest = question.Layers?.Numbers.Softest().StiffnessMPa ?? question.StiffnessMPa;
        var (times, thinnest) = (double.PositiveInfinity, double.PositiveInfinity);
        var faces = grid.Surface((_, _) => true).GroupBy(point => (point.Brick, point.Outward)).ToList();
        var behinds = faces.ConvertAll(face => grid.IsCut ? grid.WallBehind(SolidQuestion.MiddleOf([.. face]), face.Key.Outward, Straight) : (Mm: questions[0].Grid.ThinnestBrick(), IsWall: true));
        // Behind an aslant face the material goes to nothing at the edge. The largest distance in a brick of the first grid says how thick the part is there.
        var aslant = faces.Zip(behinds).Where(one => !one.Second.IsWall).ToLookup(one => FirstBrick(one.First.Key.Brick), one => one.Second.Mm);
        foreach (var (face, (mm, isWall)) in faces.Zip(behinds))
        {
            var pressed = face.Max(point => -new PointStress(default, stress.Raw(point.Brick, point.PlaceMm), 0).PrincipalMPa.Min()) / softest;
            var (size, outward) = (grid.SizeMm(face.Key.Brick), face.Key.Outward);
            var behind = isWall ? mm : aslant[FirstBrick(face.Key.Brick)].Max();
            thinnest = Math.Min(thinnest, behind);
            var longest = Math.Max(Math.Abs(outward.X) < Straight ? size.X : 0, Math.Max(Math.Abs(outward.Y) < Straight ? size.Y : 0, Math.Abs(outward.Z) < Straight ? size.Z : 0));
            var part = (isWall ? behind : Math.Min(behind, Math.Min(size.X, Math.Min(size.Y, size.Z)))) / longest;
            if (pressed > 0)
                times = Math.Min(times, StretchOfFourBricks * part * part / pressed);
        }
        if (double.IsPositiveInfinity(thinnest))
            thinnest = grid.SmallestSide();
        var farthest = Enumerable.Range(0, grid.NodeCount).Where(grid.HasMaterial).Max(node => new Vector3D(movements[3 * node], movements[3 * node + 1], movements[3 * node + 2]).Length());
        return Math.Min(times, farthest > 0 ? PartOfAWall * thinnest / farthest : MostTimes);

        (int, int, int) FirstBrick(int copy) => grid.PlaceOfCopy(copy) is var (i, j, k) ? (i / 4, j / 4, k / 4) : default;
    }
}

// What the stresses of a part do when it goes to the side: a pressed fibre that turns pushes farther to the side, and a pulled one pulls back.
internal sealed class SidePush
{
    private static readonly double[] Weights = [(322 - 13 * Math.Sqrt(70)) / 1800, (322 + 13 * Math.Sqrt(70)) / 1800, 64.0 / 225, (322 + 13 * Math.Sqrt(70)) / 1800, (322 - 13 * Math.Sqrt(70)) / 1800];

    private readonly Grid grid;

    // For each copy of a brick, the push on node a for a movement of 1 of node b, the same in each direction.
    private readonly double[]?[] pushes;

    public SidePush(SolidQuestion question, double[] movements)
    {
        grid = question.Grid;
        var stress = new StressField(grid, movements, question.StiffnessMPa, question.SideContraction, question.Layers?.Stiffness());
        var slopes = new Dictionary<Vector3D, double[][]>();
        pushes = [.. Enumerable.Range(0, grid.CopyCount).Select(copy =>
        {
            if (!grid.IsFull(copy))
                return null;
            var size = grid.SizeMm(copy);
            if (!slopes.TryGetValue(size, out var its))
                slopes[size] = its = Element27.SlopesAtPoints(size);
            return grid.WeightsOf(copy) is { } cut ? Of(its, stress, grid.NodesOf(copy), movements, cut, true) : Of(its, stress, grid.NodesOf(copy), movements, WholeBrick(size.X * size.Y * size.Z), false);
        })];
    }

    private static double[] WholeBrick(double volume) => [.. Enumerable.Range(0, CutCell.Along * CutCell.Along * CutCell.Along)
        .Select(point => volume * Weights[point % CutCell.Along] * Weights[point / CutCell.Along % CutCell.Along] * Weights[point / CutCell.Along / CutCell.Along])];

    // The weights of a cut brick can be below 0, and they are exact for a stiffness only. Such a brick has its mean stress at each point.
    private static double[] Of(double[][] slopes, StressField stress, int[] nodes, double[] movements, double[] weights, bool isCut)
    {
        var stresses = new SymmetricMatrix[weights.Length];
        var mean = default(SymmetricMatrix);
        var push = new double[Element27.Nodes * Element27.Nodes];
        Span<double> turns = stackalloc double[9];
        Span<double> pull = stackalloc double[3];
        for (var point = 0; point < weights.Length; point++)
        {
            turns.Clear();
            for (var node = 0; node < Element27.Nodes; node++)
                for (var one = 0; one < 9; one++)
                    turns[one] += movements[3 * nodes[node] + one / 3] * slopes[3 * node + one % 3][point];
            stresses[point] = stress.Of(turns);
            mean += stresses[point] * weights[point];
        }
        mean *= 1 / weights.Sum();
        for (var point = 0; point < weights.Length; point++)
        {
            var s = (isCut ? mean : stresses[point]) * -weights[point];
            for (var a = 0; a < Element27.Nodes; a++)
            {
                var (x, y, z) = (slopes[3 * a][point], slopes[3 * a + 1][point], slopes[3 * a + 2][point]);
                (pull[0], pull[1], pull[2]) = (s.XX * x + s.XY * y + s.XZ * z, s.XY * x + s.YY * y + s.YZ * z, s.XZ * x + s.YZ * y + s.ZZ * z);
                for (var b = 0; b < Element27.Nodes; b++)
                    push[a * Element27.Nodes + b] += pull[0] * slopes[3 * b][point] + pull[1] * slopes[3 * b + 1][point] + pull[2] * slopes[3 * b + 2][point];
            }
        }
        return push;
    }

    // What the pushes of this many times the loads take from the stiffness of a brick.
    public double[] Of(int copy, double times) => Array.ConvertAll(pushes[copy]!, number => -times * number);

    public double[] On(double[] way)
    {
        var forces = new double[way.Length];
        for (var copy = 0; copy < pushes.Length; copy++)
            if (pushes[copy] is { } push)
            {
                var nodes = grid.NodesOf(copy);
                for (var a = 0; a < nodes.Length; a++)
                    for (var b = 0; b < nodes.Length; b++)
                        for (var direction = 0; direction < 3; direction++)
                            forces[3 * nodes[a] + direction] += push[a * Element27.Nodes + b] * way[3 * nodes[b] + direction];
            }
        return forces;
    }

    // Forces with no pattern, the same on each device, so that each way out has a share in them.
    public double[] AnyForces()
    {
        var number = 1L;
        var forces = new double[3 * grid.NodeCount];
        for (var at = 0; at < forces.Length; at++)
        {
            number = number * 16807 % 2147483647;
            forces[at] = grid.HasMaterial(at / 3) ? number / 2147483647.0 - 0.5 : 0;
        }
        return forces;
    }
}
