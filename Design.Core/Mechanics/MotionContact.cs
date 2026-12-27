using System.Globalization;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0815 item 5 (row S3.6, TASK-1640; docs/design/sheets/pieces-reliees.md, section 4): if a body passes through another one at the places of the orders.
//
// The places come from the orders, and CheckPoses gives the class of each pair. Between two places that follow each other, the way of a corner of the box of a moving body is at most
// 1 mm long and a pivot turns at most 10 degrees. The way counts, not its two ends: two joints can bring a corner back to its place.
// The first part runs in the section of the session, because it copies each shape at each place.
internal sealed class MotionContact
{
    public const string Line = "contact";
    public const string NotFinished = "the check of the contacts is not finished";
    public const string ShapeNotKnown = "a moving body has no shape that the check of the contacts can read";
    public const string HeldMoves = "a joint moves the held body in the check of the contacts, because the held body is its second body";
    public const string TooLong = "the motion has too many places, or its bodies have too many faces, for the check of the contacts";

    // The places that one check reads, and the pieces of the moving bodies in all of them: the section of the session copies them. A longer motion gives a word for its first part only.
    internal const int MostPlaces = 400;
    internal const long MostPieces = 100_000;

    // Above it, nobody counts the places.
    private const int MostCounted = 20_000;

    private const double Step = 1;
    private const double Turn = 10 * SineCosine.Degree;

    // In mm: a held body that moves less than this did not move.
    private const double SamePlace = 1e-6;

    // Each place that the check reads, and the last instant that has the place before it.
    private readonly List<(double Before, double Time)> times = [];
    private readonly List<Func<CancellationToken, QueryHandlerResult>> parts = [];
    private readonly List<(Guid Id, int Place, JointKind Kind, JointOrder Order)> joints = [];
    private readonly HashSet<Guid> own = [];
    private string? fault;
    private FloorWalk? floor;
    private bool isFree;
    private bool hasFreeJoint;

    private MotionContact()
    {
    }

    public static MotionContact Begin(Document document, IGeometryBackend backend, MachineReading reading, MotionOrders orders, string? intendedPairs, CancellationToken ct)
    {
        var contact = new MotionContact();
        contact.isFree = reading.IsFree;
        contact.own.UnionWith(reading.Bodies.Select(body => body.Id));
        contact.hasFreeJoint = reading.Joints.Where((joint, place) => JointKinds.Of(joint.Link.Kind, @fixed: false, pivot: true, slider: true) && !orders.Joints.ContainsKey(place)).Any();
        contact.floor = reading.Floor is null || reading.IsFree || reading.Held.Count == 0 ? null : new FloorWalk(document, backend, reading, orders);
        contact.fault = contact.Prepare(document, backend, reading, orders, intendedPairs, ct);
        return contact;
    }

    private string? Prepare(Document document, IGeometryBackend backend, MachineReading reading, MotionOrders orders, string? intendedPairs, CancellationToken ct)
    {
        if (orders.Fault is not null)
            return orders.Fault;
        if (reading.Transmissions.Any(item => item.Driver != item.Driven))
            return MotionCheck.MovesAnother;
        foreach (var (place, order) in orders.Joints.OrderBy(item => item.Key))
            joints.Add((reading.Joints[place].JointId!.Value, place, reading.Joints[place].Link.Kind, order));

        var bodies = document.Bodies.ToDictionary(body => body.Handle.Id);
        var moving = new List<(Guid Id, BodyPlacement Now, Vector3D[] Corners, List<int> Joints)>();
        var pieces = 1L;
        foreach (var body in reading.Bodies.Where(body => body.Moves))
        {
            if (MachineReach.BoxOf(document, backend, bodies[body.Id]) is not { } box)
                return ShapeNotKnown;
            pieces += CheckInterferenceQueryHandler.Prepare(document, backend, bodies[body.Id]).Part!.Pieces;
            moving.Add((body.Id, Placements.Of(bodies[body.Id]), [.. Enumerable.Range(0, 8).Select(corner => new Vector3D(
                ((corner & 1) == 0 ? box.Low : box.High).X, ((corner & 2) == 0 ? box.Low : box.High).Y, ((corner & 4) == 0 ? box.Low : box.High).Z) * 1000)], JointsOf(body.Id)));
        }

        var most = Math.Clamp(MostPieces / pieces, 1, MostPlaces);

        // Each time with the values of the joints and, for each corner of a moving body, how far one unit of each joint moves it.
        var (count, last) = (0, At(0));
        if (last.Fault is not null)
            return last.Fault;
        List<string> poses = [last.Pose];
        times.Add((0, 0));
        double[] limits = [.. joints.SelectMany(joint => joint.Order.Instants).Append(orders.End).Distinct().Order()];
        foreach (var limit in limits)
        {
            if (Between(At(limit)) is { } reason)
                return reason;
        }

        count++;
        Total = count;
        foreach (var some in poses.Chunk(CheckPosesQueryHandler.PoseLimit))
            parts.Add(new CheckPosesQueryHandler().Begin(new CheckPosesQuery { Poses = string.Join('|', some), IntendedPairs = intendedPairs }, document, backend, ct));
        return null;

        // Adds the places after the last one, up to this one.
        string? Between(Moment end)
        {
            var waiting = new Stack<Moment>([end]);
            while (waiting.TryPeek(out var next))
            {
                ct.ThrowIfCancellationRequested();
                if (next.Fault is not null)
                    return next.Fault;
                if (!IsNear(last, next) && next.Time - last.Time > 1e-9 * orders.End)
                {
                    waiting.Push(At((last.Time + next.Time) / 2));
                    continue;
                }

                waiting.Pop();
                // The same place again, such as in a wait, needs no other check.
                if (next.Pose != last.Pose)
                {
                    if (++count > MostCounted)
                        return TooLong;
                    if (poses.Count < most)
                    {
                        poses.Add(next.Pose);
                        times.Add((last.Time, next.Time));
                    }
                }

                last = next;
            }

            return null;
        }

        Moment At(double time)
        {
            double[] values = [.. joints.Select(joint => Value(joint.Order, time))];
            var pose = string.Join(',', joints.Select((joint, index) => Text(joint.Id, joint.Kind, values[index])));
            if (pose.Length == 0)
            {
                Look(new Dictionary<Guid, BodyPlacement>());
                return new(time, pose, values, [], null);
            }

            var (read, error) = CheckPosesQueryHandler.Parse(document, pose);
            if (read is null)
                return new(time, pose, values, [], error!.Message);
            var placed = CheckPosesQueryHandler.Place(document, read[0]);
            if (reading.Held.Any(id => placed.TryGetValue(id, out var place) && Difference(Placements.Of(bodies[id]), place) > SamePlace))
                return new(time, pose, values, [], HeldMoves);
            Look(placed);
            return new(time, pose, values, [.. from body in moving from corner in body.Corners select Levers(placed, body.Joints, Moved(placed, body.Id, corner))], null);
        }

        void Look(IReadOnlyDictionary<Guid, BodyPlacement> placed)
        {
            if (floor is not { } walk)
                return;
            foreach (var body in moving)
                walk.Look(body.Id, body.Corners, (id, point) => Moved(placed, id, point));
        }

        // The point goes with the body, in mm.
        Vector3D Moved(IReadOnlyDictionary<Guid, BodyPlacement> placed, Guid body, Vector3D point) => placed.TryGetValue(body, out var place) ? To(place, From(Placements.Of(bodies[body]), point)) : point;

        // In mm for each rad, or for each m. A pivot moves a corner by its distance to the axis.
        (int Joint, double Lever)[] Levers(IReadOnlyDictionary<Guid, BodyPlacement> placed, List<int> chain, Vector3D corner)
        {
            var levers = new (int, double)[chain.Count];
            for (var at = 0; at < chain.Count; at++)
            {
                var link = reading.Joints[joints[chain[at]].Place].Link;
                if (!JointKinds.Of(link.Kind, @fixed: false, pivot: true, slider: false))
                {
                    levers[at] = (chain[at], 1000);
                    continue;
                }

                var (body, start) = (reading.Bodies[link.Parent - 1].Id, link.InParent.Position * 1000);
                var (from, to) = (Moved(placed, body, start), Moved(placed, body, start + link.InParent.Turn * new Vector3D(0, 0, 1)));
                levers[at] = (chain[at], (corner - from).Cross(to - from).Length());
            }

            return levers;
        }

        // The joints with an order between a body and the held one. In the walk of the reader, the joint n brings the body n + 1.
        List<int> JointsOf(Guid body)
        {
            List<int> chain = [];
            for (var part = reading.Bodies.ToList().FindIndex(item => item.Id == body) + 1; part > 0;)
            {
                var link = reading.Joints[part - 1].Link;
                if (joints.FindIndex(joint => joint.Place == part - 1) is var index and >= 0)
                    chain.Add(index);
                part = link.Child == part ? link.Parent : link.Child;
            }

            return chain;
        }

        // Each joint goes one way between two instants of the orders, so the way of a corner is at most the sum of its parts. During this way, the corner comes nearer to an axis or goes
        // away from it by no more than the way itself: the turns take this from the 1 mm.
        bool IsNear(Moment one, Moment two)
        {
            double Change(int joint) => Math.Abs(one.Values[joint] - two.Values[joint]);
            return Enumerable.Range(0, joints.Count).All(joint => !JointKinds.Of(joints[joint].Kind, @fixed: false, pivot: true, slider: false) || Change(joint) <= Turn)
                && one.Levers.All(corner => corner.Sum(item => Change(item.Joint) * item.Lever) <= Step * (1 - corner.Sum(item => JointKinds.Of(joints[item.Joint].Kind, @fixed: false, pivot: true, slider: false) ? Change(item.Joint) : 0)));
        }
    }

    // The places of the whole motion. The ones above the limit are not checked.
    public int Total { get; private set; }

    private sealed record Moment(double Time, string Pose, double[] Values, (int Joint, double Lever)[][] Levers, string? Fault);

    // How the moving bodies of a held machine are away from the floor. Null: there is no floor, or MotionGround has its line.
    public ResultLine? Floor => floor?.Line(fault);

    // A held machine that comes to the floor gets the motion on the floor (MotionGround).
    public bool IsAtFloor => fault is null && floor?.IsNear == true;

    // The floor can carry a part of the load of its motors, at the places of the orders.
    public bool CanLeanOnFloor => fault is not null || floor?.IsTouching == true;

    // The word of the check. A place that the check does not read gives no "good", and a contact in a place that it reads is a contact.
    public ResultLine Check(Action<double> tell, CancellationToken stop)
    {
        if (fault is not null)
            return new(Line, Verdict.NotVerified, fault, []);
        ResultLine? notSure = null;
        for (var part = 0; part < parts.Count; part++)
        {
            tell((double)part / parts.Count);
            stop.ThrowIfCancellationRequested();
            var answer = parts[part](stop);
            var done = part * CheckPosesQueryHandler.PoseLimit;
            if (answer.Result is not PosesInfo info)
                return NotRead(answer.Error!.Message, done);
            foreach (var pose in info.Poses)
            {
                var index = done + pose.Index;
                if (pose.Faults.FirstOrDefault(pair => IsReal(pair, index)) is { } pair)
                    return Touch(pair, index);
                if (pose.Faults is [var first, ..])
                    notSure ??= Touch(first, index) with { Verdict = Verdict.NotVerified };
                if (pose.State != "checked")
                    return NotRead(pose.State == "limit" ? "the check of a pair of bodies stopped at its limit" : "a joint waits, or a transmission moves a joint that has no order", index);
            }
        }

        if (notSure is not null)
            return notSure;
        return times.Count < Total ? NotRead(TooLong, times.Count) : new(Line, Verdict.Good, null, [new("places that are checked", Total, "1")]);
    }

    // A free machine leaves its first place, and a joint with no order leaves its value. So only the start, or a pair of the machine that the orders bring together, is a contact that is sure.
    private bool IsReal(PairCheck pair, int index) => !isFree || index == 0 || (!hasFreeJoint && own.Contains(pair.BodyIdA) && own.Contains(pair.BodyIdB));

    private ResultLine NotRead(string reason, int done) => new(Line, Verdict.NotVerified, $"{reason}: verified at {done} of {Total} positions", [new("places that are checked", done, "1"), new("places", Total, "1")]);

    // The contact starts between the last place with no contact and this one.
    private ResultLine Touch(PairCheck pair, int index)
    {
        var time = (times[index].Before + times[index].Time) / 2;
        return new(Line, Verdict.Refused, $"the body {pair.BodyIdA} and the body {pair.BodyIdB} are at the same place",
            [new("instant", time, "s"), .. joints.Select(joint => new ResultNumber($"place of the joint {joint.Id}",
                JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: false) ? Value(joint.Order, time) / SineCosine.Degree : Value(joint.Order, time) * 1000, JointKinds.Of(joint.Kind, @fixed: "mm", pivot: "deg", slider: "mm")))]);
    }

    private static double Value(JointOrder order, double time) => order.Wanted(time, time)!.Value.Value;

    // The rounding of m to mm must not pass a stop.
    private static string Text(Guid id, JointKind kind, double value)
    {
        if (!JointKinds.Of(kind, @fixed: false, pivot: true, slider: false))
            return string.Create(CultureInfo.InvariantCulture, $"{id}:{Math.Round(value * 1000, 9):R}");
        var (sine, cosine) = SineCosine.Of(value);
        return string.Create(CultureInfo.InvariantCulture, $"{id}:{cosine:R}:{sine:R}");
    }

    private static double Difference(BodyPlacement one, BodyPlacement two)
        => new[] { default, new Vector3D(100, 0, 0), new Vector3D(0, 100, 0), new Vector3D(0, 0, 100) }.Max(point => (To(one, point) - To(two, point)).Length());

    private static Vector3D To(BodyPlacement place, Vector3D point) => TurnOf(place) * point + new Vector3D(place.Dx, place.Dy, place.Dz);

    private static Vector3D From(BodyPlacement place, Vector3D point) => TurnOf(place).Inverse() * (point - new Vector3D(place.Dx, place.Dy, place.Dz));

    // The four numbers of a placement do not always have the length 1.
    private static UnitQuaternion TurnOf(BodyPlacement place)
    {
        var length = Math.Sqrt(place.Qw * place.Qw + place.Qx * place.Qx + place.Qy * place.Qy + place.Qz * place.Qz);
        return new(place.Qw / length, place.Qx / length, place.Qy / length, place.Qz / length);
    }
}
