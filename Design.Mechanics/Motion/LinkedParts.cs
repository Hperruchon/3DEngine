using Design.Values;

namespace Design.Mechanics.Motion;

// The mass of a part, in the frame of the part, and the weakest state of its numbers (ADR-0801 item 4).
public readonly record struct LinkedPart(BodyMass Mass, ValueState Status);

// Fixed: the two parts move as one. Pivot: a turn about the axis z of the joint. Slider: a move along this axis.
public enum JointKind { Fixed, Pivot, Slider }

// A place and a turn in the frame of a part, or in the world.
public readonly record struct JointFrame(Vector3D Position, UnitQuaternion Turn);

// A joint between two parts, which are numbers in the list of parts. With the value 0, InParent and InChild are one place and one turn. The child
// then turns or moves along the axis z of InParent. The caller puts the half turn "Flip" of the drawing in InChild. Id names the joint in a result.
public readonly record struct LinkedJoint(string Id, JointKind Kind, int Parent, int Child, JointFrame InParent, JointFrame InChild);

// The value of a joint, its speed and its acceleration, in rad or in m. An angle keeps its full turns. A fixed joint has 0, 0, 0.
public readonly record struct JointMotion(double Value, double Speed, double Acceleration);

// What passes through a joint at one instant, from the parent to the child.
//
// Effort      along the axis of the joint, in N.m for a pivot and in N for a slider. A positive effort pushes the value up.
// Drive       this effort as a force: what the motor, the spring, the friction and the stop of the joint give together. It takes the place of
//             their own records (ADR-0801 item 3), so nobody adds it to them.
// Reaction    what holds the two parts together, without Drive. A fixed joint has this force only.
//
// The two forces have one status: the weakest state of the parts that the joint carries and of the outside forces on them. It is "unknown" too
// when a number is not finite, or when its square is not. Effort then proves nothing.
public readonly record struct JointForce(double Effort, ForceRecord Drive, ForceRecord Reaction);

// Parts that joints link to one part that something holds still (docs/design/sheets/pieces-reliees.md, sections 3.2 and 3.5). The links have no loop.
public sealed class LinkedParts
{
    private static readonly Vector3D Axis = new(0, 0, 1);

    private readonly LinkedPart[] parts;
    private readonly LinkedJoint[] joints;
    private readonly int held;
    private readonly JointFrame place;
    private readonly Vector3D gravity;

    // The joints from the held part to the tips, with the part on each side: Near is on the side of the held part.
    private readonly List<(int Joint, int Near, int Far)> order = [];

    // For each part, the joints between it and the held part: these joints carry it.
    private readonly int[][] carriers;

    // The held part is any part of the list, and place is its place in the world. Gravity is the acceleration of a free fall, in m/s2.
    public LinkedParts(IReadOnlyList<LinkedPart> parts, IReadOnlyList<LinkedJoint> joints, int held, JointFrame place, Vector3D gravity)
    {
        (this.parts, this.joints, this.held, this.place, this.gravity) = ([.. parts], [.. joints], held, place, gravity);
        if (!Exists(held) || joints.Any(joint => !Exists(joint.Parent) || !Exists(joint.Child)))
            throw new ArgumentException("A joint or the holder names a part that is not in the list.");
        if (!parts.All(part => HasMass(part.Mass)))
            throw new ArgumentException("A mass or an inertia is negative or is not a number.", nameof(parts));

        carriers = [.. parts.Select(_ => Array.Empty<int>())];
        var reached = new HashSet<int> { held };
        var next = new Queue<int>(reached);
        while (next.TryDequeue(out var near))
        {
            for (var joint = 0; joint < joints.Count; joint++)
            {
                if (joints[joint].Parent != near && joints[joint].Child != near)
                    continue;
                var far = joints[joint].Parent == near ? joints[joint].Child : joints[joint].Parent;
                if (!reached.Add(far))
                    continue;
                order.Add((joint, near, far));
                carriers[far] = [.. carriers[near], joint];
                next.Enqueue(far);
            }
        }
        if (reached.Count != parts.Count)
            throw new ArgumentException("No joint links a part to the held part.", nameof(joints));
        if (order.Count != joints.Count)
            throw new ArgumentException("The joints make a loop.", nameof(joints));
        Moves = [.. joints.Select(joint => joint.Kind != JointKind.Fixed)];
        WeightSize = gravity.Length() * Math.Sqrt(parts.Sum(part => part.Mass.Mass));
    }

    // For each joint, if it moves: a pivot or a slider.
    public IReadOnlyList<bool> Moves { get; }

    // The weight never gives a joint a larger effort than this size, times the root of the mass that the joint feels.
    public double WeightSize { get; }

    // The held part. A machine that nothing holds moves this part itself, with six speeds more, and gives its motion as "root" (section 6.1 of the sheet
    // sol-chocs-marche). Its place in the constructor is then the place at the start.
    internal int Held => held;

    internal JointFrame Place => place;

    internal BodyMass MassOf(int part) => parts[part].Mass;

    internal int PartCount => parts.Length;

    internal IEnumerable<bool> IsPivot => joints.Select(joint => joint.Kind == JointKind.Pivot);

    internal ValueState Status => parts.Min(part => part.Status);

    // In N.
    internal Vector3D WholeWeight => gravity * parts.Sum(part => part.Mass.Mass);

    // What the weight gives when each mass goes from the origin of the world to its place, in J.
    internal double Fall(ReadOnlySpan<BodyMotion> bodies)
    {
        var sum = 0.0;
        for (var part = 0; part < parts.Length; part++)
            sum += parts[part].Mass.Mass * gravity.Dot(bodies[part].Position + bodies[part].Turn * parts[part].Mass.Centre);
        return sum;
    }

    // The limits of each part between two states, when each speed changes in a straight line from the first list to the last one. The way is that of Move, with
    // sizes in place of vectors. IsFree: the held part has the last six speeds of each list. Its place then goes with its mass centre, and one straight move turns
    // it (UnitQuaternion.Turned), which adds less than the square of its turn rate.
    internal PathLimit[] Limits(double[] values, double[] first, double[] last, double time, bool isFree)
    {
        double Most(int joint) => Math.Max(Math.Abs(first[joint]), Math.Abs(last[joint]));
        double Change(int joint) => Math.Abs(last[joint] - first[joint]) / time;

        // Turn change: the largest change of the turn rate alone.
        var (limits, changes) = (new PathLimit[parts.Length], new double[parts.Length]);
        if (isFree)
        {
            static Vector3D At(double[] speeds, int from) => new(speeds[from], speeds[from + 1], speeds[from + 2]);
            var (speed, turn) = (joints.Length, joints.Length + 3);
            var rate = Math.Max(At(first, turn).Length(), At(last, turn).Length());
            changes[held] = (At(last, turn) - At(first, turn)).Length() / time + rate * rate;
            limits[held] = new PathLimit(Math.Max(At(first, speed).Length(), At(last, speed).Length()), (At(last, speed) - At(first, speed)).Length() / time, rate, changes[held] + rate * rate)
                .At(parts[held].Mass.Centre.Length());
        }
        foreach (var (index, near, far) in order)
        {
            var joint = joints[index];
            var (one, two) = far == joint.Child ? (joint.InParent, joint.InChild) : (joint.InChild, joint.InParent);
            var ((speed, change), (turn, turnChange)) = joint.Kind switch
            {
                JointKind.Slider => ((Most(index), Change(index)), (0.0, 0.0)),
                JointKind.Pivot => ((0.0, 0.0), (Most(index), Change(index))),
                _ => default,
            };
            var slide = joint.Kind == JointKind.Slider ? Math.Abs(values[index]) + speed * time : 0;
            var limit = limits[near].At(one.Position.Length() + slide);
            var rate = limit.Turn + turn;
            changes[far] = changes[near] + turnChange + limit.Turn * turn;
            limits[far] = new PathLimit(limit.Speed + speed, limit.Acceleration + change + 2 * limit.Turn * speed, rate, changes[far] + rate * rate).At(two.Position.Length());
        }
        return limits;
    }

    private bool Exists(int part) => part >= 0 && part < parts.Length;

    // A mass and an inertia of 0 or more. Two points in one part have no inertia about their line, and a turn can round this 0 to a little less.
    private static bool HasMass(BodyMass body)
    {
        var (xx, yy, zz) = (body.Inertia.XX, body.Inertia.YY, body.Inertia.ZZ);
        var least = (xx + yy + zz) * -1e-12;
        return body.Mass >= 0 && xx >= least && yy >= least && zz >= least;
    }

    // Where each part is and how it moves, one motion for each joint. The held part does not move.
    public BodyMotion[] Bodies(ReadOnlySpan<JointMotion> motions) => Bodies(motions, Still);

    internal BodyMotion[] Bodies(ReadOnlySpan<JointMotion> motions, BodyMotion root) => [.. Move(motions, root).Select(part => part.Motion)];

    private BodyMotion Still => new(place.Position, place.Turn, default, default);

    // How a point of a part moves, and how this part turns, when one joint alone moves with the speed 1: one column for each joint. The point is in the
    // world. A joint that does not carry the part gives 0, and a fixed joint too.
    public (Vector3D Velocity, Vector3D TurnRate)[] Columns(ReadOnlySpan<BodyMotion> bodies, int part, Vector3D point)
    {
        var columns = new (Vector3D, Vector3D)[joints.Length];
        foreach (var joint in carriers[part])
            columns[joint] = Column(bodies, joint, point);
        return columns;
    }

    private (Vector3D Velocity, Vector3D TurnRate) Column(ReadOnlySpan<BodyMotion> bodies, int index, Vector3D point)
    {
        var joint = joints[index];
        var parent = bodies[joint.Parent];
        var axis = parent.Turn * (joint.InParent.Turn * Axis);

        // The joint carries its parent when the held part is on the side of the child. The parent then moves, the other way.
        if (carriers[joint.Parent].Contains(index))
            axis = -axis;
        return joint.Kind switch
        {
            JointKind.Pivot => (axis.Cross(point - parent.Position - parent.Turn * joint.InParent.Position), axis),
            JointKind.Slider => (axis, default),
            _ => default,
        };
    }

    // A joint, with the direction of its value in the world.
    internal (LinkedJoint Joint, Vector3D Axis) JointAt(ReadOnlySpan<BodyMotion> bodies, int index)
        => (joints[index], bodies[joints[index].Parent].Turn * (joints[index].InParent.Turn * Axis));

    // The effort that the weight of all the parts gives to each joint.
    internal double[] WeightOnJoints(ReadOnlySpan<BodyMotion> bodies)
    {
        var efforts = new double[joints.Length];
        for (var part = 0; part < parts.Length; part++)
        {
            foreach (var (joint, column) in Columns(bodies, part, bodies[part].Position + bodies[part].Turn * parts[part].Mass.Centre).Index())
                efforts[joint] += column.Velocity.Dot(gravity) * parts[part].Mass.Mass;
        }

        return efforts;
    }

    // The acceleration of the origin of each part, and that of its turn, when each joint keeps its speed and the held part stands still.
    internal (Vector3D Origin, Vector3D Turn)[] SpeedAccelerations(ReadOnlySpan<BodyMotion> bodies)
    {
        var all = new (Vector3D Origin, Vector3D Turn)[parts.Length];
        foreach (var (index, near, far) in order)
        {
            var ((origin, turn), from, to) = (all[near], bodies[near], bodies[far]);

            // The point of the near part where the joint gives the motion to the far part: the axis of a pivot, or the place of the far part on a slider.
            var parent = bodies[joints[index].Parent];
            var joint = joints[index].Kind == JointKind.Slider ? to.Position : parent.Position + parent.Turn * joints[index].InParent.Position;
            var (arm, back) = (joint - from.Position, to.Position - joint);
            var slide = joints[index].Kind == JointKind.Slider ? to.Velocity - from.Velocity - from.TurnRate.Cross(arm) : default;
            var farTurn = turn + from.TurnRate.Cross(to.TurnRate - from.TurnRate);
            all[far] = (origin + turn.Cross(arm) + from.TurnRate.Cross(from.TurnRate.Cross(arm)) + from.TurnRate.Cross(slide) * 2
                + farTurn.Cross(back) + to.TurnRate.Cross(to.TurnRate.Cross(back)), farTurn);
        }

        return all;
    }

    // The mass that the joints feel (3.6): the effort of a joint for the acceleration 1 of another one. Each joint moves the parts that it carries as one
    // body. A fixed joint moves nothing, so its row and its column are 0.
    public double[,] MassMatrix(ReadOnlySpan<BodyMotion> bodies) => MassMatrix(bodies, null);

    // With a point, the held part is free. Six columns come after the joints: its three moves, and its three turns about this point.
    internal double[,] MassMatrix(ReadOnlySpan<BodyMotion> bodies, Vector3D? about)
    {
        var carried = new BodyMass[parts.Length];
        for (var part = 0; part < parts.Length; part++)
            carried[part] = parts[part].Mass.MovedBy(bodies[part].Turn, bodies[part].Position);

        var size = joints.Length + (about is null ? 0 : 6);
        var matrix = new double[size, size];
        for (var i = order.Count - 1; i >= 0; i--)
        {
            var (index, near, far) = order[i];
            var (mass, centre, inertia) = carried[far];
            var own = Column(bodies, index, centre);
            var (push, turn) = (own.Velocity * mass, inertia * own.TurnRate);
            foreach (var other in carriers[far])
            {
                var column = Column(bodies, other, centre);
                matrix[index, other] = matrix[other, index] = column.Velocity.Dot(push) + column.TurnRate.Dot(turn);
            }
            for (var free = joints.Length; free < size; free++)
            {
                var column = FreeColumn(free - joints.Length, centre - about!.Value);
                matrix[index, free] = matrix[free, index] = column.Velocity.Dot(push) + column.TurnRate.Dot(turn);
            }
            carried[near] += carried[far];
        }
        var whole = carried[held];
        for (var row = joints.Length; row < size; row++)
        {
            var (velocity, turnRate) = FreeColumn(row - joints.Length, whole.Centre - about!.Value);
            var (push, turn) = (velocity * whole.Mass, whole.Inertia * turnRate);
            for (var column = joints.Length; column <= row; column++)
            {
                var other = FreeColumn(column - joints.Length, whole.Centre - about.Value);
                matrix[row, column] = matrix[column, row] = other.Velocity.Dot(push) + other.TurnRate.Dot(turn);
            }
        }
        return matrix;
    }

    // How a point moves, and how the machine turns, when the held part alone moves with one of its six speeds. The arm goes from the centre of its turns to
    // the point.
    internal static (Vector3D Velocity, Vector3D TurnRate) FreeColumn(int speed, Vector3D arm)
    {
        var axis = new Vector3D(speed % 3 == 0 ? 1 : 0, speed % 3 == 1 ? 1 : 0, speed % 3 == 2 ? 1 : 0);
        return speed < 3 ? (axis, default) : (axis.Cross(arm), axis);
    }

    // In kg.m/s, with the whole mass.
    internal (double Mass, Vector3D Momentum) Momentum(ReadOnlySpan<BodyMotion> bodies)
    {
        var (mass, momentum) = (0.0, default(Vector3D));
        for (var part = 0; part < parts.Length; part++)
        {
            var (own, body) = (parts[part].Mass, bodies[part]);
            (mass, momentum) = (mass + own.Mass, momentum + (body.Velocity + body.TurnRate.Cross(body.Turn * own.Centre)) * own.Mass);
        }
        return (mass, momentum);
    }

    // The energy of the motion, in J, and what the weight gives to it at this instant, in W.
    public (double Kinetic, double WeightPower) Energy(ReadOnlySpan<BodyMotion> bodies)
    {
        var (kinetic, momentum) = (0.0, default(Vector3D));
        for (var part = 0; part < parts.Length; part++)
        {
            var (_, turn, velocity, turnRate) = bodies[part];
            var (mass, centre, inertia) = parts[part].Mass;
            var speed = velocity + turnRate.Cross(turn * centre);
            kinetic += (speed.Dot(speed) * mass + turnRate.Dot(inertia.TurnedBy(turn) * turnRate)) / 2;
            momentum += speed * mass;
        }
        return (kinetic, gravity.Dot(momentum));
    }

    // The force in each joint, when the parts move with the given motions (3.5). It goes from the tips to the held part. The weight is in it, so the
    // outside forces do not hold the weight. They hold no motor, spring or friction of a joint either: Effort is what these must give.
    public JointForce[] Forces(ReadOnlySpan<JointMotion> motions, IReadOnlyList<ForceRecord> outside) => Forces(motions, Still, outside).Joints;

    // With what the held part must get for this motion: a force, and a moment about its origin.
    internal (JointForce[] Joints, Vector3D Force, Vector3D Moment) Forces(
        ReadOnlySpan<JointMotion> motions, BodyMotion root, IReadOnlyList<ForceRecord> outside)
    {
        var moving = Move(motions, root);

        // What a part, with the parts that it carries, must get from the joint on its near side: a force, and a moment about the origin of the part.
        var needs = new (Vector3D Force, Vector3D Moment)[parts.Length];
        var states = new ValueState[parts.Length];
        for (var part = 0; part < parts.Length; part++)
        {
            var (motion, acceleration, turnAcceleration) = moving[part];
            var mass = parts[part].Mass;
            var centre = motion.Turn * mass.Centre;
            var inertia = mass.Inertia.TurnedBy(motion.Turn);
            var force = (acceleration + turnAcceleration.Cross(centre) + motion.TurnRate.Cross(motion.TurnRate.Cross(centre))) * mass.Mass;
            needs[part] = (force, centre.Cross(force) + inertia * turnAcceleration + motion.TurnRate.Cross(inertia * motion.TurnRate));
            states[part] = parts[part].Status;
        }
        foreach (var record in outside)
        {
            if (!Exists(record.Body) || record.Against is { } other && !Exists(other))
                throw new ArgumentException($"The force {record.Source} names a part that is not in the list.", nameof(outside));
            var arm = moving[record.Body].Motion.Turn * record.Point;
            Take(record.Body, arm, record.Force, record.Moment, record.Status);
            if (record.Against is { } against)
                Take(against, moving[record.Body].Motion.Position + arm - moving[against].Motion.Position, -record.Force, -record.Moment, record.Status);
        }

        var results = new JointForce[joints.Length];
        for (var i = order.Count - 1; i >= 0; i--)
        {
            var (index, near, far) = order[i];
            var joint = joints[index];
            var (force, moment) = needs[far];
            Take(near, moving[far].Motion.Position - moving[near].Motion.Position, -force, -moment, states[far]);

            // The force on the child, at the joint. When the child is the near part, it gets the opposite of what the parent gets.
            var child = moving[joint.Child].Motion;
            moment += (moving[far].Motion.Position - child.Position - child.Turn * joint.InChild.Position).Cross(force);
            if (far != joint.Child)
                (force, moment) = (-force, -moment);

            var axis = moving[joint.Parent].Motion.Turn * (joint.InParent.Turn * Axis);
            var effort = joint.Kind switch { JointKind.Pivot => axis.Dot(moment), JointKind.Slider => axis.Dot(force), _ => 0 };
            var push = joint.Kind == JointKind.Slider ? axis * effort : default;
            var turn = joint.Kind == JointKind.Pivot ? axis * effort : default;
            var status = double.IsFinite(force.Dot(force) + moment.Dot(moment)) ? states[far] : ValueState.Unknown;
            ForceRecord Record(Vector3D recordForce, Vector3D recordMoment) =>
                new(joint.Child, joint.Parent, joint.InChild.Position, recordForce, recordMoment, null, null, null, joint.Id, status);
            results[index] = new(effort, Record(push, turn), Record(force - push, moment - turn));
        }
        return (results, needs[held].Force, needs[held].Moment);

        // A part gets a force from another cause than the joint on its near side, so this joint gives less.
        void Take(int part, Vector3D arm, Vector3D force, Vector3D moment, ValueState status)
        {
            needs[part] = (needs[part].Force - force, needs[part].Moment - moment - arm.Cross(force));
            states[part] = status < states[part] ? status : states[part];
        }
    }

    // The acceleration is that of the origin of the frame, less the free fall: a part that stands still pushes on its holder as one that goes up. So
    // the weight enters one time.
    private readonly record struct MovingPart(BodyMotion Motion, Vector3D Acceleration, Vector3D TurnAcceleration);

    // From the held part to the tips.
    private MovingPart[] Move(ReadOnlySpan<JointMotion> motions, BodyMotion root)
    {
        if (motions.Length != joints.Length)
            throw new ArgumentException("Each joint needs one motion.", nameof(motions));

        var moving = new MovingPart[parts.Length];

        // The mass centre of the held part keeps its speed, so its origin has an acceleration when the part turns.
        var centre = root.Turn * parts[held].Mass.Centre;
        moving[held] = new(root, -gravity - root.TurnRate.Cross(root.TurnRate.Cross(centre)), default);
        foreach (var (index, near, far) in order)
        {
            var joint = joints[index];
            var (motion, acceleration, turnAcceleration) = moving[near];

            // A joint whose child is on the side of the held part goes the other way: the two frames change places, and the value has the other sign.
            var (value, speed, change) = motions[index];
            var (first, second) = (joint.InParent, joint.InChild);
            if (far != joint.Child)
                (value, speed, change, first, second) = (-value, -speed, -change, second, first);
            var (slide, turn) = joint.Kind switch
            {
                JointKind.Pivot => (default, new JointMotion(value, speed, change)),
                JointKind.Slider => (new JointMotion(value, speed, change), default),
                JointKind.Fixed when motions[index] == default => (default(JointMotion), default(JointMotion)),
                _ => throw new ArgumentException($"The joint {joint.Id} is fixed or has no known kind, so it has no motion.", nameof(motions)),
            };

            // To the joint, as a point that slides on the near part.
            var frame = motion.Turn * first.Turn;
            var axis = frame * Axis;
            var arm = motion.Turn * first.Position + axis * slide.Value;
            var position = motion.Position + arm;
            var velocity = motion.Velocity + motion.TurnRate.Cross(arm) + axis * slide.Speed;
            acceleration += turnAcceleration.Cross(arm) + motion.TurnRate.Cross(motion.TurnRate.Cross(arm))
                + axis * slide.Acceleration + motion.TurnRate.Cross(axis) * (2 * slide.Speed);

            // The turn, then back from the joint to the origin of the far part.
            turnAcceleration += axis * turn.Acceleration + motion.TurnRate.Cross(axis) * turn.Speed;
            var turnRate = motion.TurnRate + axis * turn.Speed;
            var farTurn = frame * UnitQuaternion.About(Axis, turn.Value) * second.Turn.Inverse();
            var back = -(farTurn * second.Position);
            moving[far] = new(
                new(position + back, farTurn, velocity + turnRate.Cross(back), turnRate),
                acceleration + turnAcceleration.Cross(back) + turnRate.Cross(turnRate.Cross(back)),
                turnAcceleration);
        }
        return moving;
    }
}
