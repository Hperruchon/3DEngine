using Design.Contracts.Geometry;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Mechanics;

// One body of the machine. The shape and the corners of its box are at the place of the project, in m.
// Young and Contraction are the stiffness of its material, in Pa, and how much it becomes thinner when it is pulled: the highest side of each one.
internal sealed record GroundBody(Guid Id, RealShape Shape, Vector3D[] Corners, FloorContact Contact, LowHigh? Young, LowHigh? Contraction);

// What one run saw. StartsBelow: there was no run, because a body starts in the floor.
// Close       the bodies that stand still and that the machine can touch.
// OtherSide   a body that stood on the floor touches it with another side. The words "falls" and "does not fall" say nothing of it.
// Last        the last look at a body that comes down to the floor for the first time: the instant, its gap in m and its speed in m/s.
internal sealed record GroundLook(
    SettledMotion Motion, bool StartsBelow, bool HasUnknown, IReadOnlyList<Guid> Close, bool OtherSide, (double Time, double Gap, double Speed)? Last, ValueState Status, UnknownPair? Unknown)
{
    // What the look saw of the feet and of the shocks. Null: there was no run.
    public GroundWatch? Watch { get; init; }

    // The motion of the middle run, for the window.
    public FloorLog? Log { get; init; }
}

// ADR-0829 (row S7.19, TASK-1662; docs/design/sheets/sol-chocs-marche.md, sections 3, 5 and 6.8): one machine with its floor, for each of its runs. It does not change after its
// construction, so runs can use it at the same time. Each run makes its own step and keeps what it saw for itself.
internal sealed class GroundScene
{
    // The numbers of a run: the tilt, the distance at the end, the slip of each body, the distance of each motor to its order, and 1 when a body falls.
    public const int FirstSlip = 2;

    // A body that is not higher than this at the start stands on the floor. One that is higher than Clear does not. Between the two, nobody knows. In m.
    private const double Stands = 1e-4;
    private const double Clear = 2e-3;

    // A start is at most this much higher, in m, and turns at most this much around each of two axes of the floor, in rad.
    private const double MostLift = 1e-4;
    private const double MostTurn = 0.1 * SineCosine.Degree;

    // A body that touches the floor at a place that was this high at the start is on another side. A wheel is when its axle turns away by 30 degrees or more from its first angle.
    private const double OtherPlace = 1e-3;
    private const double OtherAxle = 0.5;

    // A body falls when it is this near to the floor, in m, and only a stop with ten times the weight or more would keep it away.
    private const double AtFloor = 1e-4;
    private const double LargestStop = 10 * 9.81;
    private const int MostLooks = 8;
    private const int Looks = 16;
    private const double LongestLook = 0.01;

    // In m: a start that is lower than this is in the floor. Two boxes nearer than Near can touch.
    private const double Below = 1e-6;
    private const double Near = 1e-3;

    // The distance to the limit that decides the word is not known, because nothing gives a limit. So each number settles to this, in m and in rad.
    private const double Length = 1e-3;
    private const double Turn = 0.5 * SineCosine.Degree;

    // The numbers of StandNumbers settle to this.
    private static readonly double[] StandMargins = [0.01, 1e-4, 1e-4, 1e-4, 0.01, Length, 0.05, Length, 0.01];

    // In m: the centre of a ball is the mass centre.
    private const double Centred = 1e-6;

    // In m: the distance to another object when there is none.
    private const double Far = 1000;

    private readonly Machine machine;
    private readonly MotionOrders orders;
    private readonly IReadOnlyList<GroundBody> bodies;
    private readonly IReadOnlyList<GroundDrive> moved;
    private readonly IReadOnlyList<(Guid Id, (Vector3D Low, Vector3D High)? Box)> others;
    private readonly Vector3D point;
    private readonly Vector3D normal;
    private readonly bool isFree;

    // The ground of a held machine is its part 0. A free machine has no such part: its first body is part 0.
    private readonly int first;
    private readonly Vector3D[] centres;
    private readonly LinkedJoint[] links;
    private readonly TouchingPart[] parts;
    private readonly (int First, int Second, LowHigh Friction, LowHigh? Bounce)[] pairs;

    // The masses, the springs and the motors that have a range. Each one has its first number of a run, after those of the pairs.
    private readonly int[] ranged;
    private readonly int springsAt;
    private readonly int motorsAt;
    private readonly double[] middles;
    private readonly double shortest;
    private readonly double[] margins;
    private readonly BodyMotion[] places;
    private readonly double[] heights;

    // A body that does not stand on the floor at the start, and that the orders of its motors do not bring down to it. Only such a body can fall.
    private readonly bool[] hangs;

    private readonly double weight;

    // The joints with a motor between the first body and a body that stands on the floor, by their places in the list of the machine.
    private readonly HashSet<int> legs;

    public GroundScene(Machine machine, bool isFree, MotionOrders orders, IReadOnlyList<GroundBody> bodies, IReadOnlyList<(int First, int Second, LowHigh Friction)> between, IReadOnlyList<GroundDrive> moved,
        IReadOnlyList<(Guid Id, (Vector3D Low, Vector3D High)? Box)> others, Vector3D point, Vector3D normal)
    {
        (this.machine, this.isFree, this.orders, this.bodies, this.moved, this.others, this.point, this.normal) = (machine, isFree, orders, bodies, moved, others, point, normal);
        first = isFree ? 0 : 1;

        // The frame of each body is at its mass centre, as the ground solver needs it.
        centres = [default, .. machine.Parts.Skip(1).Select(part => part.Value!.Value.Centre)];
        ranged = [.. machine.Parts.Index().Where(part => part.Index > 0 && part.Item.Low != part.Item.High).Select(part => part.Index)];
        springsAt = 3 + 2 * (bodies.Count + between.Count) + ranged.Length;
        motorsAt = springsAt + 2 * machine.Springs.Count;
        middles = [.. Enumerable.Repeat(0.5, motorsAt + GroundDrive.Sides * moved.Count)];
        links = [.. machine.Joints.Skip(1 - first).Select(joint => joint.Link).Select(link => link with
        {
            Parent = link.Parent - 1 + first,
            Child = link.Child - 1 + first,
            InParent = link.InParent with { Position = link.InParent.Position - centres[link.Parent] },
            InChild = link.InChild with { Position = link.InChild.Position - centres[link.Child] },
        })];
        parts = [new(MotionGround.Line, null, SolidShape.Plane(point, normal)), .. bodies.Select((body, index) => new TouchingPart(body.Id.ToString(), new(0, index + first), body.Shape.Shape!.From(centres[index + 1])))];

        // The held bodies stand still, so the floor does not move them.
        pairs = [.. bodies.Select((body, index) => (0, index + 1, body.Contact.Slide, (LowHigh?)body.Contact.Bounce)).Where(pair => isFree || machine.Parts[pair.Item2].Moves),
            .. between.Select(pair => (pair.First, pair.Second, pair.Friction, (LowHigh?)null))];
        shortest = orders.Joints.Values.Select(order => order.Instants.Append(0).Append(orders.End).Distinct().Order().ToList()).SelectMany(times => times.Zip(times.Skip(1), (one, next) => next - one))
            .Where(time => time > 1e-9).Append(orders.End).Min();
        margins = [Turn, Length, .. bodies.Select(_ => Length), .. moved.Select(drive => JointKinds.Of(machine.Joints[drive.Joint].Link.Kind, @fixed: Length, pivot: Turn, slider: Length)), 0.5];

        weight = machine.Parts.Skip(1).Sum(part => (part.High ?? part.Value)!.Value.Mass) * machine.Gravity.Length();

        var step = StepOf(Middles, new(centres[1], new(1, 0, 0, 0)), middles);
        var at = step.Bodies(StartOf(step))[0];
        (places, heights) = ([.. at.Skip(first)], Heights(at));
        var lowest = LowestOfOrders(step);
        hangs = [.. heights.Select((height, body) => height > Clear && lowest[body] > Clear)];
        legs = [.. moved.Select(drive => drive.Joint).Where(joint => machine.Carried(joint).Any(part => heights[part - 1] <= Stands))];
    }

    // A body of a machine that nobody holds stands on the floor, and another one can come to it.
    public bool CanFall => isFree && heights.Any(height => height <= Stands) && heights.Where((height, body) => hangs[body] || height is > Stands and <= Clear).Any();

    public bool HasUnknownFriction => pairs.Any(pair => !IsKnown(pair.Friction));

    // How many numbers from 0 to 1 a run of Word takes: the height, two turns, the friction and the bounce of each pair, each mass with a range, two for each spring and those of each motor.
    public int Numbers => middles.Length;

    // The start of a run, from its numbers: how much higher it is, in m, and its turns around two axes of the floor, in rad.
    public static (double Lift, double One, double Two) Change(IReadOnlyList<double> numbers) => (MostLift * numbers[0], MostTurn * (2 * numbers[1] - 1), MostTurn * (2 * numbers[2] - 1));

    // No place of a machine of this size, in m, moves by more than this at such a start: it is higher, and it turns around its lowest corner by the two turns together.
    public static double Lean(double size) => MostLift + Math.Sqrt(2) * MostTurn * size;

    // The state of the values that a run of Word uses: a bounce that nobody knows is supposed to be in its range.
    public ValueState StateOf(ValueState middle) => (ValueState)Math.Min((int)middle, (int)(pairs.Any(pair => pair.First == 0 && !IsKnown(pair.Bounce)) ? ValueState.Supposed : middle));

    // The middle of each value. A friction that nobody knows is marked, and a bounce that nobody knows gives no answer.
    public GroundLook Middle(CancellationToken stop, Action<double> tell, int slice) => Look(StepOf(Middles, new(centres[1], new(1, 0, 0, 0)), middles), orders.End, stop, tell, slice,
        log: new(point, normal, [.. centres.Skip(1)], orders.End, [.. moved.Select(drive => (EffortOf(drive.Joint), drive.Motor!(new double[GroundDrive.Sides]).Line.Stall))]));

    // Where a state has the effort of the motor of a joint: after the friction of this joint, and after the two efforts of each moving joint before it.
    private int EffortOf(int joint) => 2 * machine.Joints.Take(joint).Count(other => JointKinds.Of(other.Link.Kind, @fixed: false, pivot: true, slider: true)) + 1;

    // One of the 60 runs: "refused" when a body falls, "good" when none does, and another word when the run does not say it.
    public Verdict Word(IReadOnlyList<double> numbers, CancellationToken stop, int slice)
    {
        var values = pairs.Select((pair, index) => new TouchingPair(pair.First, pair.Second, In(pair.Friction, 1, numbers[3 + 2 * index]), State(pair.Friction),
            IsKnown(pair.Bounce) || pair.First == 0 ? In(pair.Bounce!, 0.9, numbers[4 + 2 * index]) : null)).ToArray();

        var (step, look) = LookFrom(values, numbers, stop, slice);
        if (look.StartsBelow || look.HasUnknown || look.Close.Count > 0)
            return Verdict.NotVerified;
        if (look.Motion.Numbers is { } all)
            return all[^1] > 0.5 ? Verdict.Refused : look.OtherSide ? Verdict.Depends : Verdict.Good;
        return look is { OtherSide: false, Last: { } last } && Falls(step, last, stop, slice) ? Verdict.Refused : GroundRun.WordWithout(look.Motion.Fault!.Value);
    }

    // One run from another start. Two axes in the floor, and a turn around each one. The lowest point goes to its new height.
    private (SolidStep Step, GroundLook Look) LookFrom(TouchingPair[] values, IReadOnlyList<double> numbers, CancellationToken stop, int slice, double? room = null)
    {
        var (lift, first, second) = Change(numbers);
        var one = normal.Cross(Math.Abs(normal.X) < 0.5 ? new Vector3D(1, 0, 0) : new Vector3D(0, 1, 0)).Unit();
        var half = (one * first + normal.Cross(one) * second) * 0.5;
        var size = Math.Sqrt(1 + half.Dot(half));
        var turn = new UnitQuaternion(1 / size, half.X / size, half.Y / size, half.Z / size);
        var step = StepOf(values, new(centres[1], turn), numbers);
        var lowest = Heights(step.Bodies(StartOf(step))[0]).Min();
        step = StepOf(values, new(centres[1] + normal * (lift - lowest), turn), numbers);

        var look = Look(step, orders.End, stop, null, slice, room is { } part ? [part, Length, Length, Length] : null, room);
        stop.ThrowIfCancellationRequested();
        return (step, look);
    }

    // ADR-0849 (row S7.23; sheet, sections 6.7 to 6.9): a rigid machine that starts on the floor and slides or lands. True: it moves by less than the gap, nothing falls or comes to another object,
    // and it ends on its feet, for each friction, bounce and order of the shocks, at both ends of each other value and from 60 other starts.
    // The motors stay out: nobody calculates their rated effort for a machine that moves on the floor, and it can change the motion.
    public bool Walks(double gap, CancellationToken stop, int slice, int workers)
    {
        var floor = pairs.Where(pair => pair.First == 0 && !hangs[pair.Second - 1]).ToList();
        if (!(gap > 0) || !isFree || machine.Joints.Skip(1).Any(joint => JointKinds.Of(joint.Link.Kind, @fixed: false, pivot: true, slider: true)) || machine.Springs.Count > 0 || !heights.Any(height => height <= Stands)
            || MassRatio > StandCase.MostRatio
            || floor.Any(pair => pair.Friction is not { State: > ValueState.Supposed, Low: >= 0, High: <= StandCase.MostFriction } || pair.Bounce is not { State: > ValueState.Supposed, Low: not null, High: not null }))
            return false;

        // One bounce for the whole floor: two different ones are a range, and a range with a landing is never "good" (BounceRuns).
        var bounces = new LowHigh(floor.Min(pair => pair.Bounce!.Low), null, floor.Max(pair => pair.Bounce!.High), floor.Min(pair => pair.Bounce!.State));
        return BounceRuns.Of(bounces, AllRuns) == Verdict.Good;

        (Verdict Word, bool HasShock) AllRuns(double bounce)
        {
            // The ends of the height, of the two turns, of each friction and of each other value alone, and all the frictions together. Then 60 starts with each value in its range.
            var frictions = pairs.Index().Where(pair => pair.Item.First == 0).Select(pair => 3 + 2 * pair.Index).ToList();
            int[][] ends = [[0], [1], [2], [.. frictions], .. frictions.Select(at => new[] { at }), .. HasRange().Select(at => new[] { at })];
            // The middle run settles to a part of 1 mm. The other ones settle to the same part of the room that this run leaves in the gap.
            var middle = WalkFrom(middles, bounce, stop, slice, Length);
            if (middle.Rooms is not [> Length and var room, ..])
                return (Verdict.Depends, middle.HasLanding);
            var runs = ParallelRuns.Of(2 * ends.Length, workers, number =>
            {
                double[] numbers = [.. middles];
                foreach (var at in ends[number / 2])
                    numbers[at] = number % 2;
                return WalkFrom(numbers, bounce, stop, slice, room);
            }).Append(middle).ToList();
            if (runs.All(run => run.Rooms is not null))
                RepeatedRuns.Of(MotionGround.Seed, Numbers, ValueState.Typed, workers, numbers =>
                {
                    var run = WalkFrom(numbers, bounce, stop, slice, room);
                    lock (runs)
                        runs.Add(run);
                    return Verdict.Good;
                });

            // The room to each limit must be larger than ten times its change with the step and with the order of the shocks, and than all that the values change. The order of the runs decides nothing.
            var isGood = runs.All(run => run.Rooms is not null) && Enumerable.Range(0, runs[0].Rooms!.Length).All(at =>
                runs.Min(run => run.Rooms![at]) is var least && least - StandCase.Errors * runs.Max(run => run.Changes[at]) - (runs.Max(run => run.Rooms![at]) - least) > 0);
            return (isGood ? Verdict.Good : Verdict.Depends, runs.Any(run => run.HasLanding));
        }

        // The room to each limit, in m: the gap of the motion, the floor below the bodies that start above it, the other objects, and the border of the contacts at the end.
        (double[]? Rooms, double[] Changes, bool HasLanding) WalkFrom(IReadOnlyList<double> numbers, double bounce, CancellationToken stop, int slice, double room)
        {
            TouchingPair[] values = [.. Middles.Select((pair, index) => pair.First != 0 ? pair
                : pair with { Friction = IsKnown(pairs[index].Friction) ? In(new(StandCase.LowestOf(pairs[index].Friction), null, pairs[index].Friction.High, pairs[index].Friction.State), 1, numbers[3 + 2 * index]) : pair.Friction, Bounce = bounce })];
            var look = LookFrom(values, numbers, stop, slice, room).Look;
            var isSeen = look is { StartsBelow: false, HasUnknown: false, Close.Count: 0, OtherSide: false, Status: > ValueState.Supposed, Watch: { HasUnknownPair: false, Fastest: <= StandCase.MostShock, MostPoints: <= (int)StandCase.MostPoints } };
            return (isSeen && look.Motion.Numbers is { } all && all[margins.Length - 1] < 0.5 ? Of(all, gap) : null, Of(look.Motion.Changes, 0), look.Watch is not { HasLanding: false });
        }

        // The way of each corner counts too: in the air nothing slips, and a high body that turns moves far at its top.
        double[] Of(IReadOnlyList<double> all, double limit)
        {
            var way = all.Skip(FirstSlip).Take(bodies.Count).Append(all.Count > margins.Length ? all[margins.Length] : 0).Max();
            return [limit > 0 ? limit - way : way, .. all.Skip(margins.Length + 1)];
        }
    }

    private double MassRatio => machine.Parts.Skip(1).SelectMany(part => new[] { part.Low, part.Value, part.High }).OfType<BodyMass>().Select(mass => mass.Mass).ToList() is var masses ? masses.Max() / masses.Min() : 1;

    // Only this machine can be "good" on the floor: nobody holds it, and a motor holds each joint that moves. Its first body stands still, so the efforts of the motors are the ones of a
    // machine that is held there (ADR-0839), and a motor of a leg also carries the machine (ADR-0843). Nobody calculates what a leg gives to the motor of another joint.
    public bool CanStand(bool hasFreeJoint)
        => isFree && !hasFreeJoint && heights.Any(height => height <= Stands) && !machine.Transmissions.Any(item => item.Driver != item.Driven && (legs.Contains(item.Driver) || legs.Contains(item.Driven)));

    // Sheet 6.7: with the lowest friction, then only if something slips there, with the highest one that was tested. Friction is the one with which nothing slips (null: not found).
    // Legs: the highest effort that the floor can give to the motor of each leg, in N.m or N.
    public (Verdict Word, string Reason, double? Friction, IReadOnlyDictionary<int, double> Legs) Stand(CancellationToken stop, int slice, int workers)
    {
        var floor = pairs.Where(pair => pair.First == 0 && heights[pair.Second - 1] <= Stands).Select(pair => pair.Friction).ToList();
        var range = new LowHigh(floor.Min(value => value.Low ?? 0), null, floor.Max(value => value.High ?? value.Value ?? double.PositiveInfinity), floor.Min(value => value.State));
        var (reason, enough) = (Slips, (double?)null);
        Dictionary<int, double> efforts = [];
        var lowest = IsKnown(range) ? range.Low!.Value : 0;
        var word = FrictionRuns.Of(lowest < StandCase.MostFriction ? [lowest, StandCase.MostFriction] : [lowest], range.State, friction =>
        {
            var (first, look) = StandWith(middles, friction, stop, slice);
            if (first is null)
                return (Verdict.Depends, true);
            enough = first.Numbers.Friction;
            if (friction > lowest || !IsKnown(range))
                return (Verdict.Depends, false);

            // Both ends of each value with a range, one after the other. The other values stay at their middle.
            var ends = HasRange().SelectMany(at => new[] { (at, 0.0), (at, 1.0) }).ToList();
            var runs = ParallelRuns.Of(ends.Count, workers, number =>
            {
                double[] numbers = [.. middles];
                numbers[ends[number].Item1] = ends[number].Item2;
                return StandWith(numbers, friction, stop, slice).Run;
            });
            var stand = new StandCase(look.Status, range, pairs.Where(pair => pair.First == 0).Max(pair => IsKnown(pair.Bounce) ? pair.Bounce!.High ?? 1 : 0.9), MassRatio, look.Watch!.MostPoints, [first, .. runs])
            {
                Play = (moved.Where(drive => legs.Contains(drive.Joint) && IsPivot(drive.Joint)).Sum(drive => drive.Play), moved.Where(drive => legs.Contains(drive.Joint) && !IsPivot(drive.Joint)).Sum(drive => drive.Play)),
            };
            (var found, reason) = stand.Judge();
            if (found != Verdict.Good)
                return (found, false);

            // One leg can carry all the push of the floor, and the friction at this foot leans the force: nobody knows how rigid feet divide the load.
            var push = stand.Worst(all => all.Push, 1) * weight * Math.Sqrt(1 + StandCase.MostFriction * StandCase.MostFriction);
            foreach (var joint in legs)
                efforts[joint] = push * (IsPivot(joint) ? look.Watch!.Reach[joint] + Length : 1);
            return (found, false);
        }).Word;
        return (word, reason, enough, efforts);
    }

    // The motion with each friction of the floor, with the middle of each other value. A friction that is not known or that is supposed is between 0 and 1. Null: one friction only, or two bodies
    // with no known friction between them touch.
    public GroundFrictions? Frictions(IReadOnlySet<int> touched, double? gap, CancellationToken stop, int slice, int workers)
    {
        // Only the bodies that touch the floor count. Another friction can bring another body to it, and then its range counts too.
        var (own, all) = (touched, new HashSet<int>(touched));
        if (own.Count == 0)
            return null;
        var floor = own.Select(pair => pairs[pair].Friction).ToList();
        var isSure = floor.All(value => value is { State: > ValueState.Supposed, Low: not null, High: not null });
        var (low, high) = isSure ? (floor.Min(value => value.Low!.Value), floor.Max(value => value.High!.Value)) : (0, GroundFrictions.Highest);
        var hasUnknown = false;
        var found = high - low > 1e-9 ? GroundFrictions.Of(low, high, gap, Run, workers) : null;
        return hasUnknown ? null : all.Count > own.Count ? Frictions(all, gap, stop, slice, workers) : found;

        FrictionLook Run(double friction)
        {
            var look = Look(StepOf([.. Middles.Select(pair => pair.First == 0 ? pair with { Friction = friction } : pair)], new(centres[1], new(1, 0, 0, 0)), middles), orders.End, stop, null, slice);
            stop.ThrowIfCancellationRequested();
            if (look is { Watch.HasUnknownPair: true })
                Volatile.Write(ref hasUnknown, true);
            lock (all)
                all.UnionWith(look.Watch?.Touched ?? []);
            var numbers = look is { StartsBelow: false, Close.Count: 0, OtherSide: false } ? look.Motion.Numbers : null;
            return new(friction, numbers is null || CanFall && numbers[margins.Length - 1] > 0.5 ? null : numbers.Skip(FirstSlip).Take(bodies.Count).Max(), look is { Watch.IsStill: true }, [.. (numbers ?? []).Skip(FirstSlip + bodies.Count).Take(moved.Count)]);
        }
    }

    private bool IsPivot(int joint) => JointKinds.Of(machine.Joints[joint].Link.Kind, @fixed: false, pivot: true, slider: false);

    // The distance from the axis of the joint to the farthest place where the bodies that it carries touch the floor, in m.
    private double ReachOf(int joint, BodyMotion[] now, GroundState state)
    {
        var (link, carried) = (links[joint - 1 + first], machine.Carried(joint));
        var (from, axis) = (now[link.Parent].Position + now[link.Parent].Turn * link.InParent.Position, now[link.Parent].Turn * (link.InParent.Turn * new Vector3D(0, 0, 1)));
        return state.Contacts.Zip(state.Names!).Where(contact => contact.First.IsClosed && carried.Contains(pairs[contact.Second.Pair].Second)).Select(contact => (contact.First.Place - from).Cross(axis).Length())
            .Append(0).Max();
    }

    public const string Slips = "with the lowest friction of the floor, something slips or leaves the floor, or the calculation has no numbers";

    // The places of the numbers of a run, after the frictions and the bounces, that have two different ends.
    private IEnumerable<int> HasRange()
    {
        for (var at = springsAt - ranged.Length; at < middles.Length; at++)
        {
            if (at < springsAt)
                yield return at;
            else if (at < motorsAt)
            {
                var spring = machine.Springs[(at - springsAt) / 2];
                if (((at - springsAt) % 2 == 0 ? spring.Stiffness : spring.Damping) is { } value && value.Low != value.High)
                    yield return at;
            }
            else
            {
                var (motor, side) = (moved[(at - motorsAt) / GroundDrive.Sides].Motor!, (at - motorsAt) % GroundDrive.Sides);
                if (With(-1) != With(1))
                    yield return at;
                JointMotor With(double end) => motor([.. Enumerable.Range(0, GroundDrive.Sides).Select(own => own == side ? end : 0)]);
            }
        }
    }

    // One run of a machine that stands, with one friction for the whole floor. No run: something does not stand, or there are no numbers.
    private (StandRun? Run, GroundLook Look) StandWith(IReadOnlyList<double> numbers, double friction, CancellationToken stop, int slice)
    {
        // A machine that stands has no contact between two of its bodies, so the friction there decides nothing.
        TouchingPair[] values = [.. Middles.Select(pair => pair.First == 0 ? pair with { Friction = friction } : pair with { Status = ValueState.Standard })];
        var look = Look(StepOf(values, new(centres[1], new(1, 0, 0, 0)), numbers), orders.End, stop, null, slice, StandMargins);
        stop.ThrowIfCancellationRequested();
        var stands = look is { StartsBelow: false, Close.Count: 0, OtherSide: false, Watch.IsStill: true } && look.Motion.Numbers is { } all && all[margins.Length - 1] < 0.5;
        return (stands ? new(Of(look.Motion.Numbers!), Of(look.Motion.Changes)) : null, look);

        StandNumbers Of(IReadOnlyList<double> all) => new(all[margins.Length], all[margins.Length + 1], all[margins.Length + 2], all[margins.Length + 3], all[margins.Length + 4], all[margins.Length + 5],
            all[margins.Length + 6], all[margins.Length + 7], all[margins.Length + 8]);
    }

    // The shock of the fall can have no answer, and the fall has one: the run goes to an instant before the shock, and nearer to it at each look.
    private bool Falls(SolidStep step, (double Time, double Gap, double Speed) last, CancellationToken stop, int slice)
    {
        for (var look = 0; look < MostLooks; look++)
        {
            if (last.Gap <= AtFloor && last.Speed * last.Speed >= 2 * LargestStop * last.Gap)
                return true;
            if (!(last.Speed > 0) || last.Gap / last.Speed > LongestLook)
                return false;
            var next = Look(step, last.Time + 0.9 * last.Gap / last.Speed, stop, null, slice);
            stop.ThrowIfCancellationRequested();
            if (next is not { Motion.Numbers: not null, HasUnknown: false, OtherSide: false, Close.Count: 0, Last: { } now })
                return false;
            last = now;
        }

        return false;
    }

    private TouchingPair[] Middles => [.. pairs.Select(pair => new TouchingPair(pair.First, pair.Second, pair.Friction.Value ?? ((pair.Friction.Low ?? 0) + (pair.Friction.High ?? 1)) / 2, State(pair.Friction),
        IsKnown(pair.Bounce) ? pair.Bounce!.Value : null))];

    private static bool IsKnown(LowHigh? value) => value is { State: > ValueState.Unconfirmed };

    private static ValueState State(LowHigh friction) => IsKnown(friction) ? friction.State : ValueState.Supposed;

    private static double In(LowHigh value, double most, double part) => (value.Low ?? 0) + part * ((value.High ?? most) - (value.Low ?? 0));

    private SolidStep StepOf(TouchingPair[] values, (Vector3D Position, UnitQuaternion Turn) place, IReadOnlyList<double> numbers)
        => new([new(new([.. machine.Parts.Index().Skip(1 - first).Select(part => MassOf(part.Index, part.Item, numbers))], [.. links], 0,
            isFree ? new(place.Position, place.Turn) : new(default, new(1, 0, 0, 0)), machine.Gravity), isFree)], parts, values, [.. JointsOf(numbers)]);

    // A mass and its inertia change together, and its centre stays at the middle.
    private LinkedPart MassOf(int part, MachinePart from, IReadOnlyList<double> numbers)
    {
        var (value, at) = (from.Value!.Value, Array.IndexOf(ranged, part));
        var side = at < 0 ? 0 : 2 * numbers[springsAt - ranged.Length + at] - 1;
        if ((side < 0 ? from.Low : from.High) is { } end)
            value = value with { Mass = value.Mass + Math.Abs(side) * (end.Mass - value.Mass), Inertia = value.Inertia * (1 - Math.Abs(side)) + end.Inertia * Math.Abs(side) };
        return new(value with { Centre = default }, from.Status);
    }

    // Each joint that moves, with its stops, its springs and its motor. Two springs of one joint act as one.
    private IEnumerable<GroundJoint> JointsOf(IReadOnlyList<double> numbers)
    {
        foreach (var (index, joint) in machine.Joints.Index().Where(item => JointKinds.Of(item.Item.Link.Kind, @fixed: false, pivot: true, slider: true)))
        {
            var state = ValueState.Standard;
            var (stiffness, pull, damping) = (0.0, 0.0, 0.0);
            foreach (var (at, spring) in machine.Springs.Index().Where(item => item.Item.Joint == index))
            {
                var size = MotionCheck.Of(spring.Stiffness, 2 * numbers[springsAt + 2 * at] - 1);
                (stiffness, pull, damping) = (stiffness + size, pull + size * spring.FreePlace, damping + MotionCheck.Of(spring.Damping, 2 * numbers[springsAt + 2 * at + 1] - 1));
                state = Weakest(state, Weakest(spring.Stiffness!.State, IsKnown(spring.Damping) ? spring.Damping!.State : ValueState.Supposed));
            }

            var motor = moved.Index().Where(item => item.Item.Joint == index).Select(item => item.Item.Motor!([.. Enumerable.Range(motorsAt + GroundDrive.Sides * item.Index, GroundDrive.Sides).Select(at => 2 * numbers[at] - 1)]))
                .FirstOrDefault();
            yield return new(0, index - 1 + first, motor?.Side.Friction ?? 0, motor is null ? null
                : new(motor.Line.Stall, motor.Line.LastSpeed, time => motor.Order.Wanted(time, time)!.Value, 0, motor.Side.Forward, motor.Side.Back) { LargestAcceleration = motor.Order.LargestAcceleration },
                motor is null ? state : Weakest(state, motor.Status))
            {
                Low = joint.Low, High = joint.High, Rotor = motor?.Side.RotorInertia ?? 0, Stiffness = stiffness, Rest = stiffness > 0 ? pull / stiffness : 0, Damping = damping,
            };
        }
    }

    private static ValueState Weakest(ValueState one, ValueState two) => one < two ? one : two;

    private GroundState StartOf(SolidStep step, double time = 0) => step.Start([[.. machine.Joints.Skip(1 - first).Select((_, index) => WantedAt(index + 1 - first, time))]]);

    // How low the orders bring each body, in m, when the first body stays at its start. The largest change between two looks is taken off, for the way that nobody sees.
    private double[] LowestOfOrders(SolidStep step)
    {
        double[] times = [.. orders.Joints.Values.SelectMany(order => order.Instants).Append(0).Append(orders.End).Distinct().Order()];
        var (lowest, change, before) = (heights.ToArray(), new double[heights.Length], heights);
        foreach (var time in times.Zip(times.Skip(1)).SelectMany(pair => Enumerable.Range(1, Looks).Select(look => pair.First + (pair.Second - pair.First) * look / Looks)))
        {
            var now = Heights(step.Bodies(StartOf(step, time))[0]);
            for (var body = 0; body < now.Length; body++)
                (lowest[body], change[body]) = (Math.Min(lowest[body], now[body]), Math.Max(change[body], Math.Abs(now[body] - before[body])));
            before = now;
        }

        return [.. lowest.Zip(change, (low, most) => low - most)];
    }

    private double WantedAt(int joint, double time) => orders.Joints.TryGetValue(joint, out var order) ? order.Wanted(time, time)!.Value.Value : machine.Joints[joint].Now;

    // The height of the lowest point of each body over the floor, in m.
    private double[] Heights(IReadOnlyList<BodyMotion> places) => [.. places.Skip(first).Select((body, index) => parts[index + 1].Shape.Lowest(body.Turn.Inverse() * normal) + normal.Dot(body.Position - point))];

    private GroundLook Look(SolidStep step, double end, CancellationToken stop, Action<double>? tell, int slice, IReadOnlyList<double>? more = null, double? room = null, FloorLog? log = null)
    {
        var start = StartOf(step);
        BodyMotion[] atStart = [.. step.Bodies(start)[0].Skip(first)];
        if (Heights(step.Bodies(start)[0]).Where((height, body) => height < -Below && pairs.Any(pair => pair.First == 0 && pair.Second == body + 1)).Any())
            return new(new(null, [], 0, ValueState.Unknown, null), true, false, [], false, null, step.Status, null);

        // What one look at the motion cannot forget: a number of a later run does not take it away.
        var (hasUnknown, otherSide, largestStep) = (false, false, 0.0);
        var last = default((double Time, double Gap, double Speed)?);
        var swept = bodies.Select(body => (Low: body.Corners[0], High: body.Corners[0])).ToArray();
        var watch = new GroundWatch(normal, weight, legs.Count > 0);
        Sweep(atStart, 0);

        var run = GroundRun.Of(step, start, end, Math.Min(shortest, end), [.. margins.Select((margin, at) => at > 0 && at < FirstSlip + bodies.Count ? room ?? margin : margin), .. more ?? []], Read, stop, tell, slice);
        var near = Near + 2 * largestStep;
        return new(run, false, hasUnknown, [.. others.Where(other => other.Box is not { } box || swept.Any(own => IsNear(own, box, near))).Select(other => other.Id)], otherSide, last, step.Status, step.Unknown) { Watch = watch, Log = log };

        void Read(GroundPiece piece, double[] all)
        {
            var (now, time) = (piece.End, piece.End.Time - piece.Start.Time);
            BodyMotion[] before = [.. step.Bodies(piece.Start)[0].Skip(first)], after = [.. step.Bodies(now)[0].Skip(first)];
            if (piece.Start.Time <= 0)
                last = null;
            var (isNew, feet) = (watch.IsNewRun(all), watch.Feet(piece, contact => pairs[now.Names![contact].Pair].First == 0));
            if (piece is { IsLanding: true, IsFast: true })
                Hit(now, before);
            var up = after[0].Turn * normal;
            all[0] = Math.Max(all[0], MeasureCurve.Angle(up.Dot(normal), up.Cross(normal).Length()));
            all[1] = (after[0].Position - atStart[0].Position).Length();

            var (slips, closed) = (new double[bodies.Count], new List<(int Body, Vector3D Place)>());
            for (var at = 0; at < now.Contacts.Length; at++)
            {
                var (contact, pair) = (now.Contacts[at], pairs[now.Names![at].Pair]);
                if (!contact.IsClosed && !contact.IsLeaving)
                    continue;
                hasUnknown |= !IsKnown(pair.Friction);
                watch.HasUnknownPair |= pair.First != 0 && !IsKnown(pair.Friction);
                if (pair.First != 0)
                    continue;
                watch.Touched.Add(now.Names![at].Pair);
                var body = pair.Second - 1;
                if (hangs[body])
                    all[margins.Length - 1] = 1;
                else
                    otherSide |= heights[body] > Stands || bodies[body].Contact.Shape?.Radius is null && HeightAtStart(body, after[body], contact.Place) > OtherPlace;
                if (!contact.IsClosed)
                    continue;
                closed.Add((body, contact.Place));
                slips[body] = Math.Max(slips[body], (Along(before[body], contact.Place) + Along(after[body], contact.Place)) / 2);
            }

            log?.Read(piece, isNew, before, after, closed, slips);
            for (var body = 0; body < bodies.Count; body++)
            {
                all[FirstSlip + body] += slips[body] * time;
                otherSide |= bodies[body].Shape.Axle is { } axle && Math.Abs((after[body].Turn * axle).Dot(normal) - (places[body].Turn * axle).Dot(normal)) > OtherAxle;
            }

            if (isFree && all[margins.Length - 1] == 0 && time > 0)
                ComesDown(step.Bodies(piece.Start)[0], step.Bodies(now)[0], now.Time, time);
            Sweep(after, time);
            if (room is not null)
            {
                // The longest way of a corner of a body, the lowest height, the nearest object and the room at the border of the contacts at the end, in m.
                var own = all.AsSpan(margins.Length);
                own[0] = Math.Max(own[0], bodies.Index().Max(body => Moved(body.Index, after, atStart)));
                (own[1], own[2], own[3]) = (isNew ? LowestHeight(now) : Math.Min(own[1], LowestHeight(now)), isNew ? Nearest() : Math.Min(own[2], Nearest()), feet.Inside);
            }
            else if (more is not null)
                Stand(feet, all.AsSpan(margins.Length), now, before, after, isNew);

            for (var index = 0; index < moved.Count; index++)
                all[FirstSlip + bodies.Count + index] = Math.Max(all[FirstSlip + bodies.Count + index], Math.Abs(now.Groups[0].Values[moved[index].Joint - 1 + first] - WantedAt(moved[index].Joint, now.Time)));
        }

        // The longest way of a corner of the body, in m: a body that turns moves more at its far end than at its mass centre.
        double Moved(int body, BodyMotion[] to, BodyMotion[] from)
            => bodies[body].Corners.Max(corner => (to[body].Position + to[body].Turn * (corner - centres[body + 1]) - from[body].Position - from[body].Turn * (corner - centres[body + 1])).Length());

        // The nearest other object, and the lowest body that starts above the floor, in m.
        double Nearest() => others.Where(other => other.Box is not null).SelectMany(other => swept.Select(own => Distance(own, other.Box!.Value))).Append(Far).Min();
        double LowestHeight(GroundState state) => heights.Zip(Heights(step.Bodies(state)[0])).Where(body => body.First > Stands).Select(body => body.Second).Append(Far).Min();

        void Stand((double Friction, double Inside, double Load, double Push, Vector3D Centre) feet, Span<double> all, GroundState state, BodyMotion[] before, BodyMotion[] after, bool isNew)
        {
            var size = (High(swept.Select(own => own.High)) + High(swept.Select(own => own.Low * -1))).Length();
            var (distance, height) = (Nearest(), Math.Min(size, LowestHeight(state)));
            var move = bodies.Index().Where(body => body.Index == 0 || heights[body.Index] <= Stands).Max(body => Moved(body.Index, after, atStart));
            double[] masses = [.. bodies.Select((_, body) => machine.Parts[body + 1].Value!.Value.Mass)];
            var moved = Math.Sqrt(masses.Select((mass, body) => mass * Moved(body, after, before) * Moved(body, after, before)).Sum() / masses.Sum());
            (all[0], all[1], all[2], all[3]) = (Math.Max(all[0], feet.Friction), isNew ? feet.Inside : Math.Min(all[1], feet.Inside), isNew ? height : Math.Min(all[2], height), Math.Max(all[3], move));
            (all[4], all[5]) = (isNew ? feet.Load : Math.Min(all[4], feet.Load), Math.Max(all[5], size));
            (all[6], all[7]) = (Math.Min(StandCase.MostGrowth, (isNew ? 1 : all[6]) * watch.Grows(feet, moved, isNew)), isNew ? distance : Math.Min(all[7], distance));
            all[8] = Math.Max(all[8], feet.Push);
            foreach (var joint in legs)
                watch.Reach[joint] = Math.Max(watch.Reach.GetValueOrDefault(joint), ReachOf(joint, after, state));

            static Vector3D High(IEnumerable<Vector3D> places) => places.Aggregate((one, two) => new(Math.Max(one.X, two.X), Math.Max(one.Y, two.Y), Math.Max(one.Z, two.Z)));
        }

        // Sheet 6.5. The body that hits feels at least its own mass, and in a machine that nobody holds at most the mass of the whole machine: each other motion of the
        // joints is easier. With the softest leg, the force is two times the weight. The hardest one is a ball with nothing behind it that bends.
        // A joint that moves, or another place that comes down a little later, can carry a part. And a body can turn during a soft shock.
        // Then the lowest force of a soft leg is 0. Only one body has the full rule: a ball around its mass centre.
        void Hit(GroundState now, BodyMotion[] before)
        {
            var isAlone = isFree && bodies is [{ Contact.Shape.Kind: ContactShapeRecord.Ball }]
                && new Vector3D[] { new(1, 0, 0), new(0, 1, 0), new(0, 0, 1) }.All(axis => Math.Abs(parts[1].Shape.Lowest(axis) - parts[1].Shape.Lowest(axis * -1)) < Centred);
            foreach (var (contact, name) in now.Contacts.Zip(now.Names!))
            {
                var (pair, body) = (pairs[name.Pair], pairs[name.Pair].Second - 1);
                if (pair.First != 0 || !contact.IsClosed && !contact.IsLeaving || -SpeedOf(before[body], contact.Place).Dot(normal) is not (> GroundShock.Slow and var speed))
                    continue;
                watch.Fastest = Math.Max(watch.Fastest, speed);
                var (own, mass) = (bodies[body], (machine.Parts[body + 1].Low ?? machine.Parts[body + 1].Value)!.Value);
                var low = isAlone ? ShockForce.OnSpring(mass.Mass, speed, Math.Abs(machine.Gravity.Dot(normal)), 0) : 0;
                var high = isFree && own is { Contact.Shape: { Kind: ContactShapeRecord.Ball, Radius: { } radius }, Young: { } young, Contraction: { } contraction }
                    ? ShockForce.Of(weight / machine.Gravity.Length(), speed, machine.Gravity.Length(), 0, radius / 1000, young, contraction) is { State: > ValueState.Unconfirmed, High: { } most } ? most : (double?)null : null;
                watch.Hits(low, high ?? double.PositiveInfinity);
            }
        }

        // The body that reaches the floor first, from the way of its lowest point in this piece.
        void ComesDown(IReadOnlyList<BodyMotion> before, IReadOnlyList<BodyMotion> after, double at, double time)
        {
            last = null;
            foreach (var (body, (then, gap)) in Heights(before).Zip(Heights(after)).Index())
                if (hangs[body] && gap > 0 && then > gap && (last is not { } other || gap * other.Speed < other.Gap * (then - gap) / time))
                    last = (at, gap, (then - gap) / time);
        }

        void Sweep(BodyMotion[] now, double time)
        {
            for (var body = 0; body < bodies.Count; body++)
            {
                // The mass centre too: it is in the box of the size.
                foreach (var corner in bodies[body].Corners.Append(centres[body + 1]))
                {
                    var place = now[body].Position + now[body].Turn * (corner - centres[body + 1]);
                    var (low, high) = swept[body];
                    swept[body] = (new(Math.Min(low.X, place.X), Math.Min(low.Y, place.Y), Math.Min(low.Z, place.Z)), new(Math.Max(high.X, place.X), Math.Max(high.Y, place.Y), Math.Max(high.Z, place.Z)));
                    largestStep = Math.Max(largestStep, SpeedOf(now[body], place).Length() * time);
                }
            }
        }
    }

    // The height at the start of the point of a body that is now at this place.
    private double HeightAtStart(int body, BodyMotion now, Vector3D place) => normal.Dot(places[body].Turn * (now.Turn.Inverse() * (place - now.Position)) + places[body].Position - point);

    private double Along(BodyMotion body, Vector3D place)
    {
        var speed = SpeedOf(body, place);
        return (speed - normal * speed.Dot(normal)).Length();
    }

    private static Vector3D SpeedOf(BodyMotion body, Vector3D place) => body.Velocity + body.TurnRate.Cross(place - body.Position);

    private static bool IsNear((Vector3D Low, Vector3D High) one, (Vector3D Low, Vector3D High) two, double room) => Distance(one, two) <= room;

    // Two boxes are never nearer than this.
    private static double Distance((Vector3D Low, Vector3D High) one, (Vector3D Low, Vector3D High) two)
        => Math.Max(Math.Max(one.Low.X - two.High.X, two.Low.X - one.High.X), Math.Max(Math.Max(one.Low.Y - two.High.Y, two.Low.Y - one.High.Y), Math.Max(one.Low.Z - two.High.Z, two.Low.Z - one.High.Z)));
}
