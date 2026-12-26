namespace Design.Mechanics.Solid;

// How a place holds a part (docs/design/sheets/resistance.md, section B4). Fixed: it stops the three directions, also for a part that is glued to the
// ground. Laid: it pushes only, against the direction out of the material, and it lets the part slide. Axis: a round pin in a round hole with no play. It
// pushes only too, and the part can turn and slide on it.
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

// How far does a part move, when it is held and pushed at these places? One answer, or one reason and no number. Layers: a print with its direction. It takes the place of the two numbers
// of the material, which then only make the beds of the supports. Free: nothing holds the part. It then has no support, and its movements are those about its middle.
public sealed record SolidQuestion(Grid Grid, double StiffnessMPa, double SideContraction, IReadOnlyList<SolidSupport> Supports, IReadOnlyList<SolidLoad> Loads)
{
    public LayeredMaterial? Layers { get; init; }

    public FreePart? Free { get; init; }

    // What each mm3 of a held part weighs, with its direction. A free part has none: its weight gives no stress.
    public Vector3D WeightNPerMm3 { get; init; }

    // A held face is an even bed of springs, 10000 times as stiff as a layer of its smallest brick. Thus a slanted face works like a flat one (section B4).
    private const double SupportOverBrick = 10000;

    // The sheet says 20. A bar that peels from a table lets about one row of points go at each step: one of 200 x 10 x 2 mm needs 162 steps (TASK-0814).
    private const int MostSearches = 200;

    // The weak spring of the search, as a part of the bed (choice).
    private const double WeakOverBed = 1e-8;

    // The search of a part that is not held ends when a step moves it by less than this part of its movement (choice).
    private const double SmallestStep = 1e-6;
    private const double LargestBalanceError = 1e-6;

    // A force below this part of the loads is the rounding: a point that only touches does not come and go (choice).
    private const double SmallestForce = 1e-9;

    // A place that is a thousand times longer than wide is a line (choice).
    private const double NarrowestSquared = 1e-6;
    private const double SameWay = 0.7;

    // One direction that a point of a support stops, with the stiffness of its bed.
    private readonly record struct Stop(int Support, int Number, Spring Spring, bool PushesOnly);

    public SolidAnswer? Answer(int threads, out SolidFault? fault)
    {
        foreach (var point in Supports.SelectMany(support => support.Points).Concat(Loads.SelectMany(load => load.Points)))
            if (!(point.AreaMm2 > 0 && double.IsFinite(point.AreaMm2) && Math.Abs(point.Outward.Length() - 1) < 1e-9))
                throw new ArgumentException("A point of the surface has an area above 0 and a direction of length 1.");

        if (Free is not null && (Supports.Count > 0 || WeightNPerMm3 != default))
            throw new InvalidOperationException("A part that is free has no support and no weight.");

        var stops = Free is null || Grid.Fault is not null ? Stops() : [.. FreePart.Hold(Grid, StiffnessMPa).Select((spring, number) => new Stop(0, number, spring, false))];
        fault = Grid.Fault ?? (HeldSolid.FreeMovements(Grid, [.. stops.Select(stop => stop.Spring)]) > 0 ? stops.Length == 0 ? SolidFault.NotHeld : SolidFault.CanStillMove
            : Supports.Select(support => support.Points).Concat(Loads.Select(load => load.Points)).Any(points => IsOnePointOrLine(points, Grid.IsCut) || !Grid.HasWholeFaces(points)) ? SolidFault.OnOnePoint
            : Supports.Any(support => support.Kind == SupportKind.Axis && !IsRound(support.Points)) ? SolidFault.NotRound
            : null);
        if (fault is not null)
            return null;

        var (middle, half) = HeldSolid.Extent(Grid, [.. Enumerable.Range(0, Grid.NodeCount).Where(Grid.HasMaterial)]);
        var totals = Loads.Select(load => load.Total(middle, half)).ToList();
        var loads = NodeLoads();
        if (WeightNPerMm3 != default)
        {
            var (volumes, places) = FreePart.Shares(Grid);
            var (volume, place) = (volumes.Sum(), places.Aggregate(new Vector3D(0, 0, 0), (sum, one) => sum + one));
            totals.Add((WeightNPerMm3 * volume, (place - middle * volume).Cross(WeightNPerMm3), WeightNPerMm3.Length() * volume));
            loads = [.. loads.Zip(WeightN(volumes), (load, weight) => load + weight)];
        }
        var size = totals.Sum(total => total.SizeN);
        if (Free is not null)
        {
            if (OwnMassN(totals.Select(total => (total.ForceN, total.MomentNmm)), middle) is not { } own)
            {
                fault = SolidFault.NotAccurate;
                return null;
            }
            loads = [.. loads.Zip(own, (load, mass) => load + mass)];
            size += own.Chunk(3).Sum(mass => new Vector3D(mass[0], mass[1], mass[2]).Length());
        }
        var movement = Search(stops, loads, SmallestForce * size, half, threads, out fault);
        if (movement is null)
            return null;

        // The springs only stop the part from drifting. A force in one of them says that the loads and the mass do not balance (section B4).
        if (Free is not null)
        {
            var left = size == 0 ? 0 : movement.SpringsN.Sum(Math.Abs) / size;
            var still = left <= LargestBalanceError ? FreePart.AboutTheMiddle(Grid, movement.MovementsMm) : null;
            fault = still is null ? SolidFault.NotAccurate : null;
            return still is null ? null : new(still, [], left);
        }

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

    // Finds which of the points that only push do push. Each point pushes at the start. Then a point that pulls lets the part go, and a point where the part
    // goes into the support pushes again. When no point changes, the answer is exact.
    private SolidMovement? Search(Stop[] stops, double[] loads, double smallestN, double lengthMm, int threads, out SolidFault? fault)
    {
        var pushes = Array.ConvertAll(stops, _ => true);
        var place = new double[loads.Length];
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
                        AddForce(pulled, springs[stop].Point, springs[stop].Direction * (springs[stop].StiffnessNPerMm * Along(place, springs[stop])));
            }
            var solid = HeldSolid.Of(Grid, springs, StiffnessMPa, SideContraction, threads, out fault, Layers);
            var movement = solid?.Move(pulled, out fault);
            solid?.Free();
            if (movement is null)
                return null;

            var next = Array.ConvertAll(movement.MovementsMm, number => double.IsNaN(number) ? 0 : number);
            var isSame = Pushes(next).SequenceEqual(pushes);
            if (isSame && isHeld)
                return movement;
            // Only the weak springs stop the part. It goes farther than its own size, or it rests where a small push moves it away.
            var farthest = next.Max(Math.Abs);
            if (isSame && (farthest > lengthMm || next.Zip(place).Max(pair => Math.Abs(pair.First - pair.Second)) <= SmallestStep * farthest))
            {
                fault = SolidFault.LiftsOff;
                return null;
            }
            place = next;
            pushes = Pushes(place);
        }
        fault = SolidFault.NotEnded;
        return null;

        Spring[] Springs(double partOfBed) => [.. stops.Zip(pushes, (stop, push) => push ? stop.Spring : stop.Spring with { StiffnessNPerMm = partOfBed * stop.Spring.StiffnessNPerMm })];

        // A push below the rounding changes nothing.
        bool[] Pushes(double[] movements) => [.. stops.Zip(pushes, (stop, push) => !stop.PushesOnly
            || stop.Spring.StiffnessNPerMm * Along(movements, stop.Spring) is var force && (push ? force >= -smallestN : force > smallestN))];
    }

    private double Along(double[] movements, Spring spring) => Grid.NodesOf(spring.Point.Brick).Zip(Grid.Parts(spring.Point)).Sum(one => one.Second
        * new Vector3D(movements[3 * one.First], movements[3 * one.First + 1], movements[3 * one.First + 2]).Dot(spring.Direction));

    private void AddForce(double[] forces, SurfacePoint point, Vector3D force)
    {
        foreach (var (node, part) in Grid.NodesOf(point.Brick).Zip(Grid.Parts(point)))
            (forces[3 * node], forces[3 * node + 1], forces[3 * node + 2]) = (forces[3 * node] + part * force.X, forces[3 * node + 1] + part * force.Y, forces[3 * node + 2] + part * force.Z);
    }

    // The reason why nobody reads a stress in a full brick that touches a brick of a support, or null. The stress has no limit at the edge of a held face, and at the edge
    // of a pad when the material goes on past it. A smaller brick makes this zone smaller: a study of more than one grid keeps the zone of its largest bricks.
    // Null is no proof that a stress is right: StressStudy gives the stress and its error.
    public SolidFault? StressFault(int brick)
    {
        var around = Grid.NodesOf(brick).Concat(Grid.UnknownsOf(brick)).SelectMany(Grid.CopiesWith).ToHashSet();
        return Supports.SelectMany(support => support.Points).Any(point => around.Contains(point.Brick)) ? SolidFault.BesideASupport : null;
    }

    // Each direction that each point of each support stops. The bed of a support has one stiffness for each mm2.
    private Stop[] Stops() => [.. Supports.SelectMany((support, number) =>
    {
        var bed = SupportOverBrick * StiffnessMPa / support.Points.Select(point => Grid.SizeMm(point.Brick)).Select(size => Math.Min(size.X, Math.Min(size.Y, size.Z))).DefaultIfEmpty(1).Min();
        return support.Points.SelectMany((point, at) => (support.Kind == SupportKind.Fixed ? [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)] : new[] { point.Outward })
            .Select(direction => new Stop(number, at, new(point, direction, bed * point.AreaMm2), support.Kind != SupportKind.Fixed)));
    })];

    // The supports as springs, when each point of them holds.
    internal Spring[] Springs() => [.. Stops().Select(stop => stop.Spring)];

    private double[]? OwnMassN(IEnumerable<(Vector3D ForceN, Vector3D MomentNmm)> totals, Vector3D aboutMm)
    {
        var (force, moment) = totals.Aggregate((ForceN: new Vector3D(0, 0, 0), MomentNmm: new Vector3D(0, 0, 0)), (sum, total) => (sum.ForceN + total.ForceN, sum.MomentNmm + total.MomentNmm));
        return Free!.LoadsN(Grid, force, moment, aboutMm);
    }

    private IEnumerable<double> WeightN(double[] volumes) => volumes.SelectMany(volume => new[] { WeightNPerMm3.X * volume, WeightNPerMm3.Y * volume, WeightNPerMm3.Z * volume });

    // The work of the own mass: its weight, or its push on a free part. The forces of the loads and of the mass balance there, so the drift of the part has no work.
    internal double OwnMassWorkNmm(double[] movementsMm)
    {
        var middle = new Vector3D(0, 0, 0);
        var own = Free is null ? WeightNPerMm3 == default ? [] : WeightN(FreePart.Shares(Grid).Volumes) : OwnMassN(Loads.Select(load => load.Total(middle, 1)).Select(total => (total.ForceN, total.MomentNmm)), middle)!;
        return own.Zip(movementsMm).Sum(one => double.IsNaN(one.Second) ? 0 : one.First * one.Second);
    }

    private double[] NodeLoads()
    {
        var loads = new double[3 * Grid.NodeCount];
        foreach (var load in Loads)
            foreach (var (point, share) in load.Points.Zip(load.SharesN()))
                AddForce(loads, point, share);
        return loads;
    }

    // In a brick that a solid cuts, a face can be a ring or some strips, and then its spread says nothing. Grid.HasWholeFaces looks at it.
    private static bool IsOnePointOrLine(IReadOnlyList<SurfacePoint> points, bool isCut)
    {
        if (points.Count == 0)
            return true;
        foreach (var brick in isCut ? [] : points.GroupBy(point => point.Brick))
        {
            // The points that look the same way, within about 45 degrees, are one face. A round face has one group for each of its directions.
            var all = brick.ToList();
            if (!brick.Select(point => point.Outward).Distinct().All(outward => IsFilled(all.FindAll(other => other.Outward.Dot(outward) > SameWay))))
                return true;
        }
        return HeldSolid.Rank(SpreadOf(points), NarrowestSquared) < 2;
    }

    // True when the points stand for a face and not for some points or lines of it: their area is the one of a filled face with their spread. The number is 1 for
    // each rectangle, 1.15 for each triangle and 0.95 for a circle. It is 0 for a line, 3 for two edges of a square and 27 for three of its corners.
    private static bool IsFilled(List<SurfacePoint> face)
    {
        var (spread, area) = (SpreadOf(face), face.Sum(point => point.AreaMm2));
        var pairs = 0.0;
        foreach (var (row, column) in new[] { (0, 1), (0, 2), (1, 2) })
            pairs += spread[row, row] * spread[column, column] - spread[row, column] * spread[row, column];
        return 12 * Math.Sqrt(Math.Max(0, pairs)) / (area * area) is > 0.5 and < 2;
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
