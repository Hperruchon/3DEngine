using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Ground;

// The motion of free machines that touch the ground, one step at a time (docs/design/sheets/sol-chocs-marche.md, section 6.3). It takes the forces at the middle
// of the step. All the pushes of the step come from one solve: the contacts, the frictions of the joints and the motors. A push acts on the speed at the end of
// the step, so a part that holds has the speed 0 and does not creep.
public sealed class GroundStep
{
    // A point touches its plane below the first gap. A point that touched in the last step stays a contact up to the second one. In m.
    private const double Touch = 1e-7;
    private const double StillTouch = 1e-5;

    // A step does not put a point back on its plane by more than this, in m.
    private const double LargestCorrection = 1e-5;

    // A point that is deeper than this went through its plane in the step, in m. The search of its instant ends when the point is this near.
    private const double Through = -1e-9;
    private const double Arrived = 1e-8;

    // A point that comes to its plane faster than this gets a landing, in m/s.
    private const double Closing = 1e-9;

    // A point that goes down and up again in one piece is looked at when its lowest gap is below this part of its move. The curve of its gap comes from its two
    // places and its two speeds, and its error is much smaller than this for a turn below the limit.
    private const double PartOfDip = 1.0 / 16;

    // The limits of one step (sections 6.2 and 6.4). A landing and the way to it are two pieces.
    private const int MostHalvings = 3;
    private const int MostPieces = 400;
    private const int MostTrials = 60;

    // A part turns at most 1/16 of a turn in a step.
    private const double LargestTurn = Math.PI / 8;

    // In rad, m, rad/s or m/s. Our own sine refuses a larger angle.
    private const double LargestNumber = 1e6;

    private readonly GroundGroup[] groups;
    private readonly GroundPoint[] points;
    private readonly GroundJoint[] joints;

    public GroundStep(IReadOnlyList<GroundGroup> groups, IReadOnlyList<GroundPoint> points, IReadOnlyList<GroundJoint> joints)
    {
        (this.groups, this.points, this.joints) = ([.. groups], [.. points], [.. joints]);
        if (!points.All(point => Exists(point.Of) && (point.Plane.On is not { } on || Exists(on) && on != point.Of && point.Plane.Motion is null)))
            throw new ArgumentException("A point or a plane names a part that is not in the list, or a point touches its own part.", nameof(points));
        if (!points.All(point => point.Radius >= 0 && double.IsFinite(point.Radius) && Math.Abs(point.Plane.Normal.Length() - 1) < 1e-9))
            throw new ArgumentException("A radius is 0 or more, and a normal has the length 1.", nameof(points));
        if (!joints.All(joint => joint.Group >= 0 && joint.Group < groups.Count && joint.Joint >= 0 && joint.Joint < groups[joint.Group].Linked.Moves.Count
            && groups[joint.Group].Linked.Moves[joint.Joint]) || joints.DistinctBy(joint => (joint.Group, joint.Joint)).Count() != joints.Count)
            throw new ArgumentException("A joint is not in the list, is fixed or has two lines.", nameof(joints));
        if (!joints.All(joint => joint.Friction >= 0 && double.IsFinite(joint.Friction) && (joint.Motor is not { } motor
            || motor.Stall > 0 && motor.FreeSpeed > 0 && double.IsFinite(motor.Stall + motor.Brake) && Math.Abs(motor.Command) <= motor.Stall)))
            throw new ArgumentException("A friction is 0 or more. A motor has a largest effort and a free speed, and its command is not above this effort.", nameof(joints));

        // An unknown friction has no number to run with, so the word of its run is "not verified".
        Status = groups.Select(group => group.Linked.Status).Concat(points.Select(point => point.Status)).Concat(joints.Select(joint => joint.Status)).Append(ValueState.Standard).Min();
        WeightSize = groups.Sum(group => group.Linked.WholeWeight.Length());
    }

    // The weakest state of the numbers of the machine.
    public ValueState Status { get; }

    // The sum of the weights, in N.
    public double WeightSize { get; }

    private bool Exists(GroundPart part) => part.Group >= 0 && part.Group < groups.Length && part.Part >= 0 && part.Part < groups[part.Group].Linked.PartCount;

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
    public double Kinetic(GroundState state) => Kinetic(Bodies(state));

    // The same without the speed of the whole machine: the energy that a person who moves with its mass centre sees.
    internal double OwnKinetic(GroundState state)
    {
        var bodies = Bodies(state);
        var (mass, momentum) = (0.0, default(Vector3D));
        for (var i = 0; i < groups.Length; i++)
        {
            var (own, part) = groups[i].Linked.Momentum(bodies[i]);
            (mass, momentum) = (mass + own, momentum + part);
        }
        return Kinetic(bodies) - momentum.Dot(momentum) / (2 * mass);
    }

    // The pieces of the step that ends at the given time, in their order. Null with the reason: the step has no answer, and the word is "not verified".
    public List<GroundPiece>? Next(GroundState state, double end, out MotionFault? fault)
    {
        if (!(end > state.Time && double.IsFinite(end)))
            throw new ArgumentException("A step takes more than 0 s.", nameof(end));
        fault = MotionFault.UnknownValue;
        if (Status == ValueState.Unknown)
            return null;

        var (pieces, step) = (new List<GroundPiece>(), end - state.Time);
        while (state.Time < end)
        {
            if (pieces.Count == MostPieces)
            {
                fault = MotionFault.Limits;
                return null;
            }
            var gaps = Gaps(state.Time, Bodies(state.Groups));
            bool[] closed = [.. gaps.Select((gap, i) => gap <= Touch || state.Contacts[i].IsClosed && gap < StillTouch)];
            var piece = Land(state, closed, out fault);
            if (fault is not null)
                return null;
            if (piece is null)
            {
                for (var halvings = 0; halvings <= MostHalvings && piece is null; halvings++)
                {
                    var time = halvings == 0 ? end : state.Time + (end - state.Time) / (1 << halvings);
                    piece = UpToLanding(state, gaps, closed, time, step, out fault);
                }
                if (piece is null)
                    return null;
            }
            pieces.Add(piece);
            state = piece.End;
        }
        fault = null;
        return pieces;
    }

    // A piece that ends at the given time, or at the instant when the first open point comes to its plane (section 6.4), or where a point is the lowest: a point
    // that turns can go in and come out in one piece, and the gaps at its two ends do not show it.
    private GroundPiece? UpToLanding(GroundState state, double[] gaps, bool[] closed, double end, double whole, out MotionFault? fault)
    {
        for (var trial = 1; trial <= MostTrials; trial++)
        {
            if (UpToPlane(state, gaps, closed, end, whole, out var after, out fault) is not { } piece)
                return null;
            if (Lowest(piece, gaps, after, closed) is not { } time)
                return piece;
            end = time;
        }
        fault = MotionFault.Limits;
        return null;
    }

    // The first instant when an open point is the lowest, if it can be below its plane there. Null: no point goes down and up.
    private double? Lowest(GroundPiece piece, double[] before, double[] after, bool[] closed)
    {
        if (closed.All(touches => touches))
            return null;
        var (start, end, lowest) = (piece.Start.Time, piece.End.Time, double.PositiveInfinity);
        var (first, last) = (GapSpeeds(start, Bodies(piece.Start)), GapSpeeds(end, Bodies(piece.End)));
        for (var i = 0; i < closed.Length; i++)
        {
            if (closed[i] || !(first[i] < 0 && last[i] > 0))
                continue;

            // The curve of degree 3 through the two gaps, with the two speeds. Its slope goes from below 0 to above 0, so it has one lowest place.
            var (move, down, up) = (after[i] - before[i], first[i] * (end - start), last[i] * (end - start));
            var (square, cube) = (3 * move - 2 * down - up, down + up - 2 * move);
            var at = down / (-square - Math.Sqrt(Math.Max(0, square * square - 3 * cube * down)));
            var gap = before[i] + at * (down + at * (square + at * cube));
            if (gap <= PartOfDip * (Math.Min(before[i], after[i]) - gap))
                lowest = Math.Min(lowest, start + at * (end - start));
        }
        return lowest > start && lowest < end ? lowest : null;
    }

    private GroundPiece? UpToPlane(GroundState state, double[] gaps, bool[] closed, double end, double whole, out double[] after, out MotionFault? fault)
    {
        double Nearest(double[] at) => at.Where((_, i) => !closed[i]).DefaultIfEmpty(double.PositiveInfinity).Min();

        var piece = Piece(state, gaps, closed, end, whole, out after, out fault);
        if (piece is null || Nearest(after) >= Through)
            return piece;

        // The gap is above 0 at the first time and below it at the last one. A straight line between them gives the next trial, and each third trial is the middle.
        var (low, lowGap, high, highGap) = (state.Time, Nearest(gaps), end, Nearest(after));
        for (var trial = 1; trial <= MostTrials; trial++)
        {
            var time = trial % 3 == 0 ? (low + high) / 2 : low + (high - low) * (lowGap / (lowGap - highGap));
            if (!(time > low && time < high))
                time = (low + high) / 2;
            if (Piece(state, gaps, closed, time, whole, out after, out fault) is not { } part)
                return null;
            var gap = Nearest(after);
            if (gap >= Through && gap <= Arrived)
                return part;
            if (gap > 0)
                (low, lowGap) = (time, gap);
            else
                (high, highGap) = (time, gap);
        }
        fault = MotionFault.Limits;
        return null;
    }

    // One piece with one list of contacts. After: the gap of each point at its end, before the correction.
    private GroundPiece? Piece(GroundState state, double[] gaps, bool[] closed, double end, double whole, out double[] after, out MotionFault? fault)
    {
        after = [];
        var size = end - state.Time;
        double[][] start = [.. state.Groups.Select(group => group.Speeds)];
        var (speeds, rows, answer) = (start, new List<Row>(), default(Answer));

        // The first pass predicts the speeds at the end, and the second one corrects them.
        for (var pass = 0; pass < 2; pass++)
        {
            if (!IsSmall(speeds, size, out fault))
                return null;
            var middle = Moved(state.Groups, Mean(start, speeds), size / 2);
            (rows, answer) = Solved(state, middle, closed, gaps, end, whole, out fault);
            if (answer is null)
                return null;
            speeds = answer.Speeds;
        }
        if (!IsSmall(speeds, size, out fault))
            return null;
        var pushes = answer!.Pushes;

        var mean = Mean(start, speeds);
        GroupState[] places = [.. Moved(state.Groups, mean, size).Zip(speeds, (group, speed) => group with { Speeds = speed })];
        var bodies = Bodies(places);
        after = Gaps(end, bodies);
        var fall = Fall(bodies);
        if (Corrected(places, rows, answer, after, size) is not { } corrected)
        {
            fault = MotionFault.TooFast;
            return null;
        }

        var (contacts, efforts) = (new ContactState[points.Length], new double[2 * joints.Length]);
        for (var i = 0; i < closed.Length; i++)
            contacts[i] = new(closed[i], default);
        for (var row = 0; row < rows.Count; row++)
        {
            if (rows[row].Point is { } point)
                contacts[point] = contacts[point] with { Force = contacts[point].Force + rows[row].Axis * (pushes[row] / size) };
            else
                efforts[rows[row].Effort] = pushes[row] / size;
        }
        bodies = Bodies(corrected);
        var work = rows.Select((row, i) => pushes[i] * row.Speed(mean)).Sum() + joints.Where(joint => joint.Motor is not null).Sum(joint =>
            size * (Command(joint.Motor!) - joint.Motor!.Brake * speeds[joint.Group][joint.Joint]) * mean[joint.Group][joint.Joint]);
        return new(state, new(end, corrected, contacts, efforts), false, new(fall - Fall(Bodies(state.Groups)), work, 0, Fall(bodies) - fall), Kinetic(bodies));
    }

    // A point that is new on its plane, and that still comes nearer, gets one push with no duration (ADR-0402 item 2). The others that touch push back in the same
    // solve. A friction or a motor has a limit, so it gives nothing in no time. Null with no fault: nothing lands.
    private GroundPiece? Land(GroundState state, bool[] closed, out MotionFault? fault)
    {
        fault = null;
        var lands = closed.Select((touches, i) => touches && !state.Contacts[i].IsClosed).ToArray();
        if (!lands.Contains(true))
            return null;
        double[][] before = [.. state.Groups.Select(group => group.Speeds)];
        var bodies = Bodies(state.Groups);
        var rows = ContactRows(state, bodies, closed, state.Time, state.Time, 0);
        if (!rows.Any(row => row.IsNormal && lands[row.Point!.Value] && row.Speed(before) - row.Target < -Closing))
            return null;

        if (Masses(state.Groups, bodies, 0, out fault) is not { } masses || Push(rows, masses, before, out fault) is not { } answer)
            return null;
        GroupState[] after = [.. state.Groups.Zip(answer.Speeds, (group, speeds) => group with { Speeds = speeds })];
        var mean = Mean(before, answer.Speeds);
        return new(
            state, state with { Groups = after, Contacts = [.. state.Contacts.Select((contact, i) => contact with { IsClosed = closed[i] })] },
            true, new(0, 0, rows.Select((row, i) => answer.Pushes[i] * row.Speed(mean)).Sum(), 0), Kinetic(Bodies(after)));
    }

    // One push: how it acts on the speeds of one group or of two, and the speed that it wants along its axis. A point has three rows: along the normal, and
    // along two sides. Point and Axis are for a contact, Effort is the place of a friction or of an order in the state.
    private sealed record Row(int Group, double[] Column, int OtherGroup, double[]? OtherColumn, double Target, Push? Push, double Start)
    {
        public int? Point { get; init; }

        public Vector3D Axis { get; init; }

        public int Effort { get; init; }

        public bool IsNormal => Point is not null && Push is not null;

        public double Speed(double[][] speeds) => Dot(Column, speeds[Group]) + (OtherColumn is null ? 0 : Dot(OtherColumn, speeds[OtherGroup]));
    }

    // The speeds after the pushes, the pushes in N.s or N.m.s, the speed along each row for each push, and what each push does to its one or two groups.
    private sealed record Answer(double[][] Speeds, double[] Pushes, double[,] Rows, double[][] Own, double[]?[] Other);

    // The rows and the answer of a piece, from the machine at its middle.
    private (List<Row> Rows, Answer? Answer) Solved(
        GroundState state, GroupState[] middle, bool[] closed, double[] gaps, double end, double whole, out MotionFault? fault)
    {
        var size = end - state.Time;
        var bodies = Bodies(middle);
        if (Masses(middle, bodies, size, out fault) is not { } masses)
            return ([], null);

        var free = new double[groups.Length][];
        for (var i = 0; i < groups.Length; i++)
        {
            var (linked, speeds) = (groups[i].Linked, state.Groups[i].Speeds);
            var root = bodies[i][linked.Held];
            var (needed, force, moment) = linked.Forces(Motions(middle[i]), root, []);
            var change = new double[speeds.Length];
            for (var joint = 0; joint < needed.Length; joint++)
                change[joint] = linked.Moves[joint] ? -size * needed[joint].Effort : 0;
            foreach (var joint in joints.Where(joint => joint.Group == i && joint.Motor is not null))
                change[joint.Joint] += size * (Command(joint.Motor!) - joint.Motor!.Brake * speeds[joint.Joint]);
            if (groups[i].IsFree)
            {
                moment -= (middle[i].Base.Position - root.Position).Cross(force);
                double[] efforts = [force.X, force.Y, force.Z, moment.X, moment.Y, moment.Z];
                for (var k = 0; k < 6; k++)
                    change[needed.Length + k] = -size * efforts[k];
            }
            free[i] = [.. speeds.Zip(masses[i].Solve(change), (speed, more) => speed + more)];
        }

        var rows = ContactRows(state, bodies, closed, state.Time + size / 2, end, size);
        for (var row = 0; row < rows.Count; row++)
            if (rows[row].IsNormal)
                rows[row] = rows[row] with { Target = rows[row].Target - Math.Max(0, gaps[rows[row].Point!.Value]) / size };
        for (var i = 0; i < joints.Length; i++)
        {
            var (group, joint, friction, motor, _) = joints[i];
            var column = new double[state.Groups[group].Speeds.Length];
            column[joint] = 1;
            if (friction > 0)
                rows.Add(new(group, column, 0, null, 0, new Push(PushKind.Bounded, size * friction), state.Efforts[2 * i] * size) { Effort = 2 * i });
            if (motor?.Order is { } order)
            {
                // The speed that the program wants at the end, and what is missing at the start, closed in one whole step.
                var target = order(end).Speed + (order(state.Time).Value - state.Groups[group].Values[joint]) / whole;
                rows.Add(new(group, column, 0, null, target, new Push(PushKind.Bounded, size * motor.Stall), state.Efforts[2 * i + 1] * size) { Effort = 2 * i + 1 });
            }
        }
        return (rows, Push(rows, masses, free, out fault));
    }

    private static double Command(GroundMotor motor) => motor.Order is null ? motor.Command : 0;

    // The three rows of each closed contact. The machine is at the time "at", and a floor that moves has its speed of the end of the piece. The search of the
    // pushes starts from the forces of the last step. Size 0 is a landing: these forces then tell nothing.
    private List<Row> ContactRows(GroundState state, BodyMotion[][] bodies, bool[] closed, double at, double end, double size)
    {
        var rows = new List<Row>();
        for (var i = 0; i < points.Length; i++)
        {
            if (!closed[i])
                continue;
            var (of, on) = (points[i].Of, points[i].Plane.On);
            var (_, normal) = Plane(points[i].Plane, at, bodies);
            var place = Centre(points[i], bodies) - normal * points[i].Radius;
            var columns = Columns(of, bodies, place);
            var others = on is { } carrier ? Columns(carrier, bodies, place) : null;
            var floor = points[i].Plane.Motion is { } motion ? SpeedAt(motion(end), place) : default;
            var side = (Math.Abs(normal.X) < 0.6 ? new Vector3D(1, 0, 0) : new Vector3D(0, 1, 0)).Cross(normal).Unit();
            foreach (var axis in new[] { normal, side, normal.Cross(side) })
            {
                double[] column = [.. columns.Select(speed => speed.Dot(axis))];
                double[]? other = others is null ? null : [.. others.Select(speed => -speed.Dot(axis))];
                if (other is not null && on!.Value.Group == of.Group)
                    (column, other) = ([.. column.Zip(other, (one, two) => one + two)], null);
                rows.Add(new(of.Group, column, on?.Group ?? 0, other, floor.Dot(axis), axis == normal ? new Push(PushKind.Contact, points[i].Friction) : null, state.Contacts[i].Force.Dot(axis) * size)
                {
                    Point = i,
                    Axis = axis,
                });
            }
        }
        return rows;
    }

    private Vector3D[] Columns(GroundPart part, BodyMotion[][] bodies, Vector3D place)
    {
        var (linked, own) = (groups[part.Group].Linked, bodies[part.Group]);
        var joined = linked.Columns(own, part.Part, place).Select(column => column.Velocity);
        if (!groups[part.Group].IsFree)
            return [.. joined];
        var arm = place - own[linked.Held].Position - own[linked.Held].Turn * linked.MassOf(linked.Held).Centre;
        return [.. joined, .. Enumerable.Range(0, 6).Select(speed => LinkedParts.FreeColumn(speed, arm).Velocity)];
    }

    // The mass that each group feels, with the brake of its motors: it acts on the speed at the end of the step.
    private SymmetricSolver[]? Masses(GroupState[] places, BodyMotion[][] bodies, double size, out MotionFault? fault)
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
            foreach (var joint in joints.Where(joint => joint.Group == i && joint.Motor is not null))
                matrix[joint.Joint, joint.Joint] += size * joint.Motor!.Brake;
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
    private static Answer? Push(List<Row> rows, SymmetricSolver[] masses, double[][] free, out MotionFault? fault)
    {
        var (matrix, own, other) = (new double[rows.Count, rows.Count], new double[rows.Count][], new double[]?[rows.Count]);
        for (var i = 0; i < rows.Count; i++)
        {
            own[i] = masses[rows[i].Group].Solve(rows[i].Column);
            other[i] = rows[i].OtherColumn is { } column ? masses[rows[i].OtherGroup].Solve(column) : null;
            for (var before = 0; before <= i; before++)
                matrix[i, before] = matrix[before, i] = Along(rows[before], rows[i].Group, own[i]) + (other[i] is { } more ? Along(rows[before], rows[i].OtherGroup, more) : 0);
        }
        var answer = ContactSolver.Solve(
            matrix, [.. rows.Select(row => row.Speed(free) - row.Target)], [.. rows.Where(row => row.Push is not null).Select(row => row.Push!.Value)], [.. rows.Select(row => row.Start)]);
        fault = answer.IsSolved ? null : MotionFault.NotSolved;
        return answer.IsSolved ? new(Changed(free, answer.Pushes, own, other, rows), answer.Pushes, matrix, own, other) : null;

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
        int[] used = [.. Enumerable.Range(0, rows.Count).Where(i => rows[i].IsNormal && (answer.Pushes[i] > 1e-9 * Math.Max(load, WeightSize * size) || gaps[rows[i].Point!.Value] < 0))];
        if (used.Length == 0)
            return places;
        if (!used.All(i => Math.Abs(gaps[rows[i].Point!.Value]) <= LargestCorrection))
            return null;

        // Four corners of a block give one row too many, so a small number on the diagonal shares the correction.
        var matrix = new double[used.Length, used.Length];
        var mean = used.Average(i => answer.Rows[i, i]);
        for (var i = 0; i < used.Length; i++)
            for (var k = 0; k < used.Length; k++)
                matrix[i, k] = answer.Rows[used[i], used[k]] + (i == k ? 1e-9 * mean : 0);
        if (LinearSystem.Solve(matrix, [.. used.Select(i => -gaps[rows[i].Point!.Value])]) is not { } shifts)
            return null;
        var pushes = new double[rows.Count];
        for (var i = 0; i < used.Length; i++)
            pushes[used[i]] = shifts[i];
        return Moved(places, Changed([.. places.Select(group => new double[group.Speeds.Length])], pushes, answer.Own, answer.Other, rows), 1, places);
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

    private (Vector3D Point, Vector3D Normal) Plane(GroundPlane plane, double time, BodyMotion[][] bodies) =>
        (plane.On is { } on ? bodies[on.Group][on.Part] : plane.Motion?.Invoke(time)) is { } frame
            ? (frame.Position + frame.Turn * plane.Point, frame.Turn * plane.Normal) : (plane.Point, plane.Normal);

    private static Vector3D Centre(GroundPoint point, BodyMotion[][] bodies)
    {
        var body = bodies[point.Of.Group][point.Of.Part];
        return body.Position + body.Turn * point.Centre;
    }

    private static Vector3D SpeedAt(BodyMotion body, Vector3D place) => body.Velocity + body.TurnRate.Cross(place - body.Position);

    // How far each point is over its plane, in m.
    private double[] Gaps(double time, BodyMotion[][] bodies) => [.. points.Select(point =>
    {
        var (place, normal) = Plane(point.Plane, time, bodies);
        return normal.Dot(Centre(point, bodies) - place) - point.Radius;
    })];

    // How fast each gap grows, in m/s.
    private double[] GapSpeeds(double time, BodyMotion[][] bodies) => [.. points.Select(point =>
    {
        var (centre, (_, normal)) = (Centre(point, bodies), Plane(point.Plane, time, bodies));
        var plane = point.Plane.On is { } on ? SpeedAt(bodies[on.Group][on.Part], centre) : point.Plane.Motion is { } motion ? SpeedAt(motion(time), centre) : default;
        return normal.Dot(SpeedAt(bodies[point.Of.Group][point.Of.Part], centre) - plane);
    })];

    private double Kinetic(BodyMotion[][] bodies) => groups.Select((group, i) => group.Linked.Energy(bodies[i]).Kinetic).Sum();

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
