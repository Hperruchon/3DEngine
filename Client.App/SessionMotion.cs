using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Contracts.Wiring;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;

namespace Client.App;

// Row S3.8 (TASK-1687): the motion of the project for the space « Animer »: its lines, its places in time, and the one command that a change of the list sends. The queries
// run off the thread of the frame, and again after each change of the project.
internal sealed class SessionMotion
{
    private readonly Queue<ChangeOrdersAction> _waiting = new();
    private (object Session, long Changes)? _key;
    private Task<Known?>? _reading;
    internal bool Reading => _reading is { IsCompleted: false };
    private Known? _known;
    private (Known, Guid?, string)? _shownKey;

    private sealed record Known(IReadOnlyList<JointRecord> Joints, IReadOnlyList<MotionRecord> Motions, IReadOnlyList<TransmissionRecord> Transmissions, IReadOnlyList<MotorRecord> Motors, IReadOnlyList<ComponentRecord> Components, IReadOnlyList<ConnectionRecord> Wires);

    // Id is null while the project has no motion. Return is the line that brings each part back to its start, or null.
    public sealed record Shown(Guid? Id, string Name, int Count, string Orders, IReadOnlyList<OrderRow> Rows, MotionCourse Course, IReadOnlyList<OrderJoint> Joints, IReadOnlyList<OrderPart> Parts, string? Return);

    public Shown? Motion { get; private set; }

    // A body holds the machine of this motion, so its weight is not on a floor.
    public bool IsHeld => _known?.Motions.FirstOrDefault(motion => motion.Id == Motion?.Id) is { HeldBodyIds.Count: > 0 };

    // The name of the part that a motor or a joint moves, of a part of the wiring, or of a wire with its two ends, or null.
    public string? PartOf(Guid id)
    {
        var joint = _known?.Motors.FirstOrDefault(motor => motor.Id == id)?.JointId ?? id;
        return Motion?.Joints.FirstOrDefault(one => one.Id == joint)?.Name ?? Named(id)
            ?? (_known?.Wires.FirstOrDefault(wire => wire.Id == id) is not { } found ? null : found.Name ?? (Named(found.ComponentA) is { } a && Named(found.ComponentB) is { } b ? WindowTexts.Say("motion.wire", a, b) : null));

        string? Named(Guid part) => Motion?.Parts.FirstOrDefault(one => one.Id == part)?.Name;
    }

    // The part of the drawing that a line of the answer speaks of: the part that a motor moves, or the part that a component is, or null.
    public Guid? BodyOf(Guid id)
        => _known?.Motors.FirstOrDefault(motor => motor.Id == id) is { } motor ? _known.Joints.FirstOrDefault(joint => joint.Id == motor.JointId)?.ChildBodyId : _known?.Components.FirstOrDefault(part => part.Id == id)?.BodyId;

    // One time in each frame. Name gives the name of a part, and next asks for the next motion of the project.
    public void Show(DocumentSession session, long changes, Func<Guid, string> name, bool next)
    {
        if (_key is { } key && !ReferenceEquals(key.Session, session))
            (_known, Motion, _shownKey) = (null, null, null);
        if (_key != (session, changes) && !Reading)
        {
            _key = (session, changes);
            _reading = Task.Run(() => Read(session));
        }

        if (Ready(session, changes))
        {
            _ = _reading!.Exception;
            _known = _reading.IsCompletedSuccessfully ? _reading.Result ?? _known : _known;
        }

        if (_known is not { } known)
            return;
        var at = Math.Max(0, known.Motions.ToList().FindIndex(motion => motion.Id == Motion?.Id));
        var record = known.Motions.Count == 0 ? null : known.Motions[(at + (next ? 1 : 0)) % known.Motions.Count];
        if (_shownKey == (known, record?.Id, CultureInfo.CurrentUICulture.Name))
            return;
        var sameWords = _shownKey?.Item3 == CultureInfo.CurrentUICulture.Name;
        _shownKey = (known, record?.Id, CultureInfo.CurrentUICulture.Name);
        var joints = Joints(known.Joints, name);
        var names = OrderWords.Names([.. known.Components.Select(part => part.Name)]);
        IReadOnlyList<OrderPart> parts = [.. known.Components.Select((part, index) => new OrderPart(part.Id, names[index],
            part.Settings.FirstOrDefault(one => one.Key == "touchAt")?.Value, part.Settings.Any(one => one.Key == "watchJoint")))];
        var orders = OrderWords.Parse(record?.Orders);
        var rows = OrderWords.Rows(orders, joints, parts);
        // A change that is not of the motion, such as a view that the person keeps, keeps the course: a new course stops the motion that plays.
        var course = sameWords && Motion is { } old && old.Id == record?.Id && old.Orders == (record?.Orders ?? "[]") && old.Joints.SequenceEqual(joints)
            ? old.Course
            : MotionCourse.Of(orders, rows, joints);
        Motion = new(record?.Id, record?.Name ?? string.Empty, known.Motions.Count, record?.Orders ?? "[]", rows, course, joints, parts, Return(course, joints));
    }

    public void Ask(ChangeOrdersAction change) => _waiting.Enqueue(change);

    // The command of the first change that waits, when the project is read. Refusal is the text of a change that cannot be done.
    public (Command? Command, int? Row, string? Refusal)? Next(DocumentSession session, long changes)
    {
        if (_waiting.Count == 0 || _known is not { } known || Motion is not { } shown || !Ready(session, changes))
            return null;
        var asked = _waiting.Dequeue();
        // A row is the row of the list that the person saw. Another change came first, so the row can be another line.
        if (asked.Change is not AddOrders { After: null } && asked.Seen != shown.Orders)
            return (null, null, WindowTexts.Say("orders.changed"));
        var (after, row) = OrderList.After(shown.Orders, asked.Change, shown.Joints);
        var record = known.Motions.FirstOrDefault(motion => motion.Id == shown.Id);
        var text = after.ToJsonString();
        if (record is null ? after.Count == 0 : text == OrderWords.Parse(record.Orders).ToJsonString())
            return (null, row, null);
        return (after.Count == 0 ? new RemoveMotionCommand { MotionId = record!.Id } : record is null
            ? new AddMotionCommand
            {
                MotionName = WindowTexts.Say("orders.motion"), Orders = text, HeldBodyIds = string.Join(',', Roots(known.Joints, OrderList.Joints(after).ToHashSet())), WeightX = 0, WeightY = 0, WeightZ = -1,
            }
            : new SetMotionCommand
            {
                MotionId = record.Id, MotionName = record.Name, Orders = text, HeldBodyIds = string.Join(',', record.HeldBodyIds), WeightX = record.WeightX, WeightY = record.WeightY, WeightZ = record.WeightZ,
                AcceptedDelay = record.AcceptedDelay, AllowedGap = record.AllowedGap, AllowedTurn = record.AllowedTurn,
            }, row, null);
    }

    // The place of the drawing of each part that the motion moves at this time. The project does not change.
    public IReadOnlyDictionary<Guid, (Quaterniond Turn, Vector3 Shift)> Poses(double time, Func<Guid, BodyPlacement> placement)
        => _known is not { } known || Motion is not { } shown ? new Dictionary<Guid, (Quaterniond, Vector3)>()
            : Poses(known.Joints, known.Transmissions, shown.Joints.Select(joint => (joint.Id, Moved: shown.Course.At(joint.Id, time) - joint.Now)).Where(joint => joint.Moved is not null)
                .ToDictionary(joint => joint.Id, joint => joint.Moved!.Value), placement);

    // Moved is what each joint moves from its place in the project, in mm or in degrees. A part goes with the part that holds it.
    public static IReadOnlyDictionary<Guid, (Quaterniond Turn, Vector3 Shift)> Poses(IReadOnlyList<JointRecord> joints, IReadOnlyList<TransmissionRecord> transmissions,
        Dictionary<Guid, double> moved, Func<Guid, BodyPlacement> placement)
    {
        // A transmission moves its other joint, and a chain of them has at most as many steps as it has transmissions. An order of the joint itself comes first.
        foreach (var _ in transmissions)
        {
            foreach (var one in transmissions.Where(one => one.DriverJointId != one.DrivenJointId && moved.ContainsKey(one.DriverJointId) && !moved.ContainsKey(one.DrivenJointId)))
                moved[one.DrivenJointId] = moved[one.DriverJointId] * (one.Lead is { } lead ? Number(lead) / 360 : Number(one.RatioTop!) / Number(one.RatioBottom!));
        }

        var poses = new Dictionary<Guid, (Quaterniond Turn, Vector3 Shift)>();
        var tight = joints.Where(joint => joint.State == JointRecord.Tight).ToList();
        var next = new Queue<Guid>(tight.Select(joint => joint.ParentBodyId).Except(tight.Select(joint => joint.ChildBodyId)));
        while (next.TryDequeue(out var parent))
        {
            foreach (var joint in tight.Where(joint => joint.ParentBodyId == parent))
            {
                next.Enqueue(joint.ChildBodyId);
                var held = poses.TryGetValue(parent, out var of);
                var turn = held ? of.Turn : Quaterniond.None;
                var shift = held ? of.Shift : default;
                if (moved.TryGetValue(joint.Id, out var way))
                {
                    var axis = TurnHandle.Of(joint, placement(parent));
                    var turns = JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false);
                    var own = turns ? Quaterniond.About(axis.Normal, way) : Quaterniond.None;
                    var pivot = new Vector3((float)axis.Pivot.X, (float)axis.Pivot.Y, (float)axis.Pivot.Z);
                    var step = turns ? pivot - own.Of(pivot) : new Vector3((float)axis.Normal.X, (float)axis.Normal.Y, (float)axis.Normal.Z) * (float)way;
                    (turn, shift, held) = (turn.Then(own), turn.Of(step) + shift, true);
                }

                if (held)
                    poses[joint.ChildBodyId] = (turn, shift);
            }
        }

        return poses;

        static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);
    }

    // The joints that an order can move, with the name of their part. The limits of a pivot are around its place, as one way with no full turn.
    private static IReadOnlyList<OrderJoint> Joints(IReadOnlyList<JointRecord> joints, Func<Guid, string> name)
    {
        var moving = joints.Where(joint => joint.State == JointRecord.Tight && JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: true, planar: false, ball: false, turningSlide: false)).ToList();
        var names = OrderWords.Names([.. moving.Select(joint => name(joint.ChildBodyId))]);
        return [.. moving.Select((joint, index) =>
        {
            if (JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: true, planar: false, ball: false, turningSlide: false))
                return new OrderJoint(joint.Id, names[index], false, joint.Value.Distance, joint.Limits?.Lower.Distance, joint.Limits?.Upper.Distance);
            var now = TurnHandle.Degrees(joint.Value);
            double? low = joint.Limits is { } limits ? now - Positive(now - TurnHandle.Degrees(limits.Lower)) : null;
            return new OrderJoint(joint.Id, names[index], true, now, low, low + (joint.Limits is { } both ? Positive(TurnHandle.Degrees(both.Upper) - TurnHandle.Degrees(both.Lower)) : 0));
        })];

        // In [0, 360). A rounding under a full turn is no way.
        static double Positive(double degrees) => ((degrees % 360) + 360) % 360 is var way && way > 360 - 1e-7 ? 0 : way;
    }

    // The parts that hold the machine: from each joint of the motion, up to the part that no joint holds.
    private static IEnumerable<Guid> Roots(IReadOnlyList<JointRecord> joints, IReadOnlySet<Guid> used)
        => joints.Where(joint => used.Contains(joint.Id)).Select(joint =>
        {
            var body = joint.ParentBodyId;
            foreach (var _ in joints)
                body = joints.FirstOrDefault(other => other.State == JointRecord.Tight && other.ChildBodyId == body)?.ParentBodyId ?? body;
            return body;
        }).Distinct();

    // « Chariot va à 40 mm en 1 s »: the person changes the time in the field before the line goes in the list.
    private static string? Return(MotionCourse course, IReadOnlyList<OrderJoint> joints)
    {
        var lines = joints.Where(joint => course.At(joint.Id, 0) is { } start && Math.Abs(course.At(joint.Id, course.End)!.Value - start) > 1e-7)
            .Select(joint => OrderWords.Go(joint, course.At(joint.Id, 0)!.Value)).ToList();
        return lines.Count switch { 0 => null, 1 => lines[0], _ => $"{WindowTexts.Say("orders.together")} {string.Join("; ", lines)}" };
    }

    private bool Ready(DocumentSession session, long changes) => _key == (session, changes) && _reading is { IsCompleted: true };

    private static async Task<Known?> Read(DocumentSession session)
    {
        var joints = (await session.Query<JointsInfo>(new GetJointsQuery()).ConfigureAwait(false)).Result;
        var motions = (await session.Query<MotionsInfo>(new GetMotionsQuery()).ConfigureAwait(false)).Result;
        var transmissions = (await session.Query<TransmissionsInfo>(new GetTransmissionsQuery()).ConfigureAwait(false)).Result;
        var motors = (await session.Query<MotorsInfo>(new GetMotorsQuery()).ConfigureAwait(false)).Result;
        var components = (await session.Query<ComponentsInfo>(new GetComponentsQuery()).ConfigureAwait(false)).Result;
        var wires = (await session.Query<ElectricNetsInfo>(new GetElectricNetsQuery()).ConfigureAwait(false)).Result;
        return joints is null || motions is null || transmissions is null ? null
            : new(joints.Joints, [.. motions.Motions.Select(entry => entry.Motion)], [.. transmissions.Transmissions.Select(entry => entry.Transmission)],
                [.. motors?.Motors.Select(entry => entry.Motor) ?? []], [.. components?.Components.Select(entry => entry.Component) ?? []], wires?.Connections ?? []);
    }

    // A turn of the drawing. The renderer takes its numbers as (W, X, Y, Z).
    public readonly record struct Quaterniond(double W, double X, double Y, double Z)
    {
        public static readonly Quaterniond None = new(1, 0, 0, 0);

        public static Quaterniond About((double X, double Y, double Z) axis, double degrees)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 360);
            return new(cos, axis.X * sin, axis.Y * sin, axis.Z * sin);
        }

        // This turn after the other one.
        public Quaterniond Then(Quaterniond o) => new((W * o.W) - (X * o.X) - (Y * o.Y) - (Z * o.Z), (W * o.X) + (X * o.W) + (Y * o.Z) - (Z * o.Y), (W * o.Y) - (X * o.Z) + (Y * o.W) + (Z * o.X),
            (W * o.Z) + (X * o.Y) - (Y * o.X) + (Z * o.W));

        public Vector3 Of(Vector3 point) => Vector3.Transform(point, new Quaternion((float)X, (float)Y, (float)Z, (float)W));
    }
}
