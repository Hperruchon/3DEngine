using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Ground;

// The motion of free machines that touch the ground, one step at a time (docs/design/sheets/sol-chocs-marche.md, section 6.3). It takes the forces at the middle
// of the step. All the pushes of the step come from one solve: the contacts, the frictions of the joints and the motors. A push acts on the speed at the end of
// the step, so a part that holds has the speed 0 and does not creep.
public sealed partial class GroundStep : GroundMotion
{
    // A point touches its plane below the first gap. A point that touched in the last step stays a contact up to the second one, because its small bounces have no
    // end. A point with no bounce lands again at its instant: without it, the correction of the step takes the rest of its fall, and the energy is wrong. In m.
    private const double Touch = 1e-7;
    private const double StillTouch = 1e-5;

    // A step does not put a point back on its plane by more than this, in m.
    private const double LargestCorrection = 1e-5;

    // A point that is deeper than this went through its plane in the step, in m. The search of its instant ends when the point is this near.
    private const double Through = -1e-9;
    private const double Arrived = 1e-8;

    // Two times that are this near are the same instant for this search, in s.
    private const double SameInstant = 1e-12;

    // A point that comes to its plane faster than this gets a landing, in m/s.
    private const double Closing = 1e-9;

    // A point that comes down slower than this does not count for the lowest gap, in m/s. It moves by 1 micrometre in 1 s.
    private const double ComesDown = 1e-6;

    // A spot of a flat rim that goes into its plane faster than this gets its own push, in m/s: the largest error of the pushes.
    private const double Enters = -PushAnswer.LargestError;

    // A contact that goes faster than this along its plane slides, in m/s: twice the largest error of the pushes.
    private const double LargestSlip = 2 * PushAnswer.LargestError;

    // Two orders of the shocks of one instant give the same motion when each speed is this near, in m/s or rad/s.
    private const double SameSpeed = 1e-6;

    // A push that changes the speed of its own place by less than this is rounding, and not a hit, in m/s.
    private const double SmallestHit = 1e-7;

    // A friction or a twist below this part of its limit is only rounding.
    private const double PartOfLimit = 1e-6;
    private const double SameNormal = 1e-9;

    // The limits of one step (sections 6.2 and 6.4). A landing and the way to it are two pieces.
    private const int MostHalvings = 3;
    private const int MostPieces = 400;
    private const int MostTrials = 60;

    // The shocks of one instant, one after the other.
    private const int MostShocks = 1000;

    // A part turns at most 1/16 of a turn in a step.
    private const double LargestTurn = Math.PI / 8;

    // The place of a row that is no friction and no order in the efforts of the state.
    private const int NoEffort = -1;

    // In rad, m, rad/s or m/s. Our own sine refuses a larger angle.
    private const double LargestNumber = 1e6;

    private readonly GroundGroup[] groups;
    private readonly GroundPoint[] points;
    private readonly GroundJoint[] joints;
    private readonly GroundPush[] pushes;
    private readonly GroundShapes shapes;
    private readonly ShockOrder order;
    private readonly double slow;

    public GroundStep(IReadOnlyList<GroundGroup> groups, IReadOnlyList<GroundPoint> points, IReadOnlyList<GroundJoint> joints, IReadOnlyList<GroundPush>? pushes = null,
        ShockOrder order = ShockOrder.Together, double slow = GroundShock.Slow)
    {
        (this.order, this.slow) = (order, slow);
        (this.groups, this.points, this.joints, this.pushes) = ([.. groups], [.. points], [.. joints], [.. pushes ?? []]);
        if (!this.pushes.All(push => Exists(new(push.Group, push.Force.Body)) && (push.Force.Against is not { } against || Exists(new(push.Group, against)))
            && push.Force is { Stiffness: null, Damping: null, TurnDamping: null }))
            throw new ArgumentException("A push names a part that is not in the list, or it changes when the part moves.", nameof(pushes));
        if (!points.All(point => Exists(point.Of) && (point.Plane.On is not { } on || Exists(on) && on != point.Of && point.Plane.Motion is null)))
            throw new ArgumentException("A point or a plane names a part that is not in the list, or a point touches its own part.", nameof(points));
        if (!points.All(point => point.Radius >= 0 && double.IsFinite(point.Radius) && Math.Abs(point.Plane.Normal.Length() - 1) < 1e-9))
            throw new ArgumentException("A radius is 0 or more, and a normal has the length 1.", nameof(points));
        if (!points.All(point => point.Axis is not { } axis || point.Radius > StillTouch && Math.Abs(axis.Length() - 1) < 1e-9))
            throw new ArgumentException("The axis of a rim has the length 1, and the rim is larger than the distance of a contact.", nameof(points));
        if (!points.All(point => point.Bounce is null or (>= 0 and <= 1)))
            throw new ArgumentException("A bounce is from 0 to 1.", nameof(points));
        if (!points.All(point => point.Edge is null ? point.Plane.Edge is null || point is { Axis: null, Radius: > 0 } : point is { Axis: null, Radius: 0, Plane.Edge: not null }))
            throw new ArgumentException("An edge touches an edge only, and a corner or a rim does not touch an edge.", nameof(points));
        shapes = new(this.points);
        if (!joints.All(joint => joint.Group >= 0 && joint.Group < groups.Count && joint.Joint >= 0 && joint.Joint < groups[joint.Group].Linked.Moves.Count
            && groups[joint.Group].Linked.Moves[joint.Joint]) || joints.DistinctBy(joint => (joint.Group, joint.Joint)).Count() != joints.Count)
            throw new ArgumentException("A joint is not in the list, is fixed or has two lines.", nameof(joints));
        if (!joints.All(IsRight))
            throw new ArgumentException("A friction, a rotor and a spring are 0 or more, and the lowest stop is not above the highest one. A motor has a largest effort and a free speed. "
                + "Its command is not above this effort, and its losses need an order.", nameof(joints));

        // An unknown friction has no number to run with, so the word of its run is "not verified".
        Status = groups.Select(group => group.Linked.Status).Concat(points.Select(point => point.Status)).Concat(joints.Select(joint => joint.Status))
            .Concat(this.pushes.Select(push => push.Force.Status)).Append(ValueState.Standard).Min();
        WeightSize = groups.Sum(group => group.Linked.WholeWeight.Length());
    }

    // The weakest state of the numbers of the machine.
    public override ValueState Status { get; }

    public override int PointCount => points.Length;

    // The sum of the weights, in N.
    public override double WeightSize { get; }

    private bool Exists(GroundPart part) => part.Group >= 0 && part.Group < groups.Length && part.Part >= 0 && part.Part < groups[part.Group].Linked.PartCount;

    // The same machine, with another order of the shocks of one instant.
    public override GroundStep InOrder(ShockOrder other) => new(groups, points, joints, pushes, other, slow);

    // The same machine, with a bounce in slower shocks too.
    internal override GroundStep WithSlowBounces() => new(groups, points, joints, pushes, order, GroundShock.Slowest);

    // The state at the start. Each group has its held part at the place of its LinkedParts. Speeds null: at rest.
    public GroundState Start(IReadOnlyList<double[]> values, IReadOnlyList<double[]>? speeds = null) => new(
        0,
        [.. groups.Select((group, i) =>
        {
            var (linked, place) = (group.Linked, group.Linked.Place);
            var count = linked.Moves.Count + (group.IsFree ? 6 : 0);
            if (values[i].Length != linked.Moves.Count || speeds is not null && speeds[i].Length != count)
                throw new ArgumentException("Each joint has one value and one speed, and a free group has six speeds more.");
            return new GroupState(place with { Position = place.Position + place.Turn * linked.MassOf(linked.Held).Centre }, [.. values[i]], speeds is null ? new double[count] : [.. speeds[i]]);
        })],
        new ContactState[points.Length], new double[2 * joints.Length]);

    // Where each part of each group is, and how it moves.
    public BodyMotion[][] Bodies(GroundState state) => Bodies(state.Groups);

    // The energy of the motion, in J.
    public override double Kinetic(GroundState state) => Kinetic(Bodies(state), state.Groups);

    // The same without the speed of the whole machine: the energy that a person who moves with its mass centre sees.
    internal override double OwnKinetic(GroundState state)
    {
        var bodies = Bodies(state);
        var (mass, momentum) = (0.0, default(Vector3D));
        for (var i = 0; i < groups.Length; i++)
        {
            var (own, part) = groups[i].Linked.Momentum(bodies[i]);
            (mass, momentum) = (mass + own, momentum + part);
        }
        return Kinetic(bodies, state.Groups) - momentum.Dot(momentum) / (2 * mass);
    }

    // The pieces of the step that ends at the given time, in their order. Null with the reason: the step has no answer, and the word is "not verified".
    public override List<GroundPiece>? Next(GroundState state, double end, out MotionFault? fault)
    {
        var pieces = Pieces(state, end, out fault);
        return fault is null ? pieces : null;
    }

    // The pieces before a fault too. The caller knows if a place that came to its plane is a real one (SolidStep).
    internal List<GroundPiece> Pieces(GroundState state, double end, out MotionFault? fault)
    {
        if (!(end > state.Time && double.IsFinite(end)))
            throw new ArgumentException("A step takes more than 0 s.", nameof(end));
        fault = MotionFault.UnknownValue;
        if (Status == ValueState.Unknown)
            return [];

        var (pieces, step, tests) = (new List<GroundPiece>(), end - state.Time, 0);
        while (state.Time < end)
        {
            if (pieces.Count == MostPieces)
            {
                fault = MotionFault.Limits;
                return pieces;
            }
            var closed = Closed(state);
            var gaps = Gaps(state.Time, Bodies(state.Groups), closed);
            var piece = Land(state, closed, out fault);
            if (fault is not null)
                return pieces;
            if (piece is null)
            {
                var whole = (MotionFault?)null;
                for (var halvings = 0; halvings <= MostHalvings && piece is null; halvings++)
                {
                    whole ??= fault;
                    var time = halvings == 0 ? end : state.Time + (end - state.Time) / (1 << halvings);
                    piece = UpToStop(state, gaps, closed, time, step, ref tests, out fault);
                }
                if (piece is null)
                    return pieces;
                piece = piece with { Halved = whole };
            }
            pieces.Add(piece);
            state = piece.End;
        }
        fault = null;
        return pieces;
    }

    // What touches in a piece. A rim is flat when its highest point touches too. Low says where the lowest point of a rim is, from its centre. Under: how far below
    // its plane a point that goes away starts, in m. Its gap is from there, and not an arrival.
    private sealed record Touching(bool[] Closed, bool[] Flat, Vector3D[] Low, double[] Under)
    {
        public bool IsOnEdge(int point) => Low[point] != default;
    }

    private Touching Closed(GroundState state)
    {
        var (bodies, count) = (Bodies(state.Groups), points.Length);
        var (closed, flat, low, under) = (new bool[count], new bool[count], new Vector3D[count], new double[count]);
        for (var i = 0; i < count; i++)
        {
            var (lowest, last) = (shapes.At(i, GroundShapes.Lowest, state.Time, bodies), state.Contacts[i]);
            closed[i] = lowest.Gap <= Touch ? !last.IsLeaving || shapes.Speed(i, lowest, state.Time, bodies) <= 0 : last.IsClosed && lowest.Gap < StillTouch && points[i].Bounce is not 0;
            if (!closed[i])
                under[i] = Math.Min(0, lowest.Gap);
            if (!closed[i] || !shapes.IsRim(i))
                continue;
            var highest = lowest.Gap + shapes.Spread(i, state.Time, bodies);
            flat[i] = highest < StillTouch;
            if (!flat[i])
                low[i] = lowest.Place - shapes.Centre(i, bodies);
        }
        return new(closed, flat, low, under);
    }

    // A piece that ends at the given time, or at the instant when the first open point comes to its plane (section 6.4). A point can go in and come out in one
    // piece, and the gaps at its two ends do not show it: the walk looks along the way.
    private GroundPiece? UpToLanding(GroundState state, double[] gaps, Touching closed, double end, double whole, ref int tests, out MotionFault? fault)
    {
        for (var trial = 1; trial <= MostTrials; trial++)
        {
            if (UpToPlane(state, gaps, closed, end, whole, out var after, out fault) is not { } piece)
                return null;
            if (gaps.All(double.IsPositiveInfinity))
                return piece;
            var walk = Walk(piece, after, closed);
            var time = walk.In(state.Time, gaps, end, after);
            tests += walk.Tests;
            if (tests > GapWalk.MostTests)
                break;
            if (time is not { } instant)
                return piece with { LowestGaps = Lowest(piece, gaps, after, closed) };
            end = instant;
        }
        fault = MotionFault.Limits;
        return null;
    }

    // Where each part is at a part of a piece from 0 to 1, without the correction at its end.
    internal BodyMotion[][] Along(GroundPiece piece, double part)
    {
        double[][] first = [.. piece.Start.Groups.Select(group => group.Speeds)], last = [.. piece.End.Groups.Select(group => group.Speeds)];
        var speeds = Mean(first, [.. first.Zip(last, (one, two) => one.Zip(two, (from, to) => from + (to - from) * part).ToArray())]);
        return Bodies(Moved(piece.Start.Groups, speeds, part * (piece.End.Time - piece.Start.Time)));
    }

    // The way of a piece: each speed changes in a straight line. The correction at its end comes little by little, so its two ends have the gaps of the step.
    private GapWalk Walk(GroundPiece piece, double[] after, Touching closed)
    {
        var (start, size, before) = (piece.Start.Time, piece.End.Time - piece.Start.Time, piece.Start.Groups);
        double[][] first = [.. before.Select(group => group.Speeds)], last = [.. piece.End.Groups.Select(group => group.Speeds)];
        double[] Way(double part)
        {
            var speeds = Mean(first, [.. first.Zip(last, (one, two) => one.Zip(two, (from, to) => from + (to - from) * part).ToArray())]);
            return Gaps(start + part * size, Bodies(Moved(before, speeds, part * size)), closed);
        }
        PathLimit[][] limits = [.. groups.Select((group, i) => group.Linked.Limits(before[i].Values, first[i], last[i], size, group.IsFree))];
        var (bodies, end) = (Bodies(before), new Lazy<double[]>(() => Way(1)));
        return new([.. points.Select((_, i) => closed.Closed[i] && !closed.IsOnEdge(i) ? 0 : shapes.GapLimit(i, closed.IsOnEdge(i), start, size, bodies, limits))], Arrived,
            time => [.. Way((time - start) / size).Select((gap, i) => double.IsPositiveInfinity(gap) ? gap : gap + (time - start) / size * (after[i] - end.Value[i]))]);
    }

    // The lowest gap of each point that comes down: at the end of the piece, or between its ends for a point that goes up again.
    private double[]? Lowest(GroundPiece piece, double[] before, double[] after, Touching closed)
    {
        var (size, lowest) = (piece.End.Time - piece.Start.Time, (double[]?)null);
        var (first, last) = (GapSpeeds(piece.Start.Time, Bodies(piece.Start.Groups), closed), GapSpeeds(piece.End.Time, Bodies(piece.End.Groups), closed));
        for (var i = 0; i < before.Length; i++)
        {
            if (!(first[i] < -ComesDown))
                continue;
            lowest ??= [.. before.Select(_ => double.PositiveInfinity)];
            lowest[i] = after[i];
            if (!(last[i] > 0))
                continue;

            // The curve of degree 3 through the two gaps, with the two speeds. Its slope goes from below 0 to above 0, so it has one lowest place.
            var (move, down, up) = (after[i] - before[i], first[i] * size, last[i] * size);
            var (square, cube) = (3 * move - 2 * down - up, down + up - 2 * move);
            var at = down / (-square - Math.Sqrt(Math.Max(0, square * square - 3 * cube * down)));
            lowest[i] = Math.Min(after[i], before[i] + at * (down + at * (square + at * cube)));
        }
        return lowest;
    }

    private GroundPiece? UpToPlane(GroundState state, double[] gaps, Touching closed, double end, double whole, out double[] after, out MotionFault? fault)
    {
        // A point that a shock throws away starts on its plane, so a small gap that still grows is not an arrival.
        double Nearest(GroundPiece at, double[] gaps)
        {
            if (!state.Contacts.Any(contact => contact.IsLeaving))
                return gaps.DefaultIfEmpty(double.PositiveInfinity).Min();
            var speeds = GapSpeeds(at.End.Time, Bodies(at.End.Groups), closed);
            return gaps.Where((gap, i) => !(state.Contacts[i].IsLeaving && gap >= Through && speeds[i] > 0)).DefaultIfEmpty(double.PositiveInfinity).Min();
        }

        var piece = Piece(state, closed, end, whole, out after, out fault);
        if (piece is null || after.All(gap => gap >= Through))
            return piece;

        // The gap is above 0 at the first time and below it at the last one. A straight line between them gives the next trial, and each third trial is the middle.
        var (low, lowGap, high, highGap) = (state.Time, gaps.Min(), end, Nearest(piece, after));
        for (var trial = 1; trial <= MostTrials && high - low > SameInstant; trial++)
        {
            var time = trial % 3 == 0 ? (low + high) / 2 : low + (high - low) * (lowGap / (lowGap - highGap));
            if (!(time > low && time < high))
                time = (low + high) / 2;
            if (Piece(state, closed, time, whole, out after, out fault) is not { } part)
                return null;
            var gap = Nearest(part, after);
            if (gap >= Through && gap <= Arrived)
                return part;
            if (gap > 0)
                (low, lowGap) = (time, Math.Min(gap, 1));
            else
                (high, highGap) = (time, gap);
        }

        // The correction at the end of the piece can move the point away again, so no end has a gap near 0. The next piece starts just before, with no correction left.
        if (low > state.Time && lowGap < StillTouch)
            return Piece(state, closed, low, whole, out after, out fault);
        fault = MotionFault.Limits;
        return null;
    }

    // One piece with one list of contacts. After: the gap of each open point at its end, after the correction. For a rim on its edge it is the gap of its other side.
    private GroundPiece? Piece(GroundState state, Touching closed, double end, double whole, out double[] after, out MotionFault? fault)
    {
        (after, fault) = ([], null);
        var size = end - state.Time;
        double[][] start = [.. state.Groups.Select(group => group.Speeds)];
        var (speeds, rows, answer) = (start, new List<Row>(), default(Answer));

        // The first pass predicts the speeds at the end, and the second one corrects them. A pass has one more solve, with one more spot, as long as a flat rim
        // goes through its plane between its spots. The middle of the piece stays the same in a pass: a speed with too few spots is far from the right one.
        if (!IsSmall(speeds, size, out fault))
            return null;
        var first = Bodies(state.Groups);
        var (spots, mean, places, bodies, half) = (FirstOf(state, closed, first), start, state.Groups, first, first);
        var ahead = default(BodyMotion[][]);
        for (var pass = 0; pass < 2; pass++)
        {
            var (middle, tries) = (Moved(state.Groups, mean, size / 2), 0);
            do
            {
                (rows, answer, fault) = Try(spots, ref tries, () => (Solved(state, middle, spots, ahead is null ? null : (speeds, ahead), end, whole, out var why), why));
                if (answer is null)
                    return null;
                bodies = Bodies([.. middle.Zip(answer.Speeds, (group, speed) => group with { Speeds = speed })]);
            }
            while (More(spots, rows, answer, size, Entry, Enters));
            (speeds, half) = (answer.Speeds, bodies);
            if (!IsSmall(speeds, size, out fault))
                return null;
            mean = Mean(start, speeds);
            places = [.. Moved(state.Groups, mean, size).Zip(speeds, (group, speed) => group with { Speeds = speed })];
            ahead = Bodies(places);
        }
        bodies = ahead!;

        // The same law as that of a push: the speed at the end of the piece, and the gap that it can still use.
        double Entry(int i, int spot) => SpeedOf(i, spot, state.Time + size / 2, bodies) + Math.Max(0, shapes.At(i, spot, state.Time, first).Gap) / size
            + (ahead is null ? 0 : SpeedOf(i, spot, end, ahead) - SpeedOf(i, spot, state.Time + size / 2, half));

        double SpeedOf(int i, int spot, double at, BodyMotion[][] all) => shapes.Speed(i, shapes.At(i, spot, at, all), end, all);

        var pushes = answer!.Pushes;
        // A piece that goes through a plane is only a trial (UpToPlane). A rim that falls flat goes through when its lowest place is on the other side.
        after = Gaps(end, bodies, closed);
        foreach (var i in Edges(closed))
            after[i] = HasFlipped(i, closed, state.Time + size / 2, half) || HasFlipped(i, closed, end, bodies) ? double.NegativeInfinity : double.PositiveInfinity;
        if (after.Any(gap => gap < Through))
            return new(state, new(end, places, state.Contacts, state.Efforts), false, default, 0);

        var fall = Fall(bodies);
        if (Corrected(places, rows, answer, [.. rows.Select(row => row.IsNormal ? shapes.At(row.Point!.Value, row.Spot, end, bodies).Gap : 0)], size) is not { } corrected)
        {
            fault = MotionFault.TooFast;
            return null;
        }

        var (contacts, efforts) = (new ContactState[points.Length], new double[2 * joints.Length]);
        bodies = Bodies(corrected);

        // The correction moves the parts, so the gaps are measured again after it.
        var gaps = Gaps(end, bodies, closed);
        foreach (var i in Edges(closed))
            gaps[i] = HasFlipped(i, closed, end, bodies) ? double.NegativeInfinity : gaps[i];
        after = gaps;
        for (var i = 0; i < points.Length; i++)
            contacts[i] = new(closed.Closed[i], default, LoadPlace(i, rows, pushes, end, bodies), closed.Flat[i], state.Contacts[i].IsLeaving && !closed.Closed[i] && gaps[i] <= Touch);
        for (var row = 0; row < rows.Count; row++)
        {
            if (rows[row].Point is { } point)
                contacts[point] = contacts[point] with { Force = contacts[point].Force + rows[row].Axis * (pushes[row] / size) };
            else if (rows[row].Effort != NoEffort)
                efforts[rows[row].Effort] = pushes[row] / size / answer.Parts[rows[row].Effort / 2];
        }
        var work = rows.Select((row, i) => pushes[i] * row.Speed(mean)).Sum() + joints.Select((_, i) => Work(i, answer.Parts[i], state, size, speeds, mean)).Sum()
            + size * this.pushes.Sum(push => Power(push, half, mean));
        var slips = rows.Any(row => row.Point is not null && !row.IsNormal && Math.Abs(row.Speed(speeds) - row.Target) > LargestSlip);
        var twist = Enumerable.Range(0, points.Length).Any(i => closed.Flat[i] && HasUnknownTwist(i, closed, rows, pushes, contacts, end, bodies, 1e-9 * WeightSize * size));
        return new(state, new(end, corrected, contacts, efforts), false, new(fall - Fall(Bodies(state.Groups)), work, 0, Fall(bodies) - fall), Kinetic(bodies, corrected), twist, slips);
    }

    // The solve puts the load of a flat rim on a few spots, and nobody knows how it really goes around the rim, or between two rims of one end. The size N of the
    // load and its middle are right. A side force F through this middle and a twist T hold with each load that has this middle, when F + T / arm is at most
    // friction x N, and arm is the smallest distance from this middle to a place that can carry: one part of the friction takes F at each place, and the other
    // part grows with the distance and takes T. Above this limit, the spots decide the answer, and it is unknown. A face that slides with no twist, or one rim
    // that turns around its centre, is not above it. This is proved for one part on floors that move as one body and that have one normal. When this part, or
    // a part that joints link to it, also touches at another place, a friction on any of them gives no number.
    private bool HasUnknownTwist(int point, Touching closed, List<Row> rows, double[] pushes, ContactState[] contacts, double time, BodyMotion[][] bodies, double none)
    {
        var (shape, normal) = (points[point], shapes.At(point, GroundShapes.Lowest, time, bodies).Normal);
        int[] linked = [.. Enumerable.Range(0, points.Length).Where(i => closed.Closed[i] && points[i].Of.Group == shape.Of.Group)];
        int[] face = [.. linked.Where(i => points[i].Of == shape.Of && points[i].Plane.On == shape.Plane.On && points[i].Plane.Motion == shape.Plane.Motion
            && (shapes.At(i, GroundShapes.Lowest, time, bodies).Normal - normal).Length() <= SameNormal)];
        if (face.Length < linked.Length)
        {
            var all = Enumerable.Range(0, rows.Count).Where(row => rows[row].Point is { } i && linked.Contains(i)).ToLookup(row => rows[row].IsNormal, row => Math.Abs(pushes[row]));
            return all[false].Any(push => push > PartOfLimit * all[true].Sum() + none);
        }
        var own = Enumerable.Range(0, rows.Count).Where(row => rows[row].Point is { } i && face.Contains(i)).ToLookup(row => rows[row].IsNormal);
        var load = own[true].Sum(row => pushes[row]);
        if (load <= none)
            return false;
        Vector3D Spot(int row) => shapes.At(rows[row].Point!.Value, rows[row].Spot, time, bodies).Place;
        var middle = own[true].Aggregate(default(Vector3D), (sum, row) => sum + Spot(row) * (pushes[row] / load));
        var (side, twist) = (default(Vector3D), default(Vector3D));
        foreach (var row in own[false])
        {
            var friction = rows[row].Axis * pushes[row];
            (side, twist) = (side + friction, twist + (Spot(row) - middle).Cross(friction));
        }
        var (near, far, least, most) = (double.PositiveInfinity, 0.0, double.PositiveInfinity, 0.0);
        foreach (var i in face)
        {
            var (radius, away) = closed.Flat[i] ? (points[i].Radius, (middle - shapes.Centre(i, bodies)).Length()) : (0, (middle - contacts[i].Place).Length());
            (near, far) = (Math.Min(near, Math.Abs(radius - away)), Math.Max(far, radius + away));
            (least, most) = (Math.Min(least, points[i].Friction), Math.Max(most, points[i].Friction));
        }
        var (limit, turn) = (least * load, Math.Abs(twist.Dot(normal)));
        if (most <= 0 || (least == most && turn <= PartOfLimit * limit * far))
            return false;
        // At the limit, the twist is known only when each place has the same distance to the middle.
        var known = least == most && far - near <= PartOfLimit * far;
        return near <= 0 || side.Length() + turn / near > limit * (known ? 1 + PartOfLimit : 1 - PartOfLimit);
    }

    // The middle of the load of a contact that touches. Without a load, the lowest place.
    private Vector3D LoadPlace(int point, List<Row> rows, double[] pushes, double time, BodyMotion[][] bodies)
    {
        int[] own = [.. Enumerable.Range(0, rows.Count).Where(row => rows[row].IsNormal && rows[row].Point == point)];
        var load = own.Sum(row => pushes[row]);
        return own.Length > 1 && load > 0
            ? own.Select(row => shapes.At(point, rows[row].Spot, time, bodies).Place * (pushes[row] / load)).Aggregate((one, two) => one + two)
            : shapes.At(point, GroundShapes.Lowest, time, bodies).Place;
    }

    // A place that gets its own push, the force that the search starts from, and the push along the normal of the last search.
    private readonly record struct Spot(int Number, Vector3D Start, double Load = 0);

    // The spots of each point that touches, at the start of the search: the force of the last step, and for a flat rim three spots around its place.
    private List<Spot>[] FirstOf(GroundState state, Touching closed, BodyMotion[][] bodies) => [.. state.Contacts.Select((last, i) =>
    {
        if (!closed.Closed[i])
            return new List<Spot>();
        if (!closed.Flat[i])
            return [new(GroundShapes.Lowest, last.Force)];
        var (own, parts) = shapes.Around(i, last.IsFlat ? last.Place : shapes.Centre(i, bodies), bodies);
        return own.Zip(parts, (spot, part) => new Spot(spot, last.Force * part)).ToList();
    })];

    // Three spots near each other can share one load in many ways, and the solve then finds no end. A flat rim then keeps two spots: the newest one, and the one
    // that had the largest load. More looks at the others again, so an answer with fewer spots still obeys the law at each spot.
    // Tries counts the solves: a rim that never finds its spots gives no answer.
    private static (List<Row> Rows, Answer? Answer, MotionFault? Fault) Try(List<Spot>[] spots, ref int tries, Func<((List<Row> Rows, Answer? Answer) Found, MotionFault? Fault)> solve)
    {
        if (tries++ > GroundShapes.SpotCount)
            return ([], null, MotionFault.NotSolved);
        var (found, fault) = solve();
        if (fault != MotionFault.NotSolved || spots.All(own => own.Count < 3))
            return (found.Rows, found.Answer, fault);
        for (var i = 0; i < spots.Length; i++)
            if (spots[i].Count > 2)
                spots[i] = [spots[i][..^1].MaxBy(spot => spot.Load), spots[i][^1]];
        (found, fault) = solve();
        return (found.Rows, found.Answer, fault);
    }

    // Gives each flat rim the spot that goes in the fastest, when it is faster than the limit. The next search starts with the whole load on it: the load goes to
    // the side where the rim goes in. Without a new spot, it starts from the pushes of this search. False: no spot goes in.
    private static bool More(List<Spot>[] spots, List<Row> rows, Answer answer, double size, Func<int, int, double> speed, double limit)
    {
        var more = false;
        for (var i = 0; i < spots.Length; i++)
        {
            if (spots[i].Count < 2)
                continue;
            List<Spot> own = [.. spots[i].Select(spot => spot with
            {
                Start = Sum(rows.Select((row, r) => row.Point == i && row.Spot == spot.Number ? row.Axis * (answer.Pushes[r] / size) : default)),
                Load = rows.Select((row, r) => row.IsNormal && row.Point == i && row.Spot == spot.Number ? answer.Pushes[r] : 0).Sum(),
            })];
            int[] others = [.. Enumerable.Range(0, GroundShapes.SpotCount).Except(own.Select(spot => spot.Number))];
            if (others.Length > 0 && others.MinBy(spot => speed(i, spot)) is var worst && speed(i, worst) < limit)
            {
                own = [.. own.Select(spot => spot with { Start = default }), new(worst, Sum(own.Select(spot => spot.Start)))];
                more = true;
            }
            spots[i] = own;
        }
        return more;

        static Vector3D Sum(IEnumerable<Vector3D> all) => all.Aggregate(default(Vector3D), (one, two) => one + two);
    }

    // A point that is new on its plane, and that still comes nearer, gets a shock: pushes with no duration (ADR-0402 item 2, section 6.5). The others that touch push
    // back in the same shock. A friction of a joint or a motor has a limit, so it gives nothing in no time. Null with no fault: nothing lands.
    private GroundPiece? Land(GroundState state, Touching closed, out MotionFault? fault)
    {
        fault = null;
        var bodies = Bodies(state.Groups);
        var stops = Stops(state.Groups, true);
        if (!Enumerable.Range(0, points.Length).Any(i => closed.Closed[i] && !(closed.Flat[i] ? state.Contacts[i].IsFlat : state.Contacts[i].IsClosed)
            && Slowest(i, closed, state.Time, bodies) < -Closing) && !stops.Any(stop => Speed(stop, [.. state.Groups.Select(group => group.Speeds)]) < -Closing))
            return null;
        if (Masses(state.Groups, bodies, 0, [.. joints.Select(_ => 1.0)], out fault) is not { } masses || Shocks(state, closed, bodies, masses, order, out fault) is not { } found)
            return null;

        // Nobody knows which shock of one instant comes first (section 6.5). The run looks if the other orders change its numbers.
        var depends = order == ShockOrder.Together && closed.Closed.Count(isClosed => isClosed) + stops.Length > 1 && new[] { ShockOrder.FirstToLast, ShockOrder.LastToFirst }.Any(other =>
            Shocks(state, closed, bodies, masses, other, out _) is not { } second
            || second.Speeds.Zip(found.Speeds, (one, two) => one.Zip(two, (a, b) => Math.Abs(a - b)).DefaultIfEmpty(0).Max()).Max() > SameSpeed);

        var groups = With(state, found.Speeds);
        bodies = Bodies(groups);
        var contacts = state.Contacts.Select((contact, i) =>
        {
            var leaves = closed.Closed[i] && Slowest(i, closed, state.Time, bodies) > slow;
            return contact with { IsClosed = closed.Closed[i] && !leaves, IsFlat = closed.Flat[i] && !leaves, IsLeaving = leaves || contact.IsLeaving && !closed.Closed[i] };
        });
        return new(state, state with { Groups = groups, Contacts = [.. contacts] }, true, new(0, 0, found.Work, 0), Kinetic(bodies, groups), found.HasUnknownTwist, HasSlip: true)
        {
            DependsOnOrder = depends,
            HasOtherAnswer = found.HasOther,
            HasSlowShock = found.HasSlow,
            IsFast = found.IsFast,
        };
    }

    // How fast a point that touches goes away from its plane, in m/s. For a rim that lies flat, the spot that goes away the slowest.
    private double Slowest(int point, Touching closed, double time, BodyMotion[][] bodies) =>
        Enumerable.Range(0, closed.Flat[point] ? GroundShapes.SpotCount : 1).Min(spot => shapes.Speed(point, shapes.At(point, closed.Flat[point] ? spot : GroundShapes.Lowest, time, bodies), time, bodies));

    private static GroupState[] With(GroundState state, double[][] speeds) => [.. state.Groups.Zip(speeds, (group, own) => group with { Speeds = own })];

    private readonly record struct ShockEnd(double[][] Speeds, double Work, bool HasUnknownTwist, bool HasOther, bool HasSlow, bool IsFast);

    // The shocks of one instant. One after the other: each point that comes nearer gets its own shock, in the order of the list, until none does.
    private ShockEnd? Shocks(GroundState state, Touching closed, BodyMotion[][] bodies, SymmetricSolver[] masses, ShockOrder order, out MotionFault? fault)
    {
        fault = null;
        int[] touching = [.. Enumerable.Range(0, points.Length).Where(i => closed.Closed[i]), .. Stops(state.Groups, true).Select(Number)];
        var end = new ShockEnd([.. state.Groups.Select(group => group.Speeds)], 0, false, false, false, false);
        if (order == ShockOrder.Together)
            return Shock(state, closed, touching, bodies, masses, end, out fault);
        if (order == ShockOrder.LastToFirst)
            touching = [.. touching.Reverse()];
        for (var (count, last) = (0, -1); count != last;)
        {
            last = count;
            foreach (var point in touching)
            {
                if ((point < points.Length ? Slowest(point, closed, state.Time, Bodies(With(state, end.Speeds))) : Speed(StopOf(point), end.Speeds)) >= Enters)
                    continue;
                if (count++ == MostShocks)
                {
                    fault = MotionFault.Limits;
                    return null;
                }
                if (Shock(state, closed, [point], bodies, masses, end, out fault) is not { } next)
                    return null;
                end = next;
            }
        }
        return end;
    }

    // One shock at some of the points and the stops that touch.
    private ShockEnd? Shock(GroundState state, Touching closed, int[] hit, BodyMotion[][] bodies, SymmetricSolver[] masses, ShockEnd start, out MotionFault? fault)
    {
        List<Spot>[] spots = [.. FirstOf(state, closed, bodies).Select((own, i) => hit.Contains(i) ? own : [])];
        var (rows, answer, pushes, tries, closing) = (new List<Row>(), default(Answer), default(ShockPushes), 0, 0.0);
        double[] bounces = [];
        BodyMotion[][] pressed, thrown;
        do
        {
            (rows, answer, fault) = Try(spots, ref tries, () => (Solve(out var why), why));
            if (answer is null)
                return null;
            pressed = Bodies(With(state, Changed(start.Speeds, pushes!.Press, answer.Own, answer.Other, rows)));
            thrown = Bodies(With(state, answer.Speeds));
        }
        while (More(spots, rows, answer, 1, (i, spot) => Math.Min(Speed(i, spot, pressed), Speed(i, spot, thrown)), Enters));

        double Speed(int point, int spot, BodyMotion[][] at) => shapes.Speed(point, shapes.At(point, spot, state.Time, at), state.Time, at);

        (List<Row>, Answer?) Solve(out MotionFault? why)
        {
            List<Row> all = [.. ContactRows(state, bodies, spots, state.Time, state.Time, 0), .. hit.Where(at => at >= points.Length).SelectMany(at => StopRows(StopOf(at), state, true))];
            var (matrix, own, other) = Answers(all, masses);
            var speeds = Speeds(all, start.Speeds);
            int[] normals = [.. Enumerable.Range(0, all.Count).Where(row => all[row].Push is not null)];
            pushes = null;
            why = MotionFault.UnknownValue;
            // A shock that has no bounce needs none from the user.
            closing = -normals.Min(row => speeds[row]);
            if (closing >= slow && normals.Any(row => all[row].Point is { } point && points[point].Bounce is null))
                return (all, null);
            bounces = [.. normals.Select(row => all[row].Point is { } point ? points[point].Bounce ?? 0 : 0)];
            pushes = GroundShock.Of(matrix, speeds, Pushes(all), bounces, Status, slow: slow);
            why = pushes is null ? MotionFault.NotSolved : null;
            return (all, pushes is null ? null : new(Changed(start.Speeds, pushes.All, own, other, all), pushes.Press, matrix, own, other));
        }

        var mean = Mean(start.Speeds, answer.Speeds);

        // Nobody knows which place of a flat rim hits first: a tilt that nobody sees decides if it goes straight up or if it turns. The orders of the points do not show
        // it, because a rim is one point.
        var twist = rows.Select((row, i) => row.IsNormal && closed.Flat[row.Point!.Value] && pushes!.All[i] * answer.Rows[i, i] > SmallestHit).Any(isHit => isHit);
        var hasSlow = closing < slow && closing >= GroundShock.Slowest && rows.Any(row => row.IsNormal && points[row.Point!.Value].Bounce is null or > 0);
        Row[] normals = [.. rows.Where(row => row.Push is not null)];
        int[] faces = [.. normals.Select(row => Array.FindIndex(normals, first => first.Group == row.Group && first.OtherGroup == row.OtherGroup && first.Axis == row.Axis))];
        var hasOther = hit.Length > 1 && !GroundShock.HasOneAnswer(answer.Rows, Speeds(rows, start.Speeds), Pushes(rows), bounces, pushes!.Press, faces, Status, slow);
        return new(answer.Speeds, start.Work + pushes!.All.Select((push, i) => push * rows[i].Speed(mean)).Sum(),
            start.HasUnknownTwist || twist, start.HasOther || hasOther, start.HasSlow || hasSlow, start.IsFast || closing >= GroundShock.Slow);
    }

    // One push: how it acts on the speeds of one group or of two, and the speed that it wants along its axis. A point has three rows: along the normal, and
    // along two sides. Point and Axis are for a contact, Effort is the place of a friction or of an order in the state (NoEffort: a stop).
    private sealed record Row(int Group, double[] Column, int OtherGroup, double[]? OtherColumn, double Target, Push? Push, double Start)
    {
        public int? Point { get; init; }

        public int Spot { get; init; }

        public Vector3D Axis { get; init; }

        public int Effort { get; init; }

        // The speed that an order wants, also when the joint stands.
        public double Wanted { get; init; }

        public bool IsNormal => Point is not null && Push is not null;

        public double Speed(double[][] speeds) => Dot(Column, speeds[Group]) + (OtherColumn is null ? 0 : Dot(OtherColumn, speeds[OtherGroup]));
    }

    // The speeds after the pushes, the pushes in N.s or N.m.s, the speed along each row for each push, and what each push does to its one or two groups.
    private sealed record Answer(double[][] Speeds, double[] Pushes, double[,] Rows, double[][] Own, double[]?[] Other)
    {
        // The part of the effort of each motor that its load gets.
        public double[] Parts { get; init; } = [];
    }

    // The rows and the answer of a piece, from the machine at its middle. The losses of each motor act in the way that agrees with the answer.
    private (List<Row> Rows, Answer? Answer) Solved(
        GroundState state, GroupState[] middle, List<Spot>[] spots, (double[][] Speeds, BodyMotion[][] Bodies)? ahead, double end, double whole, out MotionFault? fault)
    {
        var (ways, changes) = (FirstWays(state), new int[joints.Length]);
        while (true)
        {
            var found = Solved(state, middle, spots, ahead, end, whole, Parts(ways), [.. ways.Select(way => way == Way.Held)], out fault);
            if (found.Answer is null || HasChanged(ways, changes, state, found.Rows, found.Answer, end - state.Time) is not { } hasChanged)
            {
                fault ??= MotionFault.NotSolved;
                return (found.Rows, null);
            }
            if (!hasChanged)
                return found;
        }
    }

    private (List<Row> Rows, Answer? Answer) Solved(
        GroundState state, GroupState[] middle, List<Spot>[] spots, (double[][] Speeds, BodyMotion[][] Bodies)? ahead, double end, double whole, double[] parts, bool[] stands, out MotionFault? fault)
    {
        var size = end - state.Time;
        var bodies = Bodies(middle);
        if (Masses(middle, bodies, size, parts, out fault) is not { } masses)
            return ([], null);

        var free = new double[groups.Length][];
        for (var i = 0; i < groups.Length; i++)
        {
            var (linked, speeds) = (groups[i].Linked, state.Groups[i].Speeds);
            var root = bodies[i][linked.Held];
            var (needed, force, moment) = linked.Forces(Motions(middle[i]), root, Outside(i));
            var change = new double[speeds.Length];
            for (var joint = 0; joint < needed.Length; joint++)
                change[joint] = linked.Moves[joint] ? -size * needed[joint].Effort : 0;
            for (var line = 0; line < joints.Length; line++)
                if (joints[line].Group == i)
                    change[joints[line].Joint] += Impulse(line, parts[line], state, size);
            if (groups[i].IsFree)
            {
                moment -= (middle[i].Base.Position - root.Position).Cross(force);
                double[] efforts = [force.X, force.Y, force.Z, moment.X, moment.Y, moment.Z];
                for (var k = 0; k < 6; k++)
                    change[needed.Length + k] = -size * efforts[k];
            }
            free[i] = [.. speeds.Zip(masses[i].Solve(change), (speed, more) => speed + more)];
        }

        var rows = ContactRows(state, bodies, spots, state.Time + size / 2, end, size);

        // The pushes act at the middle of the piece, and the law of a contact holds at its end. A part that turns on its contact has another row there: without the
        // difference, the contact slips by a part of each step, and the size of the last piece decides the speed. The pass before gives the end.
        if (ahead is { } then)
            foreach (var (last, row) in ContactRows(state, then.Bodies, spots, end, end, size).Select((last, row) => (last, row)))
                rows[row] = rows[row] with { Target = last.Target + rows[row].Speed(then.Speeds) - last.Speed(then.Speeds) };
        var first = Bodies(state.Groups);
        for (var row = 0; row < rows.Count; row++)
            if (rows[row].IsNormal)
                rows[row] = rows[row] with { Target = rows[row].Target - Math.Max(0, shapes.At(rows[row].Point!.Value, rows[row].Spot, state.Time, first).Gap) / size };
        for (var i = 0; i < joints.Length; i++)
        {
            var (group, joint, friction, motor, _) = joints[i];
            var (column, most) = (Column(i, 1, state), size * parts[i]);
            if (friction > 0)
                rows.Add(new(group, column, 0, null, 0, new Push(PushKind.Bounded, most * friction), state.Efforts[2 * i] * most) { Effort = 2 * i });
            if (motor?.Order is { } order)
            {
                // The speed that the program wants at the end, and what is missing at the start, closed in one whole step.
                var wanted = order(end).Speed + motor.Closing(order(state.Time).Value - state.Groups[group].Values[joint], whole);
                rows.Add(new(group, column, 0, null, stands[i] ? 0 : wanted, new Push(PushKind.Bounded, most * motor.Stall), state.Efforts[2 * i + 1] * most) { Effort = 2 * i + 1, Wanted = wanted });
            }
        }
        rows.AddRange(Stops(state.Groups, true).SelectMany(stop => StopRows(stop, state, false)));
        return (rows, Push(rows, masses, free, Status, out fault) is { } answer ? answer with { Parts = parts } : null);
    }

    private ForceRecord[] Outside(int group) => [.. pushes.Where(push => push.Group == group).Select(push => push.Force)];

    // The work of a push in one second, in J/s: what it does when each speed alone is 1, for each speed.
    private double Power(GroundPush push, BodyMotion[][] bodies, double[][] speeds)
    {
        var (own, force) = (bodies[push.Group], push.Force);
        var place = own[force.Body].Position + own[force.Body].Turn * force.Point;
        double Of(int part) => MotionAt(new(push.Group, part), bodies, place).Zip(speeds[push.Group], (one, speed) =>
            speed * (one.Velocity.Dot(force.Force) + one.TurnRate.Dot(force.Moment))).Sum();
        return Of(force.Body) - (force.Against is { } against ? Of(against) : 0);
    }

    private static double Command(GroundMotor motor) => motor.Order is null ? motor.Command : 0;

    // The three rows of each spot that touches. The machine is at the time "at", and a floor that moves has its speed of the end of the piece. The search of the
    // pushes starts from the forces of the last step. Size 0 is a landing: these forces then tell nothing.
    private List<Row> ContactRows(GroundState state, BodyMotion[][] bodies, List<Spot>[] spots, double at, double end, double size)
    {
        var rows = new List<Row>();
        foreach (var (i, (spot, force, _)) in spots.SelectMany((own, i) => own.Select(spot => (i, spot))))
        {
            var (of, on) = (points[i].Of, points[i].Plane.On);
            var (place, normal, _) = shapes.At(i, spot, at, bodies);
            var columns = Columns(of, bodies, place);
            var others = on is { } carrier ? Columns(carrier, bodies, place) : null;
            var floor = points[i].Plane.Motion is { } motion ? GroundShapes.SpeedAt(motion(end), place) : default;
            var side = GroundShapes.Side(normal);
            foreach (var axis in new[] { normal, side, normal.Cross(side) })
            {
                double[] column = [.. columns.Select(speed => speed.Dot(axis))];
                double[]? other = others is null ? null : [.. others.Select(speed => -speed.Dot(axis))];
                if (other is not null && on!.Value.Group == of.Group)
                    (column, other) = ([.. column.Zip(other, (one, two) => one + two)], null);
                rows.Add(new(of.Group, column, on?.Group ?? 0, other, floor.Dot(axis), axis == normal ? new Push(PushKind.Contact, points[i].Friction) : null, force.Dot(axis) * size)
                {
                    Point = i,
                    Spot = spot,
                    Axis = axis,
                });
            }
        }
        return rows;
    }

    private IEnumerable<Vector3D> Columns(GroundPart part, BodyMotion[][] bodies, Vector3D place) => MotionAt(part, bodies, place).Select(column => column.Velocity);

    // How a place of a part moves, and how this part turns, when one speed of its group alone is 1.
    private (Vector3D Velocity, Vector3D TurnRate)[] MotionAt(GroundPart part, BodyMotion[][] bodies, Vector3D place)
    {
        var (linked, own) = (groups[part.Group].Linked, bodies[part.Group]);
        var joined = linked.Columns(own, part.Part, place);
        if (!groups[part.Group].IsFree)
            return [.. joined];
        var arm = place - own[linked.Held].Position - own[linked.Held].Turn * linked.MassOf(linked.Held).Centre;
        return [.. joined, .. Enumerable.Range(0, 6).Select(speed => LinkedParts.FreeColumn(speed, arm))];
    }

    // The mass that each group feels, with its rotors, the brake of its motors and its springs: they act on the speed at the end of the step.
    private SymmetricSolver[]? Masses(GroupState[] places, BodyMotion[][] bodies, double size, double[] parts, out MotionFault? fault)
    {
        fault = null;
        var masses = new SymmetricSolver[groups.Length];
        for (var i = 0; i < groups.Length; i++)
        {
            var linked = groups[i].Linked;
            var matrix = linked.MassMatrix(bodies[i], groups[i].IsFree ? places[i].Base.Position : null);
            for (var joint = 0; joint < linked.Moves.Count; joint++)
                if (!linked.Moves[joint])
                    matrix[joint, joint] = 1;
            for (var line = 0; line < joints.Length; line++)
                if (joints[line] is var joint && joint.Group == i)
                    matrix[joint.Joint, joint.Joint] += Mass(joint, parts[line], size);
            if (SymmetricSolver.Of(matrix) is not { } solver)
            {
                fault = MotionFault.AlmostNoMass;
                return null;
            }
            masses[i] = solver;
        }
        return masses;
    }

    // All the pushes in one solve.
    private static Answer? Push(List<Row> rows, SymmetricSolver[] masses, double[][] free, ValueState status, out MotionFault? fault)
    {
        var (matrix, own, other) = Answers(rows, masses);
        var answer = ContactSolver.Solve(matrix, Speeds(rows, free), Pushes(rows), status, [.. rows.Select(row => row.Start)]);
        fault = answer.IsSolved ? null : MotionFault.NotSolved;
        return answer.IsSolved ? new(Changed(free, answer.Pushes, own, other, rows), answer.Pushes, matrix, own, other) : null;
    }

    private static double[] Speeds(List<Row> rows, double[][] speeds) => [.. rows.Select(row => row.Speed(speeds) - row.Target)];

    private static Push[] Pushes(List<Row> rows) => [.. rows.Where(row => row.Push is not null).Select(row => row.Push!.Value)];

    // What each push does to the speed of each row, and to its one or two groups.
    private static (double[,] Rows, double[][] Own, double[]?[] Other) Answers(List<Row> rows, SymmetricSolver[] masses)
    {
        var (matrix, own, other) = (new double[rows.Count, rows.Count], new double[rows.Count][], new double[]?[rows.Count]);
        for (var i = 0; i < rows.Count; i++)
        {
            own[i] = masses[rows[i].Group].Solve(rows[i].Column);
            other[i] = rows[i].OtherColumn is { } column ? masses[rows[i].OtherGroup].Solve(column) : null;
            for (var before = 0; before <= i; before++)
                matrix[i, before] = matrix[before, i] = Along(rows[before], rows[i].Group, own[i]) + (other[i] is { } more ? Along(rows[before], rows[i].OtherGroup, more) : 0);
        }
        return (matrix, own, other);

        static double Along(Row row, int group, double[] change) =>
            (row.Group == group ? Dot(row.Column, change) : 0) + (row.OtherColumn is { } column && row.OtherGroup == group ? Dot(column, change) : 0);
    }

    private static double[][] Changed(double[][] speeds, double[] pushes, double[][] own, double[]?[] other, List<Row> rows)
    {
        double[][] after = [.. speeds.Select(group => (double[])group.Clone())];
        for (var i = 0; i < rows.Count; i++)
        {
            Add(after[rows[i].Group], own[i]);
            if (other[i] is { } more)
                Add(after[rows[i].OtherGroup], more);

            void Add(double[] group, double[] change)
            {
                for (var k = 0; k < group.Length; k++)
                    group[k] += change[k] * pushes[i];
            }
        }
        return after;
    }

    // Puts the points that carry load, and those that are below their plane, back on it. It changes no speed. When each push is almost 0, their sum
    // is only rounding, so the weight also says what a load is: a body that must leave the floor is not pulled back. Null: the step is too long for the motion.
    private GroupState[]? Corrected(GroupState[] places, List<Row> rows, Answer answer, double[] gaps, double size)
    {
        var load = rows.Select((row, i) => row.IsNormal ? Math.Abs(answer.Pushes[i]) : 0).Sum();
        int[] used = [.. Enumerable.Range(0, rows.Count).Where(i => rows[i].IsNormal && (answer.Pushes[i] > 1e-9 * Math.Max(load, WeightSize * size) || gaps[i] < 0))];
        if (used.Length == 0)
            return places;
        if (!used.All(i => Math.Abs(gaps[i]) <= LargestCorrection))
            return null;

        // Four corners of a block give one row too many, so a small number on the diagonal shares the correction.
        var matrix = new double[used.Length, used.Length];
        var mean = used.Average(i => answer.Rows[i, i]);
        for (var i = 0; i < used.Length; i++)
            for (var k = 0; k < used.Length; k++)
                matrix[i, k] = answer.Rows[used[i], used[k]] + (i == k ? 1e-9 * mean : 0);
        if (LinearSystem.Solve(matrix, [.. used.Select(i => -gaps[i])]) is not { } shifts)
            return null;
        var pushes = new double[rows.Count];
        for (var i = 0; i < used.Length; i++)
            pushes[used[i]] = shifts[i];
        var moved = Moved(places, Changed([.. places.Select(group => new double[group.Speeds.Length])], pushes, answer.Own, answer.Other, rows), 1, places);

        // Small gaps at places near each other can turn a part a lot, so the middle of a part counts too.
        return places.Zip(moved, (before, after) => (after.Base.Position - before.Base.Position).Length()).All(move => move <= LargestCorrection) ? moved : null;
    }

    // The groups after a time with these speeds. The speeds go with the result, or those of the last list.
    private GroupState[] Moved(GroupState[] places, double[][] speeds, double time, GroupState[]? keep = null)
    {
        var moved = new GroupState[places.Length];
        for (var i = 0; i < places.Length; i++)
        {
            var ((position, turn), values, _) = places[i];
            var count = values.Length;
            if (groups[i].IsFree)
                (position, turn) = (position + At(speeds[i], count) * time, turn.Turned(At(speeds[i], count + 3), time));
            moved[i] = new(new(position, turn), [.. values.Select((value, joint) => value + speeds[i][joint] * time)], keep?[i].Speeds ?? speeds[i]);
        }
        return moved;
    }

    private static Vector3D At(double[] numbers, int first) => new(numbers[first], numbers[first + 1], numbers[first + 2]);

    private static JointMotion[] Motions(GroupState group) => [.. group.Values.Select((value, joint) => new JointMotion(value, group.Speeds[joint], 0))];

    private BodyMotion[][] Bodies(GroupState[] states) => [.. groups.Zip(states, (group, state) =>
    {
        var (position, turn) = state.Base;
        var count = state.Values.Length;
        var arm = -(turn * group.Linked.MassOf(group.Linked.Held).Centre);
        var root = group.IsFree
            ? new BodyMotion(position + arm, turn, At(state.Speeds, count) + At(state.Speeds, count + 3).Cross(arm), At(state.Speeds, count + 3))
            : new BodyMotion(position + arm, turn, default, default);
        return group.Linked.Bodies(Motions(state), root);
    })];

    // What can still come to its plane: the lowest place of a point that does not touch, and for a rim that touches on its edge, the point opposite to the one
    // that touched at the start of the piece. This point comes to the plane when the rim falls flat. Null: it touches.
    private ShapePlace? Open(int point, double time, BodyMotion[][] bodies, Touching closed) =>
        !closed.Closed[point] ? shapes.At(point, GroundShapes.Lowest, time, bodies) : closed.IsOnEdge(point) ? shapes.Opposite(point, closed.Low[point], time, bodies) : null;

    private IEnumerable<int> Edges(Touching closed) => Enumerable.Range(0, points.Length).Where(closed.IsOnEdge);

    // The lowest place of a rim on its edge is no longer on the side that touched at the start of the piece.
    private bool HasFlipped(int point, Touching closed, double time, BodyMotion[][] bodies) =>
        (shapes.At(point, GroundShapes.Lowest, time, bodies).Place - shapes.Centre(point, bodies)).Dot(closed.Low[point]) <= 0;

    // How far each open point is over its plane, in m.
    private double[] Gaps(double time, BodyMotion[][] bodies, Touching closed) => [.. points.Select((_, i) =>
        Open(i, time, bodies, closed)?.Gap - (closed.IsOnEdge(i) ? StillTouch / 2 : closed.Under[i]) ?? double.PositiveInfinity)];

    // How fast each gap grows, in m/s.
    private double[] GapSpeeds(double time, BodyMotion[][] bodies, Touching closed) =>
        [.. points.Select((_, i) => Open(i, time, bodies, closed) is { } place ? shapes.Speed(i, place, time, bodies) : 0)];

    private double Kinetic(BodyMotion[][] bodies, GroupState[] states) =>
        groups.Select((group, i) => group.Linked.Energy(bodies[i]).Kinetic).Sum() + Rotors([.. states.Select(state => state.Speeds)]);

    // What the weight gave since the machine was at the origin, in J.
    private double Fall(BodyMotion[][] bodies) => groups.Select((group, i) => group.Linked.Fall(bodies[i])).Sum();

    private static double[][] Mean(double[][] first, double[][] last) => [.. first.Zip(last, (one, two) => one.Zip(two, (start, end) => (start + end) / 2).ToArray())];

    private static double Dot(double[] left, double[] right)
    {
        var sum = 0.0;
        for (var i = 0; i < left.Length; i++)
            sum += left[i] * right[i];
        return sum;
    }

    // The numbers are not too large for a step.
    private bool IsSmall(double[][] speeds, double size, out MotionFault? fault)
    {
        fault = !speeds.All(group => group.All(speed => Math.Abs(speed) <= LargestNumber)) ? MotionFault.TooLarge
            : speeds.Where((group, i) => groups[i].IsFree && At(group, group.Length - 3).Length() * size > LargestTurn
                || groups[i].Linked.IsPivot.Where((isPivot, joint) => isPivot && Math.Abs(group[joint]) * size > LargestTurn).Any()).Any() ? MotionFault.TooFast : null;
        return fault is null;
    }
}
