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
// Motor gives the motor for the side of each of its values, from -1 to 1: the stall torque, the free speed, the friction, the rotor, and the two efficiencies.
internal sealed record GroundDrive(string Name, int Joint, bool IsFree, Func<IReadOnlyList<double>, JointMotor>? Motor, string? Fault)
{
    // In rad or m. A play that nobody knows is 0 here: the line of its motor is then not "good".
    public double Play { get; init; }

    public const int Sides = 6;
}

// ADR-0821 (row S7.18, TASK-1652; docs/design/sheets/sol-chocs-marche.md, sections 6.2 to 6.6): the motion of a machine that nobody holds, on the floor of the project.
//
// One run has the middle of each value, and other values can give another motion. So a line is "good" only for a machine that stands, after each check of StandCase (ADR-0839), or that slides the same way in each run of Walks (ADR-0849). When a body can come down to the floor, 60 more runs change the
// start and each value that has a range (ADR-0829), and a machine that falls in each of them is refused. Begin reads the project in the section of the session, and Judge is the long part.
internal sealed class MotionGround
{
    public const string Line = "floor";
    public const string OneRun = "one calculation with the middle of each value: another value, or a small change of the start, can give another motion";
    public const string Walks = "the machine moves on the floor by less than the gap of the motion and ends on its feet, for each friction, bounce and order of the shocks, and from 60 other starts";
    public const string EachFriction = "each friction of the floor that has a run gives the same answer, but something slips, lands or leaves the floor, and a small change of the start can give another motion";
    public const string FrictionDecides = "the friction of the floor decides: with some of its values the machine falls, slips farther than the motion permits, or has no numbers";
    public const string NoNumbers = "the motion on the floor has no numbers: see the line of the floor";
    public const string HasSpring = "the stiffness of a spring is not known";
    public const string HasLosses = "a transmission that can hold its load alone is not calculated yet for a machine that moves on the floor";
    public const string NoMassHere = "a body of the machine has no mass that counts";
    public const string StartsBelow = "the machine starts below the floor";
    public const string UnknownFriction = "bodies touch, and their friction is not known";
    public const string HasShock = "a shock decides: the order of its contacts changes the motion, and nobody knows it";
    public const string NoBounce = "a body hits another one, and their bounce is not known";
    public const string OwnJoint = "the contact between the two bodies of a joint that moves";
    public const string HasCoupling = "a transmission on a joint with no motor is not calculated yet for a machine that moves on the floor";
    public const string MotorLimits = "the rated effort and the protections of a motor, for a machine that moves on the floor";
    public const string OnlyRound = "the faces of a body with a given ball or wheel: only this ball or this wheel touches";
    public const string AfterStop = "the contact with a body that stands still, after the instant at which the calculation stops";
    public const string NoFall = "no run of 60 shows a fall, but another start, or a run with no answer, can fall";
    public const string SomeFall = "the machine falls in some of 60 runs, and the other ones have no answer";
    public const string StartDecides = "a small change of the start decides if the machine falls";
    public const string EachFalls = "the machine falls in each of 60 runs: a body that does not stand on the floor comes down to it";
    public const string EachFallsSupposed = EachFalls + "; but a value is supposed";
    public const string WithNoFloor = "this word is for a machine with no floor, and what the floor does is not calculated";
    public const string RunNotVerified = "one or more of the 60 runs have no numbers that a person can use";
    public const string MiddleInRuns = "the ranges of the places and of the mass centres: each of the 60 runs has their middle. The 60 runs draw each other value inside its range, so a machine with a value at the end of its range can move in another way";
    public const string RotorOnGround = "the play of the gears, and the losses of a transmission in a shock, for a machine that moves on the floor";

    public const string ShockLine = "force of a shock";
    public const string Softness = "the force of a shock depends on how soft the leg is: the lowest force is for the softest leg, and the highest one for a ball that is the only part that bends";
    public const string NoHighest = "the force of a shock depends on how soft the leg is, and nobody knows the highest one: it needs a machine that nobody holds, a given ball and a known stiffness of its material";
    public const string PushInShock = "the push of the motors during a shock, in the force of the shock";

    // The row of the random numbers starts here for each machine, so each run of a check gives the same bytes.
    public const long Seed = 1;

    private readonly List<GroundBody> bodies = [];
    private readonly List<(int First, int Second, LowHigh Friction)> between = [];
    private readonly List<(Guid Id, (Vector3D Low, Vector3D High)? Box)> others = [];
    private Vector3D point;
    private Vector3D normal;
    private bool isFree;

    private MotionGround()
    {
    }

    // Null: no floor.
    public static MotionGround? Begin(Document document, IGeometryBackend backend, MachineReading reading, string? intendedPairs, CancellationToken ct)
    {
        if (reading.Floor is not { } floor || !reading.IsFree && reading.Held.Count == 0)
            return null;
        var ground = new MotionGround { point = new Vector3D(0, 0, floor.Height) * 1e-3, normal = new Vector3D(floor.NormalX, floor.NormalY, floor.NormalZ).Unit(), isFree = reading.IsFree };
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        foreach (var id in reading.Bodies.Select(body => body.Id))
        {
            ct.ThrowIfCancellationRequested();
            var (shape, contact) = (RealShape.InProject(document, backend, live[id]), reading.Contacts.First(item => item.BodyId == id));
            Vector3D[] corners = MachineReach.BoxOf(document, backend, live[id]) is { } box ? MachineReach.Corners(box) : [];

            // A ball or a wheel can be larger than the body. With no box of the body, there is no run, so the corners stay empty.
            if (corners.Length > 0 && contact.Shape?.Radius is not null && shape.Shape is { } round)
                corners = [.. corners, .. MachineReach.Corners(round)];
            // Nobody knows the direction of the push in the material, so the stiffest direction counts.
            LowHigh? young = null, contraction = null;
            if (contact.Shape?.Radius is not null && MakingResults.Of(document, live[id]).Making?.MaterialId is { } material && DataSheetResults.Find(document, material) is { } sheet)
            {
                var values = DataValues.InEffect(sheet).ToList();
                young = Highest("MPa", 1e6, "stiffnessBending", "stiffnessInPlane", "stiffnessAcross");
                contraction = Highest("1", 1, "sideContraction");

                LowHigh? Highest(string unit, double factor, params string[] keys)
                {
                    var sides = values.Where(value => keys.Contains(value.Key)).Select(value => DataValues.Numbers(value, unit)).ToList();
                    return sides.Count == 0 || sides.Any(side => (side.High ?? side.Value) is null) ? null : new(null, null, sides.Max(side => side.High ?? side.Value) * factor, sides.Min(side => side.State));
                }
            }

            ground.bodies.Add(new(id, shape, corners, contact, young, contraction));
        }

        // The two bodies of a joint are always at the same place, near its axis or its rail. Bodies that no joint moves apart do not touch more than at the start.
        var pieces = Enumerable.Range(0, reading.Bodies.Count + 1).ToArray();
        foreach (var link in reading.Joints.Select(joint => joint.Link).Where(link => JointKinds.Of(link.Kind, @fixed: true, pivot: false, slider: false)))
            pieces = Joined(pieces, link);
        var intended = CheckInterferenceQueryHandler.Intended(intendedPairs, [.. live.Keys]).Pairs ?? [];
        var conditions = MotionConditions.Of(document);
        for (var first = 1; first < pieces.Length; first++)
            for (var second = first + 1; second < pieces.Length; second++)
                if (pieces[first] != pieces[second] && !reading.Joints.Any(joint => (joint.Link.Parent, joint.Link.Child) == (first, second) || (joint.Link.Child, joint.Link.Parent) == (first, second))
                    && !intended.Contains(CheckInterferenceQueryHandler.Key(reading.Bodies[first - 1].Id, reading.Bodies[second - 1].Id)))
                    ground.between.Add((first, second, MotionConditions.Widened(
                        SurfaceFriction.BetweenParts(document, live[reading.Bodies[first - 1].Id], live[reading.Bodies[second - 1].Id]).Friction, conditions)));

        ground.others.AddRange(document.Bodies.Where(body => body.RoleOrPrint != BodyRecord.Excluded && !reading.Bodies.Any(own => own.Id == body.Handle.Id))
            .Select(body => (body.Handle.Id, MachineReach.BoxOf(document, backend, body))));
        return ground;

        static int[] Joined(int[] pieces, LinkedJoint link) => [.. pieces.Select(piece => piece == pieces[link.Child] ? pieces[link.Parent] : piece)];
    }

    // The reading of the machine has the friction with the floor, and not the one between two bodies, nor the stiffness of the material of a ball.
    public void AddTo(CalculationInputs inputs)
    {
        foreach (var value in bodies.SelectMany(body => new[] { body.Young, body.Contraction }))
        {
            inputs.Add(value?.High ?? value?.Value);
            inputs.Add(value?.State.ToString() ?? string.Empty);
        }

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

    // The motion that Judge found, or null when it has no numbers.
    public FloorMotion? Motion { get; private set; }

    // Judge writes it, with the bodies that it proved to be far away.
    public IReadOnlyList<string> NotCounted { get; private set; } = [];

    // True after a "good" of a machine that moves on the floor: its legs have no share of the load of a machine that stands.
    public bool IsWalk { get; private set; }

    // For a machine that stands: the highest effort that the floor can give to the motor of each leg, by the place of its joint, in N.m or N.
    public IReadOnlyDictionary<int, double> Legs { get; private set; } = new Dictionary<int, double>();

    // tell gets the part that is done, from 0 to 1. The size of a slice changes no number (GND-48).
    public List<ResultLine> Judge(Machine machine, MotionOrders orders, IReadOnlyList<GroundDrive> drives, double? gap, Action<double> tell, CancellationToken stop, int slice, int workers)
    {
        Motion = null;
        NotCounted = [OwnJoint, RotorOnGround, MotorLimits,
            .. bodies.Where(body => body.Contact.Shape?.Radius is not null).Select(body => body.Id).ToList() is { Count: > 0 } round ? [$"{OnlyRound}: {string.Join(", ", round)}"] : Array.Empty<string>()];
        if (Missing(machine, drives) is { } missing)
            return Without(Verdict.NotVerified, missing);

        var moved = drives.Where(drive => drive.Motor is not null).ToList();
        var scene = new GroundScene(machine, isFree, orders, bodies, between, moved, others, point, normal);
        var middle = scene.Middle(stop, part => tell(scene.CanFall ? part / 2 : part), slice);
        stop.ThrowIfCancellationRequested();
        var run = middle.Motion;
        if (middle.StartsBelow)
            return Without(Verdict.NotVerified, StartsBelow);
        if (middle.HasUnknown)
            return Without(Verdict.NotVerified, UnknownFriction, Needs(scene.Frictions(middle.Watch?.Touched ?? [], gap, stop, slice, workers)));
        if (middle.Close.Count > 0)
            return Without(Verdict.NotVerified, $"{MachineWords.CanTouch}: {string.Join(", ", middle.Close)}");

        // A run that stops has proved nothing about the rest of the way.
        if (others.Count > 0)
            NotCounted = [.. NotCounted, $"{(run.Numbers is null ? AfterStop : MachineWords.StandsStill)}: {string.Join(", ", others.Select(other => other.Id))}"];
        if (run.Numbers is null && scene.HasUnknownFriction && GroundRun.WordWithout(run.Fault!.Value) != Verdict.NotVerified)
            return Without(Verdict.NotVerified, UnknownFriction, Needs(scene.Frictions(middle.Watch?.Touched ?? [], gap, stop, slice, workers)));
        if (run.Numbers is null && run.Fault != MotionFault.Shock)
            return run.Fault == MotionFault.UnknownValue && middle.Status != ValueState.Unknown ? Without(Verdict.NotVerified, NoBounce)
                : run.Fault == MotionFault.UnknownShape && middle.Unknown is { } pair
                ? Without(Verdict.NotVerified, $"{(pair.Face is null ? "one body is in another one" : $"{MachineWords.UnknownFace} ({pair.Face})")}: {pair.First}, {pair.Second}")
                : Without(GroundRun.WordWithout(run.Fault!.Value), MotionCheck.TextOf(run.Fault.Value));

        Motion = run.Numbers is null ? null : middle.Log?.Motion([.. bodies.Select(body => body.Id)]);
        List<ResultNumber> shown = run.Numbers is not { } numbers ? [] : [.. isFree ? [new($"largest tilt of the body {bodies[0].Id}", numbers[0] / SineCosine.Degree, "deg"), new($"distance of the body {bodies[0].Id} from its start, at the end", numbers[1] * 1000, "mm")]
            : Array.Empty<ResultNumber>(), new("longest slip of a body on the floor", numbers.Skip(GroundScene.FirstSlip).Take(bodies.Count).Max() * 1000, "mm"),
            .. middle.Log?.LongestStep is { } step ? [new("largest slip of a body in one step", step * 1000, "mm")] : Array.Empty<ResultNumber>()];
        // One run has the middle of each value, and the hardest shock of its last step sizes.
        ResultLine[] shocks = middle.Watch?.Shock is { } shock && run.Numbers is not null ? [new(ShockLine, Verdict.Depends, double.IsPositiveInfinity(shock.High) ? NoHighest : Softness,
            [new("lowest force", shock.Low, "N"), .. double.IsPositiveInfinity(shock.High) ? Array.Empty<ResultNumber>() : [new("highest force", shock.High, "N")]])] : [];
        if (shocks.Length > 0)
            NotCounted = [.. NotCounted, PushInShock];

        // A machine that slides or lands is "good" only here: each run gives the same answer (ADR-0849).
        if (gap is { } limit && run.Numbers is not null && middle is { OtherSide: false, Watch.IsStill: false } && scene.Walks(limit, stop, slice, workers))
        {
            IsWalk = true;
            NotCounted = [.. NotCounted.Except([MotorLimits])];
            return [new(Line, Verdict.Good, Walks, shown), .. shocks];
        }

        var (word, reason) = (Verdict.Depends, run.Numbers is null ? HasShock : OneRun);
        if (scene.CanFall)
        {
            // The end of a range can give another motion than its middle, so the middle alone refuses nothing.
            var (state, ready) = (scene.StateOf(middle.Status), 0);
            var runs = RepeatedRuns.Of(Seed, scene.Numbers, state, workers, numbers =>
            {
                var one = scene.Word(numbers, stop, slice);
                lock (scene)
                    tell(0.5 + ++ready / 120.0);
                return one;
            });
            var falls = runs.Refused;
            (word, reason) = (runs.Word, runs.Word == Verdict.NotVerified ? RunNotVerified : falls.Count == 0 ? NoFall : runs.Words.Contains(Verdict.Good) ? StartDecides : falls.Count < runs.Words.Count ? SomeFall
                : runs.Word == Verdict.Refused ? EachFalls : EachFallsSupposed);
            shown.AddRange([new("runs", runs.Words.Count, "1"), new("falls", falls.Count, "1"), new("runs with no answer", runs.WithoutAnswer.Count, "1"), new("lowest risk", runs.LowestRisk * 100, "%"),
                new("highest risk", runs.HighestRisk * 100, "%"), new("seed of the runs", runs.Seed, "1")]);
            if (falls.Count > 0)
            {
                var (lift, first, second) = GroundScene.Change(runs.Starts[falls[0]]);
                shown.AddRange([new("first run that falls", falls[0] + 1, "1"), new("its start is higher by", lift * 1000, "mm"),
                    new("its turn around the first axis of the floor", first / SineCosine.Degree, "deg"), new("its turn around the second axis of the floor", second / SineCosine.Degree, "deg")]);
            }
            NotCounted = [.. NotCounted, MiddleInRuns];
        }

        // The middle of each value is a run of a machine that stands, so its lowest friction and the ends of its values can say more.
        if (run.Numbers is not null && middle is { OtherSide: false, Watch.IsStill: true } && scene.CanStand(drives.Any(drive => drive.IsFree)))
        {
            (var stands, var why, var friction, Legs) = scene.Stand(stop, slice, workers);
            if (friction is { } enough)
                shown.Add(new("friction that the machine needs", enough, "1"));

            // 60 other starts land on one corner after the other, and nobody knows such a shock. It is too slow to turn the machine over (StandCase), so only a fall counts here.
            if (reason is OneRun or NoFall)
                (word, reason) = reason is OneRun || stands == Verdict.Good ? (stands, why) : (word, $"{NoFall}; {why}");
            if (word == Verdict.Good)
            {
                // No run falls. Its lowest and its highest risk are for a machine that nobody proved to stand.
                NotCounted = [.. NotCounted.Except([MotorLimits])];
                return [new(Line, word, reason, [.. shown.Where(number => !number.Name.EndsWith("risk", StringComparison.Ordinal))])];
            }
        }

        // Something slips, or the friction is supposed: the other frictions of the floor can give another motion.
        var frictions = run.Numbers is not null && middle is not { OtherSide: false, Watch.IsStill: true } ? scene.Frictions(middle.Watch?.Touched ?? [], gap, stop, slice, workers) : null;
        shown.AddRange(Needs(frictions));
        if (frictions is { IsNone: false } && reason is OneRun)
            reason = frictions.IsEach ? EachFriction : FrictionDecides;

        return [new(Line, word, reason, shown), .. shocks,
            .. moved.Select((drive, index) => run.Numbers is null ? new(drive.Name, Verdict.Depends, NoNumbers, [])
                : run.Numbers[GroundScene.FirstSlip + bodies.Count + index] is var gapNow && JointKinds.Of(machine.Joints[drive.Joint].Link.Kind, @fixed: false, pivot: true, slider: false)
                ? Followed(index, gapNow, 1 / SineCosine.Degree, "deg") : Followed(index, gapNow, 1000, "mm"))];

        ResultLine Followed(int index, double most, double factor, string unit) => new(moved[index].Name, Verdict.Depends, OneRun, [new("largest gap to the order", most * factor, unit),
            .. middle.Log?.PartOf(index) is { } part ? [new(MotionCheck.PartOfMotor, part, "1")] : Array.Empty<ResultNumber>(),
            .. frictions?.MostGap(index) is { } other ? [new("with other frictions of the floor, the largest gap to the order", other * factor, unit)] : Array.Empty<ResultNumber>()]);

        // The friction that the motion needs, and the frictions that ran.
        ResultNumber[] Needs(GroundFrictions? all) => all is null ? [] : [.. all.Need is { } need && (isFree || gap is not null) ? [new(gap is null ? "lowest friction with which the machine does not fall" : "lowest friction with which the slip stays in the gap of the motion", need, "1")] : Array.Empty<ResultNumber>(),
            .. all.MostSlip is { } slip ? [new("with other frictions of the floor, the longest slip", slip * 1000, "mm")] : Array.Empty<ResultNumber>(), new("frictions with a run", all.Runs.Count, "1"), new("lowest friction with a run", all.Runs[0].Friction, "1"), new("highest friction with a run", all.Runs[^1].Friction, "1")];

        List<ResultLine> Without(Verdict word, string reason, params ResultNumber[] numbers) => [new(Line, word, reason, numbers),
            .. drives.Where(drive => !drive.IsFree).Select(drive => new ResultLine(drive.Name, drive.Fault is null ? word : Verdict.NotVerified, drive.Fault ?? NoNumbers, []))];
    }

    // What this calculation needs and does not have, or does not calculate.
    public string? Missing(Machine machine, IReadOnlyList<GroundDrive> drives)
        => drives.FirstOrDefault(drive => drive is { IsFree: false, Fault: not null }) is { } bad ? $"{bad.Name}: {bad.Fault}"
            : machine.Springs.Any(spring => spring.Stiffness is not { State: > ValueState.Unconfirmed }) ? HasSpring
            : drives.Any(drive => drive.IsFree && machine.Transmissions.Any(item => item.Driver == drive.Joint || item.Driven == drive.Joint)) ? HasCoupling
            : drives.Any(drive => drive.Motor is { } motor && motor([-1, -1, -1, -1, -1, -1]).Side is not { Forward: > 0, Back: > 0 }) ? HasLosses
            : machine.Parts.Skip(1).Any(part => part.Value is not { Mass: > 0 }) ? NoMassHere
            : bodies.FirstOrDefault(body => body.Shape.Shape is null || body.Corners.Length == 0) is { } body
                ? $"{body.Shape.Word ?? MachineWords.ShapeFault}{(body.Shape.Face is { } face ? $" ({face})" : string.Empty)}: {body.Id}" : null;
}

// ADR-0821 item 2: how near the moving bodies of a held machine come to the floor, at the places of the orders. A machine that touches it needs the ground in its calculation
// (MotionGround, ADR-0829), and TooNear is for the one that MotionGround does not calculate. MotionContact gives each place, at most 1 mm of way after the one before it.
internal sealed class FloorWalk(Document document, IGeometryBackend backend, MachineReading reading, MotionOrders orders)
{
    public const string TooNear = "a moving body comes to the floor, or nearer to it than the gaps that the motion permits, and the motion on the floor is not calculated";
    public const string StillOnFloor = "the contact of the floor with the bodies that do not move";

    // In mm: the way between two places.
    private const double Step = 1;

    private readonly Vector3D point = new Vector3D(0, 0, reading.Floor!.Height);
    private readonly Vector3D normal = new Vector3D(reading.Floor.NormalX, reading.Floor.NormalY, reading.Floor.NormalZ).Unit();
    private readonly Dictionary<Guid, (BodyRecord Record, SolidShape? Round, Vector3D[] Corners)> looks = [];
    private readonly Dictionary<Guid, SolidShape?> faces = [];
    private readonly HashSet<Guid> near = [];
    private readonly HashSet<Guid> touching = [];
    private readonly HashSet<Guid> old = [];

    // corners  the corners of the box of the body, in mm, at the place of the project.
    // moved    where the point of a body is at this place of the motion, in mm.
    public void Look(Guid body, IReadOnlyList<Vector3D> corners, Func<Guid, Vector3D, Vector3D> moved)
    {
        if (touching.Contains(body) || old.Contains(body))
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
        if (!IsAbove(need))
            near.Add(body);

        // Between two places, a point is at most half of the way from one of them.
        if (!IsAbove(Step / 2))
            touching.Add(body);

        bool IsAbove(double room) => own is not null && Lowest(own) > room && (look.Round is null || Lowest(look.Round) > room);

        double Lowest(SolidShape shape) => shape.Lowest(way) * 1000 + middle;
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

    // A moving body is at the floor, and the walk knows its shape.
    public bool IsNear => near.Count > 0 && old.Count == 0;

    // A moving body can touch the floor when each joint is exactly at its order.
    public bool IsTouching => touching.Count > 0 || old.Count > 0;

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
            if (JointKinds.Of(link.Kind, @fixed: false, pivot: true, slider: true))
            {
                var gap = MotionCheck.MostLate(reading.Motion, orders, part - 1, link.Kind);
                var (own, start) = (reading.Bodies[link.Parent - 1].Id, link.InParent.Position * 1000);
                var from = moved(own, start);
                way += gap * (JointKinds.Of(link.Kind, @fixed: false, pivot: true, slider: false) ? (at - from).Cross(moved(own, start + link.InParent.Turn * new Vector3D(0, 0, 1)) - from).Length() : 1000);
                turns += JointKinds.Of(link.Kind, @fixed: 0, pivot: gap, slider: 0);
            }

            part = link.Child == part ? link.Parent : link.Child;
        }

        // The turn of one joint takes the corner away from the axis of another one by no more than the way itself.
        return turns < 1 ? way / (1 - turns) : double.PositiveInfinity;
    }
}
