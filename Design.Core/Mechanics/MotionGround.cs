using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Analysis;
using Design.Core.Data;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Mechanics;

// A joint that can move, for the run on the ground. Joint is its place in the list of the machine. IsFree: it has no motor and no order, so it moves as the forces say.
internal sealed record GroundDrive(string Name, int Joint, bool IsFree, JointMotor? Motor, string? Fault);

// ADR-0821 (row S7.18, TASK-1652; docs/design/sheets/sol-chocs-marche.md, sections 6.2 to 6.6): the motion of a machine that nobody holds, on the floor of the project.
//
// One run has the middle of each value, and other values can give another motion. So no line is better than "it depends" (the repeated runs are row S7.19). A machine that falls is not
// refused: no record says which tilt is too much. Begin reads the project in the section of the session, and Judge is the long part.
internal sealed class MotionGround
{
    public const string Line = "floor";
    public const string OneRun = "one calculation with the middle of each value: another value, or a small change of the start, can give another motion";
    public const string NoNumbers = "the motion on the floor has no numbers: see the line of the floor";
    public const string HasSpring = "a spring is not calculated yet for a machine that moves on the floor";
    public const string HasLosses = "the losses of a transmission are not calculated yet for a machine that moves on the floor";
    public const string NoMassHere = "a body of the machine has no mass that counts";
    public const string StartsBelow = "the machine starts below the floor";
    public const string UnknownFriction = "bodies touch, and their friction is not known";
    public const string PassesStop = "a joint goes past its stop, and this calculation has no stops";
    public const string HasShock = "a shock decides: the order of its contacts changes the motion, and nobody knows it";
    public const string NoBounce = "a body hits another one, and their bounce is not known";
    public const string OwnJoint = "the contact between the two bodies of a joint that moves";
    public const string HasCoupling = "a transmission on a joint with no motor is not calculated yet for a machine that moves on the floor";
    public const string MotorLimits = "the rated effort and the protections of a motor, for a machine that moves on the floor";
    public const string OnlyRound = "the faces of a body with a given ball or wheel: only this ball or this wheel touches";
    public const string AfterStop = "the contact with a body that stands still, after the instant at which the calculation stops";
    public const string RotorOnGround = "the inertia of the rotors and the play of the gears, for a machine that moves on the floor";

    // In m: a start that is lower than this is in the floor. A stop that a joint passes by this, in m or rad, is passed.
    private const double Below = 1e-6;
    private const double PastStop = 1e-3;

    // Two boxes nearer than this can touch, in m.
    private const double Near = 1e-3;

    // The distance to the limit that decides the word is not known, because nothing gives a limit. So each number settles to this, in m and in rad.
    private const double Length = 1e-3;
    private const double Turn = 0.5 * SineCosine.Degree;

    private readonly List<Own> bodies = [];
    private readonly List<(int First, int Second, LowHigh Friction)> between = [];
    private readonly List<(Guid Id, (Vector3D Low, Vector3D High)? Box)> others = [];
    private Vector3D point;
    private Vector3D normal;

    private MotionGround()
    {
    }

    // One body of the machine. The shape and the corners of its box are at the place of the project, in m.
    private sealed record Own(Guid Id, RealShape Shape, Vector3D[] Corners, FloorContact Contact);

    // Null: no floor, or a body is held.
    public static MotionGround? Begin(Document document, IGeometryBackend backend, MachineReading reading, string? intendedPairs, CancellationToken ct)
    {
        if (!reading.IsFree || reading.Floor is not { } floor)
            return null;
        var ground = new MotionGround { point = new Vector3D(0, 0, floor.Height) * 1e-3, normal = new Vector3D(floor.NormalX, floor.NormalY, floor.NormalZ).Unit() };
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        foreach (var id in reading.Bodies.Select(body => body.Id))
        {
            ct.ThrowIfCancellationRequested();
            var (shape, contact) = (RealShape.InProject(document, backend, live[id]), reading.Contacts.First(item => item.BodyId == id));
            Vector3D[] corners = MachineReach.BoxOf(document, backend, live[id]) is { } box ? MachineReach.Corners(box) : [];

            // A ball or a wheel can be larger than the body. With no box of the body, there is no run, so the corners stay empty.
            if (corners.Length > 0 && contact.Shape?.Radius is not null && shape.Shape is { } round)
                corners = [.. corners, .. MachineReach.Corners(round)];
            ground.bodies.Add(new(id, shape, corners, contact));
        }

        // The two bodies of a joint are always at the same place, near its axis or its rail. Bodies that no joint moves apart do not touch more than at the start.
        var pieces = Enumerable.Range(0, reading.Bodies.Count + 1).ToArray();
        foreach (var link in reading.Joints.Select(joint => joint.Link).Where(link => link.Kind == JointKind.Fixed && link.Parent > 0))
            pieces = Joined(pieces, link);
        var intended = CheckInterferenceQueryHandler.Intended(intendedPairs, [.. live.Keys]).Pairs ?? [];
        for (var first = 1; first < pieces.Length; first++)
            for (var second = first + 1; second < pieces.Length; second++)
                if (pieces[first] != pieces[second] && !reading.Joints.Any(joint => (joint.Link.Parent, joint.Link.Child) == (first, second) || (joint.Link.Child, joint.Link.Parent) == (first, second))
                    && !intended.Contains(CheckInterferenceQueryHandler.Key(reading.Bodies[first - 1].Id, reading.Bodies[second - 1].Id)))
                    ground.between.Add((first, second, SurfaceFriction.BetweenParts(document, live[reading.Bodies[first - 1].Id], live[reading.Bodies[second - 1].Id]).Friction));

        ground.others.AddRange(document.Bodies.Where(body => body.RoleOrPrint != BodyRecord.Excluded && !reading.Bodies.Any(own => own.Id == body.Handle.Id))
            .Select(body => (body.Handle.Id, MachineReach.BoxOf(document, backend, body))));
        return ground;

        static int[] Joined(int[] pieces, LinkedJoint link) => [.. pieces.Select(piece => piece == pieces[link.Child] ? pieces[link.Parent] : piece)];
    }

    // The reading of the machine has the friction with the floor, and not the one between two bodies.
    public void AddTo(CalculationInputs inputs)
    {
        inputs.Add(between.Count);
        foreach (var (first, second, friction) in between)
        {
            inputs.Add(first);
            inputs.Add(second);
            inputs.Add(friction.Low);
            inputs.Add(friction.Value);
            inputs.Add(friction.High);
            inputs.Add(friction.State.ToString());
        }
    }

    // Judge writes it, with the bodies that it proved to be far away.
    public IReadOnlyList<string> NotCounted { get; private set; } = [];

    // tell gets the part that is done, from 0 to 1. The size of a slice changes no number (GND-48).
    public List<ResultLine> Judge(Machine machine, MotionOrders orders, IReadOnlyList<GroundDrive> drives, Action<double> tell, CancellationToken stop, int slice)
    {
        NotCounted = [OwnJoint, RotorOnGround, MotorLimits,
            .. bodies.Where(body => body.Contact.Shape?.Radius is not null).Select(body => body.Id).ToList() is { Count: > 0 } round ? [$"{OnlyRound}: {string.Join(", ", round)}"] : Array.Empty<string>()];
        if (Missing(machine, drives) is { } missing)
            return Without(Verdict.NotVerified, missing);

        // The ground of the machine is no part here: the first body has no joint to it. The frame of each body is at its mass centre, as the ground solver needs it.
        double WantedAt(int joint, double time) => orders.Joints.TryGetValue(joint, out var order) ? order.Wanted(time, time)!.Value.Value : machine.Joints[joint].Now;
        var masses = machine.Parts.Skip(1).ToList();
        Vector3D[] centres = [default, .. masses.Select(part => part.Value!.Value.Centre)];
        var links = machine.Joints.Skip(1).Select(joint => joint.Link).Select(link => link with
        {
            Parent = link.Parent - 1,
            Child = link.Child - 1,
            InParent = link.InParent with { Position = link.InParent.Position - centres[link.Parent] },
            InChild = link.InChild with { Position = link.InChild.Position - centres[link.Child] },
        }).ToList();
        var linked = new LinkedParts([.. masses.Select(part => new LinkedPart(part.Value!.Value with { Centre = default }, part.Status))], links, 0, new(centres[1], new(1, 0, 0, 0)), machine.Gravity);
        List<TouchingPart> parts = [new(Line, null, SolidShape.Plane(point, normal)),
            .. bodies.Select((body, index) => new TouchingPart(body.Id.ToString(), new(0, index), body.Shape.Shape!.From(centres[index + 1])))];
        var pairs = new List<TouchingPair>();
        var unknown = new HashSet<int>();
        for (var body = 0; body < bodies.Count; body++)
            Add(0, body + 1, bodies[body].Contact.Slide, bodies[body].Contact.Bounce is { State: > ValueState.Unconfirmed } bounce ? bounce.Value : null);
        foreach (var (first, second, friction) in between)
            Add(first, second, friction, null);
        var moved = drives.Where(drive => drive.Motor is not null).ToList();
        var step = new SolidStep([new(linked, true)], parts, pairs, [.. moved.Select(drive => new GroundJoint(0, drive.Joint - 1, drive.Motor!.Side.Friction,
            new(drive.Motor.Line.Stall, drive.Motor.Line.LastSpeed, time => drive.Motor.Order.Wanted(time, time)!.Value), drive.Motor.Status))]);
        var start = step.Start([[.. machine.Joints.Skip(1).Select((_, index) => WantedAt(index + 1, 0))]]);
        if (step.Bodies(start)[0].Where((body, index) => parts[index + 1].Shape.Lowest(body.Turn.Inverse() * normal) + normal.Dot(body.Position - point) < -Below).Any())
            return Without(Verdict.NotVerified, StartsBelow);

        // What one look at the motion cannot forget: a number of a later run does not take it away.
        var (hasUnknown, isPastStop, largestStep) = (false, false, 0.0);
        var swept = bodies.Select(body => (Low: body.Corners[0], High: body.Corners[0])).ToArray();
        Sweep(step.Bodies(start)[0], 0);

        // The tilt, the distance at the end, the slip of each body, and the distance of each joint to its order.
        double[] margins = [Turn, Length, .. bodies.Select(_ => Length), .. moved.Select(drive => IsPivot(drive) ? Turn : Length)];
        var run = GroundRun.Of(step, start, orders.End, Shortest(orders), margins, Read, stop, tell, slice);
        stop.ThrowIfCancellationRequested();

        if (hasUnknown)
            return Without(Verdict.NotVerified, UnknownFriction);
        if (isPastStop)
            return Without(Verdict.NotVerified, PassesStop);
        var room = Near + 2 * largestStep;
        if (others.Where(other => other.Box is not { } box || swept.Any(own => IsNear(own, box, room))).Select(other => other.Id).ToList() is { Count: > 0 } close)
            return Without(Verdict.NotVerified, $"{MachineWords.CanTouch}: {string.Join(", ", close)}");

        // A run that stops has proved nothing about the rest of the way.
        if (others.Count > 0)
            NotCounted = [.. NotCounted, $"{(run.Numbers is null ? AfterStop : MachineWords.StandsStill)}: {string.Join(", ", others.Select(other => other.Id))}"];
        if (run.Numbers is null && unknown.Count > 0 && GroundRun.WordWithout(run.Fault!.Value) != Verdict.NotVerified)
            return Without(Verdict.NotVerified, UnknownFriction);
        if (run.Numbers is not { } numbers)
            return run.Fault == MotionFault.UnknownValue && step.Status != ValueState.Unknown ? Without(Verdict.NotVerified, NoBounce)
                : run.Fault == MotionFault.UnknownShape && step.Unknown is { } pair
                ? Without(Verdict.NotVerified, $"{(pair.Face is null ? "one body is in another one" : $"{MachineWords.UnknownFace} ({pair.Face})")}: {pair.First}, {pair.Second}")
                : Without(GroundRun.WordWithout(run.Fault!.Value), run.Fault == MotionFault.Shock ? HasShock : MotionCheck.TextOf(run.Fault.Value));
        var slip = numbers.Skip(2).Take(bodies.Count).Max();
        return [new(Line, Verdict.Depends, OneRun, [new($"largest tilt of the body {bodies[0].Id}", numbers[0] / SineCosine.Degree, "deg"), new($"distance of the body {bodies[0].Id} from its start, at the end", numbers[1] * 1000, "mm"),
                new("longest slip of a body on the floor", slip * 1000, "mm")]),
            .. moved.Select((drive, index) => numbers[2 + bodies.Count + index] is var gap && IsPivot(drive)
                ? new ResultLine(drive.Name, Verdict.Depends, OneRun, [new("largest gap to the order", gap / SineCosine.Degree, "deg")])
                : new(drive.Name, Verdict.Depends, OneRun, [new("largest gap to the order", gap * 1000, "mm")]))];

        bool IsPivot(GroundDrive drive) => machine.Joints[drive.Joint].Link.Kind == JointKind.Pivot;

        void Add(int first, int second, LowHigh friction, double? bounce)
        {
            var isKnown = friction.State > ValueState.Unconfirmed;
            if (!isKnown)
                unknown.Add(pairs.Count);
            pairs.Add(new(first, second, friction.Value ?? ((friction.Low ?? 0) + (friction.High ?? 1)) / 2, isKnown ? friction.State : ValueState.Supposed, bounce));
        }

        double Along(BodyMotion body, Vector3D place)
        {
            var speed = SpeedOf(body, place);
            return (speed - normal * speed.Dot(normal)).Length();
        }

        void Read(GroundPiece piece, double[] all)
        {
            var (end, time) = (piece.End, piece.End.Time - piece.Start.Time);
            var (before, now) = (step.Bodies(piece.Start)[0], step.Bodies(end)[0]);
            var up = now[0].Turn * normal;
            all[0] = Math.Max(all[0], MeasureCurve.Angle(up.Dot(normal), up.Cross(normal).Length()));
            all[1] = (end.Groups[0].Base.Position - start.Groups[0].Base.Position).Length();

            var slips = new double[bodies.Count];
            for (var at = 0; at < end.Contacts.Length; at++)
            {
                var (contact, pair) = (end.Contacts[at], end.Names![at].Pair);
                if (!contact.IsClosed && !contact.IsLeaving)
                    continue;
                hasUnknown |= unknown.Contains(pair);
                if (!contact.IsClosed || pair >= bodies.Count)
                    continue;
                slips[pair] = Math.Max(slips[pair], (Along(before[pair], contact.Place) + Along(now[pair], contact.Place)) / 2);
            }

            for (var body = 0; body < bodies.Count; body++)
                all[2 + body] += slips[body] * time;
            Sweep(now, time);

            for (var index = 0; index < moved.Count; index++)
                all[2 + bodies.Count + index] = Math.Max(all[2 + bodies.Count + index], Math.Abs(end.Groups[0].Values[moved[index].Joint - 1] - WantedAt(moved[index].Joint, end.Time)));
            isPastStop |= machine.Joints.Skip(1).Zip(end.Groups[0].Values).Any(joint => joint.First.Link.Kind != JointKind.Fixed
                && (joint.Second < joint.First.Low - PastStop || joint.Second > joint.First.High + PastStop));
        }

        void Sweep(IReadOnlyList<BodyMotion> now, double time)
        {
            for (var body = 0; body < bodies.Count; body++)
            {
                foreach (var corner in bodies[body].Corners)
                {
                    var place = now[body].Position + now[body].Turn * (corner - centres[body + 1]);
                    var (low, high) = swept[body];
                    swept[body] = (new(Math.Min(low.X, place.X), Math.Min(low.Y, place.Y), Math.Min(low.Z, place.Z)), new(Math.Max(high.X, place.X), Math.Max(high.Y, place.Y), Math.Max(high.Z, place.Z)));
                    largestStep = Math.Max(largestStep, SpeedOf(now[body], place).Length() * time);
                }
            }
        }

        List<ResultLine> Without(Verdict word, string reason) => [new(Line, word, reason, []),
            .. drives.Where(drive => !drive.IsFree).Select(drive => new ResultLine(drive.Name, drive.Fault is null ? word : Verdict.NotVerified, drive.Fault ?? NoNumbers, []))];
    }

    // What this calculation needs and does not have, or does not calculate.
    private string? Missing(Machine machine, IReadOnlyList<GroundDrive> drives)
        => drives.FirstOrDefault(drive => drive is { IsFree: false, Fault: not null }) is { } bad ? $"{bad.Name}: {bad.Fault}"
            : machine.Springs.Count > 0 ? HasSpring
            : drives.Any(drive => drive.IsFree && machine.Transmissions.Any(item => item.Driver == drive.Joint || item.Driven == drive.Joint)) ? HasCoupling
            : drives.Any(drive => drive.Motor is { } motor && (motor.Side.Forward != 1 || motor.Side.Back != 1)) ? HasLosses
            : machine.Parts.Skip(1).Any(part => part.Value is not { Mass: > 0 }) ? NoMassHere
            : bodies.FirstOrDefault(body => body.Shape.Shape is null || body.Corners.Length == 0) is { } body
                ? $"{body.Shape.Word ?? MachineWords.ShapeFault}{(body.Shape.Face is { } face ? $" ({face})" : string.Empty)}: {body.Id}" : null;

    // The shortest time between two instants at which the order of one joint changes, or the whole motion.
    private static double Shortest(MotionOrders orders)
        => orders.Joints.Values.Select(order => order.Instants.Append(0).Append(orders.End).Distinct().Order().ToList()).SelectMany(times => times.Zip(times.Skip(1), (one, next) => next - one))
            .Where(time => time > 1e-9).Append(orders.End).Min();

    private static Vector3D SpeedOf(BodyMotion body, Vector3D place) => body.Velocity + body.TurnRate.Cross(place - body.Position);

    private static bool IsNear((Vector3D Low, Vector3D High) one, (Vector3D Low, Vector3D High) two, double room)
        => Math.Max(Math.Max(one.Low.X - two.High.X, two.Low.X - one.High.X), Math.Max(Math.Max(one.Low.Y - two.High.Y, two.Low.Y - one.High.Y), Math.Max(one.Low.Z - two.High.Z, two.Low.Z - one.High.Z))) <= room;
}

// ADR-0821 item 2: how near the moving bodies of a held machine come to the floor, at the places of the orders. A machine that touches it needs the ground in its calculation, and only a
// machine that nobody holds has it. MotionContact gives each place, at most 1 mm of way after the one before it.
internal sealed class FloorWalk(Document document, IGeometryBackend backend, MachineReading reading, MotionOrders orders)
{
    public const string TooNear = "a moving body comes to the floor, or nearer to it than the gaps that the motion permits: only a machine that nobody holds is calculated on the floor";
    public const string StillOnFloor = "the contact of the floor with the bodies that do not move";

    // In mm: the way between two places.
    private const double Step = 1;

    private readonly Vector3D point = new Vector3D(0, 0, reading.Floor!.Height);
    private readonly Vector3D normal = new Vector3D(reading.Floor.NormalX, reading.Floor.NormalY, reading.Floor.NormalZ).Unit();
    private readonly Dictionary<Guid, (BodyRecord Record, SolidShape? Round, Vector3D[] Corners)> looks = [];
    private readonly Dictionary<Guid, SolidShape?> faces = [];
    private readonly HashSet<Guid> near = [];
    private readonly HashSet<Guid> old = [];

    // corners  the corners of the box of the body, in mm, at the place of the project.
    // moved    where the point of a body is at this place of the motion, in mm.
    public void Look(Guid body, IReadOnlyList<Vector3D> corners, Func<Guid, Vector3D, Vector3D> moved)
    {
        if (near.Contains(body) || old.Contains(body))
            return;
        if (!looks.TryGetValue(body, out var look))
            looks[body] = look = Read(body, corners);
        if (old.Contains(body))
            return;
        corners = look.Corners;
        var need = Step + corners.Max(corner => Late(body, corner, moved));
        if (corners.Min(corner => Height(moved(body, corner))) > need)
            return;

        // The box is larger than the body, so its faces decide, and the ball or the wheel that a person gave too. The direction of the floor goes into the frame of the body, in m.
        if (!faces.TryGetValue(body, out var own))
            faces[body] = own = RealShape.FacesInProject(document, backend, look.Record).Shape;
        var middle = Height(moved(body, default));
        var way = new Vector3D(Height(moved(body, new(1, 0, 0))) - middle, Height(moved(body, new(0, 1, 0))) - middle, Height(moved(body, new(0, 0, 1))) - middle);
        if (!(own is not null && IsAbove(own) && (look.Round is null || IsAbove(look.Round))))
            near.Add(body);

        bool IsAbove(SolidShape shape) => shape.Lowest(way) * 1000 + middle > need;
    }

    // A ball or a wheel can be larger than the body, so the corners of its own box are added to the ones of the body, in mm.
    private (BodyRecord Record, SolidShape? Round, Vector3D[] Corners) Read(Guid body, IReadOnlyList<Vector3D> corners)
    {
        var record = document.Bodies.First(item => item.Handle.Id == body);
        if (ContactShapeResults.Of(document, record).Shape?.Radius is null)
            return (record, null, [.. corners]);
        if (RealShape.InProject(document, backend, record).Shape is not { } round)
        {
            old.Add(body);
            return (record, null, [.. corners]);
        }
        return (record, round, [.. corners, .. MachineReach.Corners(round).Select(corner => corner * 1000)]);
    }

    public ResultLine Line(string? fault) => fault is not null ? new(MotionGround.Line, Verdict.NotVerified, fault, [])
        : old.Count > 0 ? new(MotionGround.Line, Verdict.NotVerified, $"{MachineWords.OldContactShape}: {string.Join(", ", old)}", [])
        : near.Count > 0 ? new(MotionGround.Line, Verdict.NotVerified, $"{TooNear}: {string.Join(", ", near)}", []) : new(MotionGround.Line, Verdict.Good, null, []);

    private double Height(Vector3D place) => normal.Dot(place - point);

    // How far the corner can be from its place, in mm, when each joint is late or has its gap: the way for each unit of each joint, times what the motion permits.
    private double Late(Guid body, Vector3D corner, Func<Guid, Vector3D, Vector3D> moved)
    {
        var (way, turns, at) = (0.0, 0.0, moved(body, corner));
        for (var part = reading.Bodies.ToList().FindIndex(item => item.Id == body) + 1; part > 0;)
        {
            var link = reading.Joints[part - 1].Link;
            if (link.Kind != JointKind.Fixed)
            {
                var gap = MotionCheck.MostLate(reading.Motion, orders, part - 1, link.Kind);
                var (own, start) = (reading.Bodies[link.Parent - 1].Id, link.InParent.Position * 1000);
                var from = moved(own, start);
                way += gap * (link.Kind == JointKind.Pivot ? (at - from).Cross(moved(own, start + link.InParent.Turn * new Vector3D(0, 0, 1)) - from).Length() : 1000);
                turns += link.Kind == JointKind.Pivot ? gap : 0;
            }

            part = link.Child == part ? link.Parent : link.Child;
        }

        // The turn of one joint takes the corner away from the axis of another one by no more than the way itself.
        return turns < 1 ? way / (1 - turns) : double.PositiveInfinity;
    }
}
