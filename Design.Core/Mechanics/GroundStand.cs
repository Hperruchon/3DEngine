using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Values;

namespace Design.Core.Mechanics;

// The eight numbers of a run that decide if a machine stands. The limit of each one is in StandCase.
// Friction  with this friction, forces of the contacts exist that hold the machine. With each friction that is not lower, the same motion is valid (sheet, section 6.7).
// Inside    how far the load stays inside the border of the contacts, in m.
// Height    the lowest height over the floor of the bodies that do not stand on it, in m. It is at most the size of the machine.
// Move      how far a corner of a body that stands on the floor went, in m.
// Load      the lowest force of the floor on the machine, over its weight. Arms that go down faster and faster make it smaller.
// Size      the box around all the places of the machine in the whole motion, from corner to corner, in m.
// Growth    the energy of a small motion can become at most this many times larger, because the arms change the force of the floor, its place and the turning of the machine.
// Distance  the distance to the nearest other object, in m.
// Push      the push of the floor over the weight, at its largest.
internal readonly record struct StandNumbers(double Friction, double Inside, double Height, double Move, double Load, double Size, double Growth, double Distance, double Push);

// One run of a machine that stands: its numbers, and the largest change of each one between the last two step sizes.
internal sealed record StandRun(StandNumbers Numbers, StandNumbers Changes);

// ADR-0839 (row S7.21, TASK-1676; docs/design/sheets/sol-chocs-marche.md, sections 6.7 to 6.9): all that decides if a machine that stands on the floor is "good".
//
// State      the lowest state of the values of the motion, with the friction.
// Friction   the friction of the floor, with the lowest side and the highest side of all the bodies that stand on it.
// Bounce     the highest part of the push that comes back when the machine lands on the floor.
// MassRatio  the heaviest part over the lightest one. Points: the most contacts at one time.
// Runs       the first one has the middle of each value and the lowest friction. Then there are two for each value with a range: its low end and its high end. Null: in this
//            run, something slips, lands or leaves the floor, or the run has no numbers.
internal sealed record StandCase(ValueState State, LowHigh Friction, double Bounce, double MassRatio, int Points, IReadOnlyList<StandRun?> Runs)
{
    // How far the play in the joints of the legs lets the machine move, for each m of its size, and how far it moves in any case, in m.
    public (double Turn, double Way) Play { get; init; }

    public const string Stands = "the machine stands: nothing slips on the floor or leaves it, for each friction in the range and at both ends of each other value";
    public const string IsSupposed = "nothing slips, but a value of the machine or of the floor is supposed";
    public const string OutsideTested = "nothing slips, but the calculation is not tested for such a machine: a mass ratio above 100, a friction above 1.5, or more than 40 contacts";
    public const string RangeDecides = "nothing slips with the middle of each value, and at the end of a range the machine slips, or it has no answer";
    public const string NearSlip = "nothing slips, but the friction that the machine needs is too near to the lowest one of the floor";
    public const string NearBorder = "nothing slips, but the load comes too near to the border of the contacts: a small change can turn the machine over";
    public const string NearFloor = "nothing slips, but a body comes too near to the floor or to another object: a small change of the start can make them touch";
    public const string Moves = "nothing slips, but a body that stands on the floor does not stay at its place";

    // The inputs of the tests of this calculation (section 6.9). A shock has its own limit there, and a machine that stands has no shock.
    public const double MostRatio = 100, MostPoints = 40;
    public const double MostFriction = 1.5;
    public const double MostShock = 4.43;

    // A friction that a person did not write or measure for this floor needs this much more. The room to a limit is more than ten times the error of the calculation.
    private const double PublishedMargin = 1.2;

    public static double LowestOf(LowHigh friction) => friction.Low!.Value / (friction.State is ValueState.Typed or ValueState.Measured ? 1 : PublishedMargin);
    public const double Errors = 10;

    // Nobody calculated what is between the two ends of a range, or two values that change together. So all the changes add up, and they count two times.
    private const double Curve = 2;

    // A start that is higher comes down again and rocks the machine. Growth is a limit from a simple picture of this motion, so the energy counts two times.
    private const double Rocking = 2;

    // A larger growth than this is not calculated, and never "good".
    public const double MostGrowth = 20;

    // In m.
    private const double MostMove = 1e-4;

    public (Verdict Word, string Reason) Judge()
    {
        if (State <= ValueState.Unconfirmed || Friction.State <= ValueState.Unconfirmed)
            return (Verdict.NotVerified, MotionGround.UnknownFriction);
        if (State == ValueState.Supposed || Friction.State == ValueState.Supposed)
            return (Verdict.Depends, IsSupposed);
        if (!(MassRatio <= MostRatio && Points <= MostPoints && Friction is { Low: >= 0, High: <= MostFriction }))
            return (Verdict.Depends, OutsideTested);
        if (Runs.Count % 2 == 0 || Runs.Any(run => run is null))
            return (Verdict.Depends, RangeDecides);
        var lowest = LowestOf(Friction);
        var (friction, size) = (Worst(all => all.Friction, 1), Worst(all => all.Size, 1));

        // The machine can stand at each place that the play of its legs permits, and it can fall from one to the other.
        var play = Play.Turn * size + Play.Way;
        var inside = Math.Max(0, Worst(all => all.Inside, -1) - play);

        // The force of the floor can lean by this friction, so its way to the border is shorter than the one on the floor. The size is the largest one of the motion.
        var (way, load) = (inside / Math.Sqrt(1 + friction * friction), Worst(all => all.Load, -1));
        var lean = GroundScene.Lean(size) + play;
        var growth = Worst(all => all.Growth, 1);
        var energy = load > 0 && growth < MostGrowth ? Rocking * lean / load : double.PositiveInfinity;
        var start = energy * growth;

        // The friction takes this energy, and all that the arms add to it, while the machine slides. In the air it takes nothing: each jump goes further, and the bounces add up.
        var slide = energy * (1 + growth * (growth - 1)) * (1 / (Friction.Low!.Value - friction) + 4 * friction / (1 - Bounce * Bounce));
        var rocks = lean + start * way / Lift(way, size);
        return !(friction < lowest) ? (Verdict.Depends, NearSlip)
            : !(Lift(way, size) > start) ? (Verdict.Depends, NearBorder)
            : !(Bounce < 1 && slide < size) ? (Verdict.Depends, NearSlip)
            : !(Worst(all => all.Height, -1) > rocks && Worst(all => all.Distance, -1) > rocks + slide * (1 + 2 * size / way)) ? (Verdict.Depends, NearFloor)
            : !(Worst(all => all.Move, 1) < MostMove) ? (Verdict.Depends, Moves) : (Verdict.Good, Stands);
    }

    // A machine that slides can also turn on the floor: the mean of its contacts, at least "way" from the load, slides this far, and its far end goes further.
    // To turn over its border, the machine must lift its mass centre by this much, and the centre is not higher than the size. A start with less energy cannot do it. It can rock the machine:
    // the turn is at most start * way / (Lift * size), so no place moves by more than start * way / Lift.
    private static double Lift(double way, double size) => Math.Sqrt(way * way + size * size) - size;

    // The highest value (side 1) or the lowest one (side -1) that a number can have: the errors, and all the changes of the values with a range at the same time.
    public double Worst(Func<StandNumbers, double> number, int side)
    {
        var (middle, sum) = (number(Runs[0]!.Numbers), 0.0);
        for (var end = 1; end < Runs.Count; end += 2)
            sum += Math.Max(Change(Runs[end]!), Change(Runs[end + 1]!));
        var worst = side * middle + Errors * number(Runs[0]!.Changes) + Curve * sum;
        foreach (var run in Runs)
            worst = Math.Max(worst, side * number(run!.Numbers) + Errors * number(run.Changes));
        return side * worst;

        double Change(StandRun run) => Math.Abs(number(run.Numbers) - middle) + number(run.Changes);
    }
}

// What a look at one motion sees of the feet and of the shocks. A run that starts again has a new list of numbers, and its shocks start again too.
// IsOnLegs: joints with motors are between the feet, so nobody knows how the feet divide the load.
internal sealed class GroundWatch(Vector3D normal, double weight, bool isOnLegs)
{
    // A turning effort that is this small part of the weight, at 1 m, is a rounding of the calculation.
    private const double NoTurn = 1e-9;

    private readonly List<(double Low, double High)> shocks = [];
    private double[]? run;

    // Nothing slipped, landed or left the floor in a run of this motion, and only the floor touches.
    public bool IsStill { get; private set; } = true;

    public int MostPoints { get; private set; }

    // The pairs of the floor and a body that touched.
    public HashSet<int> Touched { get; } = [];

    // Two bodies of the machine touch, and nobody knows their friction.
    public bool HasUnknownPair { get; set; }

    // For each joint of a leg, how far its feet touch the floor from its axis, in m.
    public Dictionary<int, double> Reach { get; } = [];

    // The hardest shock of the motion, in N. High is infinity when nobody knows it. Null: no shock.
    public (double Low, double High)? Shock => shocks.Where(shock => shock.High > 0).ToList() is { Count: > 0 } all ? (all.Min(shock => shock.Low), all.Max(shock => shock.High)) : null;

    public bool IsNewRun(double[] numbers)
    {
        if (ReferenceEquals(run, numbers))
            return false;
        run = numbers;
        shocks.Add(default);
        return true;
    }

    // The fastest shock on the floor of each run, in m/s, and one landing or more, also a slow one.
    public double Fastest { get; set; }
    public bool HasLanding { get; private set; }

    public void Hits(double low, double high) => shocks[^1] = (Math.Max(shocks[^1].Low, low), Math.Max(shocks[^1].High, high));

    // The friction that the pushes need, how far the load is inside the border, and the whole force over the weight. No contact: the machine does not stand.
    public (double Friction, double Inside, double Load, double Push, Vector3D Centre) Feet(GroundPiece piece, Func<int, bool> isFloor)
    {
        var closed = piece.End.Contacts.Index().Where(contact => contact.Item.IsClosed).ToList();
        IsStill &= !piece.HasSlip && !piece.IsLanding && closed.Count > 0 && closed.All(contact => isFloor(contact.Index) && !contact.Item.IsFlat) && !piece.End.Contacts.Any(contact => contact.IsLeaving);
        MostPoints = Math.Max(MostPoints, closed.Count);
        HasLanding |= piece.IsLanding;
        var (load, along, centre) = (0.0, default(Vector3D), default(Vector3D));
        foreach (var (_, contact) in closed)
        {
            var push = contact.Force.Dot(normal);
            load += push;
            along += contact.Force - normal * push;
            centre += contact.Place * push;
        }

        if (!(load > 0))
            return (double.MaxValue, 0, 0, 0, default);
        centre *= 1 / load;
        if (!IsStill)
            return (double.MaxValue, Inside([.. closed.Select(contact => contact.Item.Place)], centre), 0, 0, default);

        // Many forces of the contacts of one rigid piece hold it, and the solver gives one of them. This one is always the same: each contact takes the force along the floor in the ratio
        // of its push, and the turning effort around the load centre in the ratio of its push times its distance. On legs, the worst division has all the push at the nearest distance.
        var (turning, spread, far, near) = (0.0, 0.0, 0.0, double.PositiveInfinity);
        foreach (var (_, contact) in closed)
        {
            var arm = contact.Place - centre;
            arm -= normal * arm.Dot(normal);
            turning += normal.Dot(arm.Cross(contact.Force));
            spread += Math.Max(0, contact.Force.Dot(normal)) * arm.Dot(arm);
            (far, near) = (Math.Max(far, arm.Length()), Math.Min(near, arm.Dot(arm)));
        }

        spread = isOnLegs ? load * near : spread;

        var turned = Math.Abs(turning) <= NoTurn * weight ? 0 : spread > 0 ? Math.Abs(turning) * far / spread : double.MaxValue;
        return (along.Length() / load + turned, Inside([.. closed.Select(contact => contact.Item.Place)], centre), Math.Sqrt(load * load + along.Dot(along)) / weight, load / weight, centre);
    }

    // The growth in one step. The energy that a small rocking or a small jump has in the push of the floor changes at most as this push and its distance to each side of the border. The
    // energy of its speed changes at most as the speed that the places of the machine get when it turns around the border. Moved: how far the mass moved in this step, as a mean square, in m.
    public double Grows((double Friction, double Inside, double Load, double Push, Vector3D Centre) feet, double moved, bool isNew)
    {
        var from = isNew ? feet with { Load = 1 } : lastFeet;
        lastFeet = feet;
        var way = Math.Min(from.Inside / Math.Sqrt(1 + from.Friction * from.Friction), feet.Inside / Math.Sqrt(1 + feet.Friction * feet.Friction));
        if (!(way > 0 && from.Load > 0))
            return double.MaxValue;
        var turns = 1 + moved / way;
        return Math.Max(1, feet.Load / from.Load * (1 + (feet.Centre - from.Centre).Length() / way)) * turns * turns;
    }

    private (double Friction, double Inside, double Load, double Push, Vector3D Centre) lastFeet;

    // The distance from the place to the nearest side of the border around the points. Points on one line, or fewer than three, have no inside: 0.
    public double Inside(IReadOnlyList<Vector3D> points, Vector3D place)
    {
        var least = double.PositiveInfinity;
        foreach (var (at, from) in points.Index())
            foreach (var to in points.Skip(at + 1))
            {
                var side = normal.Cross(to - from);
                if (!(side.Length() > SamePlace))
                    continue;
                side = side.Unit();
                var ways = points.Select(point => side.Dot(point - from)).ToList();
                if (ways.All(way => way >= -SamePlace))
                    least = Math.Min(least, side.Dot(place - from));
                if (ways.All(way => way <= SamePlace))
                    least = Math.Min(least, side.Dot(from - place));
            }

        return double.IsPositiveInfinity(least) ? 0 : Math.Max(0, least);
    }

    // In m: two points that are nearer than this are one point.
    private const double SamePlace = 1e-9;
}
