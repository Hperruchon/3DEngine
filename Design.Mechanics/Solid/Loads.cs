namespace Design.Mechanics.Solid;

// How a place holds a part (docs/design/sheets/resistance.md, section B4). Fixed: it stops the three directions, also for a part that is glued to the
// ground. Laid: it pushes only, along the direction out of the material, and it lets the part slide. Axis: a round pin in a round hole with no play. It
// stops the part across the axis, and the part can turn and slide on it.
public enum SupportKind
{
    Fixed,
    Laid,
    Axis,
}

public sealed record SolidSupport(SupportKind Kind, IReadOnlyList<SurfacePoint> Points);

// Forces on places of the surface. Shares: the force on each point.
public abstract record SolidLoad(IReadOnlyList<SurfacePoint> Points)
{
    internal abstract Vector3D[] SharesN();

    // What the person typed, about a place: the force, the moment, and the sum of the sizes. A length turns a moment into a size.
    internal abstract (Vector3D ForceN, Vector3D MomentNmm, double SizeN) Total(Vector3D about, double lengthMm);
}

// A force at a place, with a moment, spread over the points: evenly, and then as an even turn about the middle of their area. It is the load of a joint
// too. A hinge gives no moment about its axis, and a slide gives no force along it.
public sealed record SpreadLoad(IReadOnlyList<SurfacePoint> Points, Vector3D ForceN, Vector3D MomentNmm, Vector3D PlaceMm) : SolidLoad(Points)
{
    internal override Vector3D[] SharesN()
    {
        var area = Points.Sum(point => point.AreaMm2);
        var middle = SolidQuestion.MiddleOf(Points);
        var moment = MomentNmm + (PlaceMm - middle).Cross(ForceN);
        // The moment of the forces turn x arm, each one for its area, is spread x turn.
        var spread = SolidQuestion.SpreadOf(Points);
        var sum = spread[0, 0] + spread[1, 1] + spread[2, 2];
        for (var row = 0; row < 3; row++)
            for (var column = 0; column < 3; column++)
                spread[row, column] = (row == column ? sum : 0) - spread[row, column];
        var turn = SymmetricSolver.Of(spread)!.Solve([moment.X, moment.Y, moment.Z]);
        return [.. Points.Select(point => (ForceN * (1 / area) + new Vector3D(turn[0], turn[1], turn[2]).Cross(point.PlaceMm - middle)) * point.AreaMm2)];
    }

    internal override (Vector3D ForceN, Vector3D MomentNmm, double SizeN) Total(Vector3D about, double lengthMm)
        => (ForceN, MomentNmm + (PlaceMm - about).Cross(ForceN), ForceN.Length() + MomentNmm.Length() / lengthMm);
}

// A pressure at each point, into the material. A later calculation of the air fills this list (order of the sheet, section B2).
public sealed record PressureLoad(IReadOnlyList<SurfacePoint> Points, IReadOnlyList<double> PressuresMPa) : SolidLoad(Points)
{
    internal override Vector3D[] SharesN()
        => PressuresMPa.Count == Points.Count ? [.. Points.Zip(PressuresMPa, (point, pressure) => point.Outward * (-pressure * point.AreaMm2))]
            : throw new ArgumentException("Each point has one pressure.");

    internal override (Vector3D ForceN, Vector3D MomentNmm, double SizeN) Total(Vector3D about, double lengthMm)
    {
        var shares = SharesN();
        return (shares.Aggregate(new Vector3D(0, 0, 0), (sum, share) => sum + share),
            shares.Zip(Points).Aggregate(new Vector3D(0, 0, 0), (sum, one) => sum + (one.Second.PlaceMm - about).Cross(one.First)), shares.Sum(share => share.Length()));
    }
}

// MovementsMm: at 3 x node + direction, not a number where the grid has no material. SupportsN: the force on the part at each point of each support.
// BalanceError: what the supports leave of the typed loads, as a part of them.
public sealed record SolidAnswer(double[] MovementsMm, IReadOnlyList<Vector3D[]> SupportsN, double BalanceError);

// How far does a part move, when it is held and pushed at these places? One answer, or one reason and no number.
public sealed record SolidQuestion(Grid Grid, double StiffnessMPa, double SideContraction, IReadOnlyList<SolidSupport> Supports, IReadOnlyList<SolidLoad> Loads)
{
    // A held face is an even bed of springs, 10000 times as stiff as a layer of its smallest brick. Thus a slanted face works like a flat one (section B4).
    private const double SupportOverBrick = 10000;
    private const int MostSearches = 20;

    // The weak spring of the search, as a part of the bed (choice).
    private const double WeakOverBed = 1e-8;

    // The search of a part that is not held ends when a step moves it by less than this part of its movement (choice).
    private const double SmallestStep = 1e-6;
    private const double LargestBalanceError = 1e-6;

    // A force below this part of the loads is the rounding: a point that only touches does not come and go (choice).
    private const double SmallestForce = 1e-9;

    // A place that is a thousand times longer than wide is a line, and one smaller than a millionth of a mm is a point (choice).
    private const double NarrowestSquared = 1e-6;
    private const double SmallestPlaceMm = 1e-6;

    // One direction that a point of a support stops, with the stiffness of its bed.
    private readonly record struct Stop(int Support, int Number, Spring Spring, bool PushesOnly);

    public SolidAnswer? Answer(int threads, out SolidFault? fault)
    {
        foreach (var point in Supports.SelectMany(support => support.Points).Concat(Loads.SelectMany(load => load.Points)))
            if (!(point.AreaMm2 > 0 && double.IsFinite(point.AreaMm2) && Math.Abs(point.Outward.Length() - 1) < 1e-9))
                throw new ArgumentException("A point of the surface has an area above 0 and a direction of length 1.");

        var stops = Stops();
        fault = Grid.TouchesAtAnEdgeOnly() ? SolidFault.TouchesAtAnEdgeOnly
            : HeldSolid.FreeMovements(Grid, [.. stops.Select(stop => stop.Spring)]) > 0 ? stops.Length == 0 ? SolidFault.NotHeld : SolidFault.CanStillMove
            : Supports.Select(support => support.Points).Concat(Loads.Select(load => load.Points)).Any(IsOnePointOrLine) ? SolidFault.OnOnePoint
            : Supports.Any(support => support.Kind == SupportKind.Axis && !IsRound(support.Points)) ? SolidFault.NotRound
            : null;
        if (fault is not null)
            return null;

        var (middle, half) = HeldSolid.Extent(Grid, [.. Enumerable.Range(0, Grid.NodeCount).Where(Grid.HasMaterial)]);
        var totals = Loads.Select(load => load.Total(middle, half)).ToList();
        var size = totals.Sum(total => total.SizeN);
        var movement = Search(stops, NodeLoads(), SmallestForce * size, half, threads, out fault);
        if (movement is null)
            return null;

        // The sums of the forces of the supports against what the person typed, about the middle of the part.
        var supports = Supports.Select(support => new Vector3D[support.Points.Count]).ToList();
        foreach (var (stop, force) in stops.Zip(movement.SpringsN))
            supports[stop.Support][stop.Number] += stop.Spring.Direction * force;
        var forces = totals.Aggregate(new Vector3D(0, 0, 0), (sum, total) => sum + total.ForceN);
        var moments = totals.Aggregate(new Vector3D(0, 0, 0), (sum, total) => sum + total.MomentNmm);
        foreach (var (support, its) in Supports.Zip(supports))
            foreach (var (point, force) in support.Points.Zip(its))
                (forces, moments) = (forces + force, moments + (point.PlaceMm - middle).Cross(force));
        var error = size == 0 ? 0 : Math.Max(forces.Length(), moments.Length() / half) / size;
        fault = error <= LargestBalanceError ? null : SolidFault.NotAccurate;
        return fault is null ? new(movement.MovementsMm, supports, error) : null;
    }

    // Finds which of the points that only push do push. The energy of the part, its loads and its supports has one lowest place, and each step goes down to
    // the lowest place on its line. Without this, a step can come back to an earlier set of points and never end.
    private SolidMovement? Search(Stop[] stops, double[] loads, double smallestN, double lengthMm, int threads, out SolidFault? fault)
    {
        // Each point pushes at the start. Then: the place of the search, and the force that the bricks and the other supports take there.
        var pushes = Array.ConvertAll(stops, _ => true);
        var (place, taken) = (new double[loads.Length], new double[loads.Length]);
        for (var search = 0; search < MostSearches; search++)
        {
            // When the points that push do not hold the part, each other point has a weak spring that is at rest at the place of the search.
            var springs = Springs(0);
            var isHeld = HeldSolid.FreeMovements(Grid, springs) == 0;
            double[] pulled = [.. loads];
            if (!isHeld)
            {
                springs = Springs(WeakOverBed);
                for (var stop = 0; stop < stops.Length; stop++)
                    if (!pushes[stop])
                        AddForce(pulled, springs[stop], springs[stop].StiffnessNPerMm * Along(place, springs[stop]));
            }
            var movement = HeldSolid.Of(Grid, springs, StiffnessMPa, SideContraction, threads, out fault)?.Move(pulled, out fault);
            if (movement is null)
                return null;

            var next = Array.ConvertAll(movement.MovementsMm, number => double.IsNaN(number) ? 0 : number);
            var isSame = Pushes(next).SequenceEqual(pushes);
            if (isSame && isHeld)
                return movement;
            // Only the weak springs stop the part. It goes farther than its own size, or it rests where a small push moves it away.
            var farthest = next.Max(Math.Abs);
            if (isSame && (farthest > lengthMm || next.Zip(place).Max(pair => Math.Abs(pair.First - pair.Second)) <= SmallestStep * farthest))
                break;
            for (var stop = 0; stop < stops.Length; stop++)
                if (stops[stop].PushesOnly)
                    AddForce(pulled, springs[stop], movement.SpringsN[stop]);
            var part = search == 0 ? 1 : LowestPart(stops, loads, place, next, taken, pulled);
            for (var number = 0; number < place.Length; number++)
            {
                place[number] += part * (next[number] - place[number]);
                taken[number] += part * (pulled[number] - taken[number]);
            }
            pushes = Pushes(place);
        }
        fault = SolidFault.LiftsOff;
        return null;

        Spring[] Springs(double partOfBed) => [.. stops.Zip(pushes, (stop, push) => push ? stop.Spring : stop.Spring with { StiffnessNPerMm = partOfBed * stop.Spring.StiffnessNPerMm })];

        // A push below the rounding changes nothing.
        bool[] Pushes(double[] movements) => [.. stops.Zip(pushes, (stop, push) => !stop.PushesOnly
            || stop.Spring.StiffnessNPerMm * Along(movements, stop.Spring) is var force && (push ? force >= -smallestN : force > smallestN))];
    }

    // The part of the way from one place to the next one where the energy is the lowest, 0 to 1. Its slope goes up along the way, in straight pieces
    // between the parts where a point starts or stops to push.
    private double LowestPart(Stop[] stops, double[] loads, double[] place, double[] next, double[] taken, double[] nextTaken)
    {
        var (start, change) = (0.0, 0.0);
        for (var number = 0; number < loads.Length; number++)
        {
            var step = next[number] - place[number];
            start += step * (taken[number] - loads[number]);
            change += step * (nextTaken[number] - taken[number]);
        }
        var points = stops.Where(stop => stop.PushesOnly).Select(stop => (Along(place, stop.Spring), Along(next, stop.Spring), stop.Spring.StiffnessNPerMm)).ToArray();
        double Slope(double part) => start + part * change
            + points.Sum(point => point.StiffnessNPerMm * Math.Max(0, point.Item1 + part * (point.Item2 - point.Item1)) * (point.Item2 - point.Item1));

        double[] parts = [0, .. points.Where(point => point.Item1 < 0 != point.Item2 < 0).Select(point => point.Item1 / (point.Item1 - point.Item2)).Order(), 1];
        var (low, high) = (0, parts.Length - 1);
        if (Slope(1) <= 0)
            return 1;
        while (high - low > 1)
            if (Slope(parts[(low + high) / 2]) <= 0)
                low = (low + high) / 2;
            else
                high = (low + high) / 2;
        var (before, after) = (Slope(parts[low]), Slope(parts[high]));
        return before >= 0 ? parts[low] : parts[low] + (parts[high] - parts[low]) * (before / (before - after));
    }

    private double Along(double[] movements, Spring spring) => Grid.NodesOf(spring.Point.Brick).Zip(Grid.Parts(spring.Point)).Sum(one => one.Second
        * new Vector3D(movements[3 * one.First], movements[3 * one.First + 1], movements[3 * one.First + 2]).Dot(spring.Direction));

    private void AddForce(double[] forces, Spring spring, double force) => AddForce(forces, spring.Point, spring.Direction * force);

    private void AddForce(double[] forces, SurfacePoint point, Vector3D force)
    {
        foreach (var (node, part) in Grid.NodesOf(point.Brick).Zip(Grid.Parts(point)))
            (forces[3 * node], forces[3 * node + 1], forces[3 * node + 2]) = (forces[3 * node] + part * force.X, forces[3 * node + 1] + part * force.Y, forces[3 * node + 2] + part * force.Z);
    }

    // True for a full brick that touches a face that is held in the three directions. The stress at the edge of this face has no limit, thus nobody reads a
    // stress there. A smaller brick makes this zone smaller: a study of more than one grid keeps the zone of its largest bricks.
    public bool HasNoStress(int brick)
    {
        var nodes = Grid.NodesOf(brick);
        var (least, most) = (Grid.PlaceMm(nodes[0]), Grid.PlaceMm(nodes[^1]));
        return Supports.Where(support => support.Kind == SupportKind.Fixed).SelectMany(support => support.Points).Any(point => point.PlaceMm is var (x, y, z)
            && x >= least.X && x <= most.X && y >= least.Y && y <= most.Y && z >= least.Z && z <= most.Z);
    }

    // Each direction that each point of each support stops. The bed of a support has one stiffness for each mm2.
    private Stop[] Stops() => [.. Supports.SelectMany((support, number) =>
    {
        var bed = SupportOverBrick * StiffnessMPa / support.Points.Select(point => Grid.SizeMm(point.Brick)).Select(size => Math.Min(size.X, Math.Min(size.Y, size.Z))).DefaultIfEmpty(1).Min();
        return support.Points.SelectMany((point, at) => (support.Kind == SupportKind.Fixed ? [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)] : new[] { point.Outward })
            .Select(direction => new Stop(number, at, new(point, direction, bed * point.AreaMm2), support.Kind == SupportKind.Laid)));
    })];

    private double[] NodeLoads()
    {
        var loads = new double[3 * Grid.NodeCount];
        foreach (var load in Loads)
            foreach (var (point, share) in load.Points.Zip(load.SharesN()))
                AddForce(loads, point, share);
        return loads;
    }

    private static bool IsOnePointOrLine(IReadOnlyList<SurfacePoint> points)
    {
        if (points.Count == 0)
            return true;
        var middle = MiddleOf(points);
        return !(points.Max(point => (point.PlaceMm - middle).Length()) > SmallestPlaceMm) || HeldSolid.Rank(SpreadOf(points), NarrowestSquared) < 2;
    }

    // A round hole or a round pin alone stops two moves and two turns. A flat face, a square hole, a cone or a ball gives another count.
    private bool IsRound(IReadOnlyList<SurfacePoint> points) => HeldSolid.FreeMovements(points.Select(point => new Spring(point, point.Outward, 1)), MiddleOf(points),
        points.Max(point => (point.PlaceMm - MiddleOf(points)).Length())) == 2;

    internal static Vector3D MiddleOf(IReadOnlyList<SurfacePoint> points)
        => points.Aggregate(new Vector3D(0, 0, 0), (sum, point) => sum + point.PlaceMm * point.AreaMm2) * (1 / points.Sum(point => point.AreaMm2));

    // The sum of area x arm x arm about the middle, for each pair of directions.
    internal static double[,] SpreadOf(IReadOnlyList<SurfacePoint> points)
    {
        var middle = MiddleOf(points);
        var spread = new double[3, 3];
        foreach (var point in points)
        {
            var arm = point.PlaceMm - middle;
            double[] along = [arm.X, arm.Y, arm.Z];
            for (var row = 0; row < 3; row++)
                for (var column = 0; column < 3; column++)
                    spread[row, column] += point.AreaMm2 * (along[row] * along[column]);
        }
        return spread;
    }
}
