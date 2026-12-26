using System.Numerics;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0199 (phase R23, TASK-0497): a joint in the window. The joints of the session; no move for a body that a joint holds; "Turn"
// and the pad of the angle for the child of a pivot; the turn handle on the parent connector, whose drag gives a whole degree in the
// limits and sends one SetJointValue at its end; the preview of the drag, which turns the drawing of each body under the joint to
// the place that the command gives; and the travel of CheckTravel on the arc of the limits. ADR-0199 names this file in its
// enforced-by field.
//
// The scene is the scene of CheckTravelTests: a parent box of 40 x 30 x 10 and a child box of 20 x 10 x 6, each with its centre at
// the origin, and a pivot from the face "+x" of the parent to the face "-z" of the child, with the limits 0 and 90 degrees. The
// pivot is at (20, 0, 0), its axis is +x, and the plane of the turn is x = 20.
[Collection(DearImGui.Collection)]
public sealed class JointTurnTests
{
    private const double Close = 1e-9;

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double x = 0, double y = 0, double z = 0)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }), "bodyId");
        if (x != 0 || y != 0 || z != 0)
            await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = y, Dz = z });
        return box;
    }

    private static AddJointCommand Pivot(Guid parent, Guid child) => new()
    {
        Kind = JointRecord.Pivot, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
        ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z",
        Cos = 1, Sin = 0, LowerCos = 1, LowerSin = 0, UpperCos = 0, UpperSin = 1,
    };

    private static async Task<(LocalSessionHost Host, Guid Parent, Guid Child, Guid Joint)> Scene()
    {
        var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var parent = await Box(host.Session, 40, 30, 10);
        var child = await Box(host.Session, 20, 10, 6);
        var joint = Output(await Applied(host.Session, Pivot(parent, child)), "jointId");
        return (host, parent, child, joint);
    }

    private static Task<JointRecord> JointOf(DocumentSession session, Guid id) => session.Read((document, _) => document.Joints.Single(joint => joint.Id == id));

    private static Task<BodyPlacement> PlacementOf(DocumentSession session, Guid body)
        => session.Read((document, _) => Placements.Of(document.Bodies.Single(record => record.Handle.Id == body)));

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual, double close = Close)
        => Assert.True(Math.Abs(expected.X - actual.X) < close && Math.Abs(expected.Y - actual.Y) < close && Math.Abs(expected.Z - actual.Z) < close,
            $"Expected {expected}, got {actual}.");

    // A camera that sees the plane of the turn x = 20 at an angle.
    private static Camera Seen()
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 25, FarPlane = 5000f };
        camera.Frame((-20, -15, -5), (40, 15, 15), 1280f / 720f);
        return camera;
    }

    private static Vector2 Pixel(Camera camera, (double X, double Y, double Z) point)
        => SketchOverlay.Segment(camera, 1280, 720, point, point)?.A ?? throw new InvalidOperationException($"No pixel for {point}.");

    private static (double X, double Y, double Z) Along(TurnHandle.Axis axis, double a, double b)
        => (axis.Pivot.X + (a * axis.U.X) + (b * axis.V.X), axis.Pivot.Y + (a * axis.U.Y) + (b * axis.V.Y), axis.Pivot.Z + (a * axis.U.Z) + (b * axis.V.Z));

    // Item 1: the joints of the session in the window come from one read and from the events joint.created, joint.changed and
    // joint.removed, with the whole record.
    [Fact]
    public async Task The_Joints_Of_The_Window_Follow_The_Read_And_Each_Event()
    {
        var (host, _, child, joint) = await Scene();
        using var hosted = host;
        using var joints = new SessionJoints(host);
        Assert.Equal([await JointOf(host.Session, joint)], joints.Live);

        await Applied(host.Session, new SetJointValueCommand { JointId = joint, Cos = 0, Sin = 1 });
        var third = await Box(host.Session, 4, 4, 4);
        var fixedJoint = Output(await Applied(host.Session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = child, ParentFeatureId = child, ParentElement = "+z",
            ChildBodyId = third, ChildFeatureId = third, ChildElement = "-z",
        }), "jointId");
        joints.Apply();
        Assert.Equal([await JointOf(host.Session, joint), await JointOf(host.Session, fixedJoint)], joints.Live);
        Assert.Equal(new JointValue(0, 1, 0), joints.Live[0].Value);

        await Applied(host.Session, new RemoveJointCommand { JointId = joint });
        joints.Apply();
        Assert.Equal([await JointOf(host.Session, fixedJoint)], joints.Live);
    }

    // Items 1 and 5: a tight joint whose parent is live holds its child; a loose joint and a joint whose parent is not live do not.
    // The bodies that turn are the child and each body under it through tight joints.
    [Fact]
    public async Task A_Tight_Joint_Holds_Its_Child_And_The_Subtree_Stops_At_A_Loose_Joint()
    {
        var (host, parent, child, joint) = await Scene();
        using var hosted = host;
        var third = await Box(host.Session, 4, 4, 4);
        var fixedJoint = Output(await Applied(host.Session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = child, ParentFeatureId = child, ParentElement = "+z",
            ChildBodyId = third, ChildFeatureId = third, ChildElement = "-z",
        }), "jointId");
        IReadOnlyList<LiveBody> live = [new(parent, "Box", "Base", true), new(child, "Box", "Arm", true), new(third, "Box", "Knob", true)];
        var joints = await host.Session.Read((document, _) => document.Joints.ToList());

        Assert.Equal(joint, TurnHandle.HolderOf(joints, live, child)?.Id);
        Assert.Equal(fixedJoint, TurnHandle.HolderOf(joints, live, third)?.Id);
        Assert.Null(TurnHandle.HolderOf(joints, live, parent));
        Assert.Null(TurnHandle.HolderOf(joints, [.. live.Skip(1)], child));
        Assert.Equal([child, third], TurnHandle.Subtree(joints, child));

        await Applied(host.Session, new SetJointStateCommand { JointId = fixedJoint, State = JointRecord.Loose });
        joints = await host.Session.Read((document, _) => document.Joints.ToList());
        Assert.Null(TurnHandle.HolderOf(joints, live, third));
        Assert.Equal([child], TurnHandle.Subtree(joints, child));
    }

    // Item 3: the frame of the handle is the parent connector with the placement of the parent: a turn of 90 degrees about z and an
    // offset of (5, 6, 7) put the pivot (20, 0, 0) at (5, 26, 7) and the axis +x on +y.
    [Fact]
    public async Task The_Handle_Is_On_The_Parent_Connector_With_The_Placement_Of_The_Parent()
    {
        var (host, parent, _, joint) = await Scene();
        using var hosted = host;
        var record = await JointOf(host.Session, joint);
        var rest = TurnHandle.Of(record, BodyPlacement.Identity);
        Near((20, 0, 0), rest.Pivot);
        Near((1, 0, 0), rest.Normal);

        await Applied(host.Session, new PlaceBodyCommand { BodyId = parent, Qw = 1, Qx = 0, Qy = 0, Qz = 1, Dx = 5, Dy = 6, Dz = 7 });
        var placed = TurnHandle.Of(record, await PlacementOf(host.Session, parent));
        Near((5, 26, 7), placed.Pivot);
        Near((0, 1, 0), placed.Normal);
        // U, V and the normal stay a right-handed frame.
        var (u, v, n) = (placed.U, placed.V, placed.Normal);
        Near(n, ((u.Y * v.Z) - (u.Z * v.Y), (u.Z * v.X) - (u.X * v.Z), (u.X * v.Y) - (u.Y * v.X)));
    }

    // Item 4: the pad gives the exact numbers 1, 0 and -1 for a whole number of quarter turns, and the cosine and the sine of each
    // other angle. The text of a value is its angle in degrees.
    [Fact]
    public void An_Angle_Gives_Exact_Numbers_For_A_Quarter_Turn()
    {
        Assert.Equal(new JointValue(0, 1, 0), TurnHandle.FromDegrees(90));
        Assert.Equal(new JointValue(-1, 0, 0), TurnHandle.FromDegrees(180));
        Assert.Equal(new JointValue(0, -1, 0), TurnHandle.FromDegrees(-90));
        Assert.Equal(new JointValue(0, 1, 0), TurnHandle.FromDegrees(450));
        Assert.Equal(new JointValue(1, 0, 0), TurnHandle.FromDegrees(-720));
        var thirty = TurnHandle.FromDegrees(30)!;
        Assert.InRange(thirty.Cos, (Math.Sqrt(3) / 2) - 1e-15, (Math.Sqrt(3) / 2) + 1e-15);
        Assert.InRange(thirty.Sin, 0.5 - 1e-15, 0.5 + 1e-15);
        Assert.Null(TurnHandle.FromDegrees(double.NaN));
        Assert.Equal("30°", TurnHandle.Text(thirty));
        Assert.Equal("-90°", TurnHandle.Text(new JointValue(0, -2, 0)));
        Assert.Equal("12.35°", TurnHandle.Text(TurnHandle.FromDegrees(12.3456)!));
    }

    // Item 4: a drag turns the start value by the turn of the pointer about the pivot, to a whole degree; the length of a direction
    // does not count.
    [Fact]
    public void A_Drag_Turns_The_Value_By_The_Turn_Of_The_Pointer_To_A_Whole_Degree()
    {
        static (double A, double B) At(double degrees, double length) => (length * Math.Cos(degrees * Math.PI / 180), length * Math.Sin(degrees * Math.PI / 180));

        Assert.Equal(TurnHandle.FromDegrees(30), TurnHandle.Dragged(new JointValue(1, 0, 0), At(10, 3), At(40.4, 7), null));
        Assert.Equal(TurnHandle.FromDegrees(135), TurnHandle.Dragged(new JointValue(0, 5, 0), At(-20, 1), At(25, 2), null));
        Assert.Equal(TurnHandle.FromDegrees(-150), TurnHandle.Dragged(new JointValue(-1, 0, 0), At(0, 1), At(30, 1), null));
        Assert.Equal(new JointValue(0, 1, 0), TurnHandle.Dragged(new JointValue(1, 0, 0), At(0, 1), At(89.6, 1), null));
    }

    // Item 4: a drag outside the limits gives the nearer limit with the numbers of the limit itself, so the exact check of the
    // engine takes it; the limits go counterclockwise from the lower limit to the upper limit.
    [Fact]
    public void A_Drag_Past_A_Limit_Gives_The_Numbers_Of_The_Nearer_Limit()
    {
        var limits = new JointLimits(new JointValue(3, 0, 0), new JointValue(0, 2, 0));
        Assert.Same(limits.Upper, TurnHandle.Limited(120, limits));
        Assert.Same(limits.Upper, TurnHandle.Limited(200, limits));
        Assert.Same(limits.Lower, TurnHandle.Limited(300, limits));
        Assert.Same(limits.Lower, TurnHandle.Limited(-10, limits));
        Assert.Same(limits.Upper, TurnHandle.Limited(90, limits));
        Assert.Same(limits.Lower, TurnHandle.Limited(0, limits));
        Assert.Equal(TurnHandle.FromDegrees(45), TurnHandle.Limited(45, limits));

        // Limits across the half turn: from 170 to -170 degrees, 20 degrees counterclockwise.
        var across = new JointLimits(TurnHandle.FromDegrees(170)!, TurnHandle.FromDegrees(-170)!);
        Assert.Equal(TurnHandle.FromDegrees(180), TurnHandle.Limited(180, across));
        Assert.Same(across.Upper, TurnHandle.Limited(-100, across));
        Assert.Same(across.Lower, TurnHandle.Limited(100, across));
    }

    // Items 4 and 5: a drag of the handle from the direction U to the direction V of the plane of the turn previews a turn of 90
    // degrees, and its end sends one SetJointValue with the exact numbers (0, 1). A cancel and a drag that ends at its start send
    // nothing, and each end gives the drawing back.
    [Fact]
    public async Task The_End_Of_A_Drag_Sends_One_SetJointValue_And_A_Cancel_Sends_None()
    {
        var (host, parent, _, joint) = await Scene();
        using var hosted = host;
        var record = await JointOf(host.Session, joint);
        var axis = TurnHandle.Of(record, await PlacementOf(host.Session, parent));
        var camera = Seen();
        var (from, to) = (Pixel(camera, Along(axis, 8, 0)), Pixel(camera, Along(axis, 0, 8)));
        var direction = TurnHandle.Direction(camera, 1280, 720, axis, to.X, to.Y) ?? throw new InvalidOperationException("No direction.");
        Assert.True(Math.Abs(direction.A) < 0.05 && Math.Abs(direction.B - 8) < 0.05, $"The pixel of V gives {direction}.");

        var turn = new TurnActions(host.Session);
        var previews = new List<JointValue?>();
        void Preview(JointRecord shown, TurnHandle.Axis _, JointValue? value) => previews.Add(value);
        var shown = (record, axis);
        var count = await host.Session.Read((document, _) => document.Log.Count);

        Assert.True(turn.Apply(new GizmoStartIntent(GizmoHandle.Turn, from.X, from.Y), camera, 1280, 720, shown, Preview, turn.Send, out _));
        Assert.True(turn.Apply(new GizmoMoveIntent(to.X, to.Y), camera, 1280, 720, shown, Preview, turn.Send, out _));
        Assert.Equal(new JointValue(0, 1, 0), turn.Value);
        Assert.True(turn.Apply(new GizmoCancelIntent(), camera, 1280, 720, shown, Preview, turn.Send, out _));
        Assert.Null(turn.Value);
        Assert.Equal([new JointValue(0, 1, 0), null], previews);

        Assert.True(turn.Apply(new GizmoStartIntent(GizmoHandle.Turn, from.X, from.Y), camera, 1280, 720, shown, Preview, turn.Send, out _));
        Assert.True(turn.Apply(new GizmoEndIntent(from.X, from.Y), camera, 1280, 720, shown, Preview, turn.Send, out _));
        Assert.Equal(count, await host.Session.Read((document, _) => document.Log.Count));

        Assert.True(turn.Apply(new GizmoStartIntent(GizmoHandle.Turn, from.X, from.Y), camera, 1280, 720, shown, Preview, turn.Send, out _));
        Assert.True(turn.Apply(new GizmoEndIntent(to.X, to.Y), camera, 1280, 720, shown, Preview, turn.Send, out var rejection));
        Assert.Null(rejection);
        Assert.Null(previews[^1]);
        var log = await host.Session.Read((document, _) => document.Log.Select(entry => entry.Command).ToList());
        Assert.Equal(count + 1, log.Count);
        var sent = Assert.IsType<SetJointValueCommand>(log[^1]);
        Assert.Equal((joint, (double?)0, (double?)1), (sent.JointId, sent.Cos, sent.Sin));
        Assert.Equal(new JointValue(0, 1, 0), (await JointOf(host.Session, joint)).Value);

        // With no handle, a start goes to the gizmo, and so do the motions of no drag.
        Assert.False(turn.Apply(new GizmoStartIntent(GizmoHandle.Turn, from.X, from.Y), camera, 1280, 720, null, Preview, turn.Send, out _));
        Assert.False(turn.Apply(new GizmoMoveIntent(to.X, to.Y), camera, 1280, 720, shown, Preview, turn.Send, out _));
    }

    // Item 4 and findings V241 and V243 of the codebase review of 2026-11-29 (TASK-0502): a drag whose joint an agent changed
    // during the drag sends nothing, and a drag of a joint at 12.5 degrees that comes back to its start sends nothing. Before
    // TASK-0502 the first sent (0, 1) over the value of the agent, and the second sent 13 degrees.
    [Fact]
    public void A_Drag_Sends_Nothing_When_The_Joint_Changed_Or_When_It_Comes_Back_To_Its_Start()
    {
        var camera = Seen();
        var axis = new TurnHandle.Axis((20, 0, 0), (0, 1, 0), (0, 0, 1), (1, 0, 0));
        var (from, to) = (Pixel(camera, Along(axis, 8, 0)), Pixel(camera, Along(axis, 0, 8)));
        var sent = new List<JointValue>();
        string? Send(Guid id, JointValue value)
        {
            sent.Add(value);
            return null;
        }

        static void Preview(JointRecord shown, TurnHandle.Axis axis, JointValue? value)
        {
        }

        JointRecord Joint(JointValue value) => new(Guid.NewGuid(), JointRecord.Pivot, Guid.NewGuid(), null!, Guid.NewGuid(), null!, value, null, JointRecord.Tight);

        var turn = new TurnActions(null!);
        var joint = Joint(new JointValue(1, 0, 0));
        turn.Apply(new GizmoStartIntent(GizmoHandle.Turn, from.X, from.Y), camera, 1280, 720, (joint, axis), Preview, Send, out _);
        turn.Apply(new GizmoMoveIntent(to.X, to.Y), camera, 1280, 720, (joint, axis), Preview, Send, out _);
        var changed = joint with { Value = TurnHandle.FromDegrees(45)! };
        turn.Apply(new GizmoEndIntent(to.X, to.Y), camera, 1280, 720, (changed, axis), Preview, Send, out _);
        Assert.Empty(sent);

        var half = Joint(TurnHandle.FromDegrees(12.5)!);
        turn.Apply(new GizmoStartIntent(GizmoHandle.Turn, from.X, from.Y), camera, 1280, 720, (half, axis), Preview, Send, out _);
        turn.Apply(new GizmoMoveIntent(to.X, to.Y), camera, 1280, 720, (half, axis), Preview, Send, out _);
        turn.Apply(new GizmoEndIntent(from.X, from.Y), camera, 1280, 720, (half, axis), Preview, Send, out _);
        Assert.Empty(sent);

        turn.Apply(new GizmoStartIntent(GizmoHandle.Turn, from.X, from.Y), camera, 1280, 720, (half, axis), Preview, Send, out _);
        turn.Apply(new GizmoEndIntent(to.X, to.Y), camera, 1280, 720, (half, axis), Preview, Send, out _);
        Assert.Equal([TurnHandle.FromDegrees(103)!], sent);
    }

    // Item 4 and finding V244 of the codebase review of 2026-11-29 (TASK-0502): a first contact at the lower limit, as CheckTravel
    // gives it (the unit of the lower limit), gives no free arc and blocks a knob past it, for each lower limit. Before TASK-0502
    // four lower limits of 356 rounded the contact to near 360 degrees and showed the whole arc as free.
    [Fact]
    public void A_Contact_At_The_Lower_Limit_Gives_No_Free_Arc()
    {
        var camera = Seen();
        var axis = new TurnHandle.Axis((20, 0, 0), (0, 1, 0), (0, 0, 1), (1, 0, 0));
        for (var degrees = 1; degrees < 360; degrees++)
        {
            if (degrees % 90 == 0)
                continue;
            var lower = TurnHandle.FromDegrees(degrees)!;
            var upper = TurnHandle.FromDegrees(degrees + 40)!;
            var length = Math.Sqrt((lower.Cos * lower.Cos) + (lower.Sin * lower.Sin));
            var contact = new JointValue(lower.Cos / length, lower.Sin / length, 0);
            var travel = new TravelInfo(Guid.Empty, false, contact, null, null, 0, 1, 1, 0.01, contact, upper);
            var picture = TurnHandle.Layout(camera, 1280, 720, axis, TurnHandle.FromDegrees(degrees + 20)!, new JointLimits(lower, upper), travel)!;
            Assert.True(picture.Blocked.Count > 0 && picture.KnobBlocked, $"The lower limit {degrees} gives a free arc of {picture.Free.Count} points.");
        }
    }

    // Item 5: the preview of a drag puts each point of each body under the joint where the command puts it: the transform of the
    // drawing of the knob on the child turns a corner of the knob to its place after SetJointValue.
    [Fact]
    public async Task The_Preview_Of_A_Drag_Puts_Each_Point_Where_The_Command_Puts_It()
    {
        var (host, parent, child, joint) = await Scene();
        using var hosted = host;
        var knob = await Box(host.Session, 4, 4, 4);
        await Applied(host.Session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = child, ParentFeatureId = child, ParentElement = "+y",
            ChildBodyId = knob, ChildFeatureId = knob, ChildElement = "-z",
        });
        var record = await JointOf(host.Session, joint);
        var axis = TurnHandle.Of(record, await PlacementOf(host.Session, parent));
        var value = TurnHandle.FromDegrees(37)!;
        var turn = TurnHandle.Turn(axis, record.Value, value);
        var previewed = new Dictionary<Guid, (double X, double Y, double Z)>();

        foreach (var body in new[] { child, knob })
        {
            var before = await PlacementOf(host.Session, body);
            var origin = Placements.Apply(before, 1, -1, 0.5);
            var corner = Placements.Apply(before, 2, 2, 2);
            var transform = TurnHandle.Preview(origin, axis.Pivot, turn);
            var local = Vector3.Transform(new Vector3((float)(corner.X - origin.X), (float)(corner.Y - origin.Y), (float)(corner.Z - origin.Z)), transform.Rotation);
            previewed[body] = (origin.X + transform.Position.X + local.X, origin.Y + transform.Position.Y + local.Y, origin.Z + transform.Position.Z + local.Z);
        }

        await Applied(host.Session, new SetJointValueCommand { JointId = joint, Cos = value.Cos, Sin = value.Sin });
        foreach (var body in new[] { child, knob })
            Near(Placements.Apply(await PlacementOf(host.Session, body), 2, 2, 2), previewed[body], 1e-4);
    }

    // Item 6: the travel of the joint on the arc of the limits. The plate of CheckTravelTests stops the child at about 19 degrees:
    // the arc is free up to the contact, after it in the colour of the contact, with a mark at the contact; the knob after the
    // contact has the colour of the contact; the note names the two bodies and the angle.
    [Fact]
    public async Task The_Arc_Of_The_Limits_Shows_The_First_Contact_Of_The_Travel()
    {
        var (host, parent, child, joint) = await Scene();
        using var hosted = host;
        var plate = await Box(host.Session, 6, 60, 4, 23, 0, 10);
        var record = await JointOf(host.Session, joint);
        var axis = TurnHandle.Of(record, await PlacementOf(host.Session, parent));
        var answer = await host.Session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint });
        var (travel, state, refusal) = TurnHandle.StateOf(answer, pending: false);
        Assert.Equal(TurnHandle.Travel.Contact, state);
        Assert.Null(refusal);
        var contact = travel!.Contact!;
        var degrees = TurnHandle.Degrees(contact);
        Assert.InRange(degrees, 15, 25);
        IReadOnlyList<LiveBody> live = [new(parent, "Box", "Base", true), new(child, "Box", "Arm", true), new(plate, "Box", "Plate", true)];
        Assert.Equal($"Arm touches Plate at {TurnHandle.Text(contact)}", TurnHandle.Note(state, travel, refusal, live));

        var camera = Seen();
        var picture = TurnHandle.Layout(camera, 1280, 720, axis, record.Value, record.Limits, travel) ?? throw new InvalidOperationException("No picture.");
        var radius = TranslateLength(camera, axis) * TurnHandle.RadiusPoints / Client.Core.Gizmo.TranslateGizmo.AxisPoints;
        var length = Math.Sqrt((contact.Cos * contact.Cos) + (contact.Sin * contact.Sin));
        var mark = Pixel(camera, Along(axis, radius * contact.Cos / length, radius * contact.Sin / length));
        Assert.True(Vector2.Distance(mark, picture.Contact!.Value) < 0.05f, $"The mark at {picture.Contact} is not at the contact {mark}.");
        Assert.True(Vector2.Distance(Pixel(camera, Along(axis, radius, 0)), picture.Free[0]) < 0.05f);
        Assert.True(Vector2.Distance(mark, picture.Free[^1]) < 0.05f);
        Assert.True(Vector2.Distance(mark, picture.Blocked[0]) < 0.05f);
        Assert.True(Vector2.Distance(Pixel(camera, Along(axis, 0, radius)), picture.Blocked[^1]) < 0.05f);
        Assert.True(Vector2.Distance(Pixel(camera, Along(axis, radius, 0)), picture.Knob) < 0.05f);
        Assert.False(picture.KnobBlocked);
        Assert.True(TurnHandle.Layout(camera, 1280, 720, axis, TurnHandle.FromDegrees(60)!, record.Limits, travel)!.KnobBlocked);

        // ADR-0859 item 6: two parts that pass over each other give a doubt with the two names, never a free travel.
        var (over, doubt, _) = TurnHandle.StateOf(answer with { Result = travel with { Free = null, Contact = null, Shallow = [new(child, plate, 14, 18, 1)] } }, pending: false);
        Assert.Equal((TurnHandle.Travel.NotVerified, "Movement not verified: Arm and Plate pass over each other as a catch can do. The tool “Held by a catch” makes a catch that the check knows."), (doubt, TurnHandle.Note(doubt, over, null, live)));

        // A free travel colours the whole arc; no answer colours none of it; a joint with no limits has no arc.
        var free = travel with { Free = true, Contact = null };
        var whole = TurnHandle.Layout(camera, 1280, 720, axis, record.Value, record.Limits, free)!;
        Assert.Equal(whole.Range, whole.Free);
        Assert.Empty(whole.Blocked);
        var reading = TurnHandle.Layout(camera, 1280, 720, axis, record.Value, record.Limits, null)!;
        Assert.NotEmpty(reading.Range);
        Assert.Empty(reading.Free);
        Assert.Empty(reading.Blocked);
        Assert.Empty(TurnHandle.Layout(camera, 1280, 720, axis, record.Value, null, null)!.Range);
        Assert.Equal("Free from limit to limit", TurnHandle.Note(TurnHandle.Travel.Free, free, null, live));
        Assert.Equal("Checking the travel", TurnHandle.Note(TurnHandle.StateOf(null, pending: true).State, null, null, live));

        // ADR-0807 item 6 (TASK-1626): the check left a waiting joint or a transmission out, so the window does not say "free".
        var (open, waits, _) = TurnHandle.StateOf(new QueryResult<TravelInfo>("CheckTravel", 1, free with { Free = null }, [], null, 0), pending: false);
        Assert.Equal("Travel not verified: a linked part did not follow", TurnHandle.Note(waits, open, null, live));

        // ADR-0619 item 7 (TASK-1637): a limit of the calculation stopped the travel. The note says the part that is verified, and the arc is not free after it.
        var end = TurnHandle.FromDegrees(12)!;
        var (part, cut, _) = TurnHandle.StateOf(new QueryResult<TravelInfo>("CheckTravel", 1, free with { Free = null, VerifiedTo = end }, [], null, 0), pending: false);
        Assert.Equal("Travel verified from 0° to 12° only", TurnHandle.Note(cut, part, null, live));
        Assert.Empty(TurnHandle.Layout(camera, 1280, 720, axis, record.Value, record.Limits, part)!.Free);
        var early = TurnHandle.Layout(camera, 1280, 720, axis, record.Value, record.Limits, travel with { VerifiedTo = end })!;
        Assert.True(Vector2.Distance(Pixel(camera, Along(axis, radius * end.Cos, radius * end.Sin)), early.Free[^1]) < 0.05f);
        Assert.Equal(picture.Blocked, early.Blocked);

        // Item 3: a press near the knob or near the circle takes the handle, and a press at the pivot does not.
        Assert.True(TurnHandle.Hit(picture, picture.Knob.X + 10, picture.Knob.Y));
        Assert.True(TurnHandle.Hit(picture, picture.Circle[20].X, picture.Circle[20].Y + 5));
        Assert.False(TurnHandle.Hit(picture, picture.Pivot.X, picture.Pivot.Y));
    }

    private static double TranslateLength(Camera camera, TurnHandle.Axis axis)
        => Client.Core.Gizmo.TranslateGizmo.WorldLength(camera, 1280, 720, axis.Pivot) ?? throw new InvalidOperationException("The pivot is behind the eye.");

    // Item 6: a refusal of the travel shows its code; a joint whose bodies are too complex for the bound of work is an example.
    [Fact]
    public void A_Refusal_Of_The_Travel_Shows_Its_Code()
    {
        var refused = new QueryResult<TravelInfo>("CheckTravel", 3, null, [], new ErrorDetail("E-CHECK-WORK-LIMIT", "Too much work."), 0);
        var (info, state, refusal) = TurnHandle.StateOf(refused, pending: false);
        Assert.Null(info);
        Assert.Equal(TurnHandle.Travel.Refused, state);
        Assert.Equal("Travel not checked: E-CHECK-WORK-LIMIT", TurnHandle.Note(state, info, refusal, []));
    }

    // Item 6: the window reads the travel one time for each version and each joint, off the frame thread; the frame does not wait,
    // keeps the last answer of the same joint, and shows no answer of another joint.
    [Fact]
    public void The_Travel_Is_Read_One_Time_For_Each_Version_And_Joint()
    {
        var cache = new TravelCache();
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());
        var reads = new List<TaskCompletionSource<QueryResult<TravelInfo>?>>();
        Task<QueryResult<TravelInfo>?> Read()
        {
            var read = new TaskCompletionSource<QueryResult<TravelInfo>?>();
            reads.Add(read);
            return read.Task;
        }

        static QueryResult<TravelInfo> Answer(Guid joint) => new("CheckTravel", 1,
            new TravelInfo(joint, true, null, null, null, null, 2, 1, 0.01, new JointValue(1, 0, 0), new JointValue(0, 1, 0)), [], null, 0);

        Assert.Equal((null, true), cache.Read(1, first, Read));
        Assert.Equal((null, true), cache.Read(1, first, Read));
        reads[0].SetResult(Answer(first));
        Assert.Equal(first, cache.Read(1, first, Read).Answer?.Result?.JointId);
        Assert.Equal(1, cache.Computed);

        // A new version reads again and keeps the last answer meanwhile.
        Assert.Equal((first, true), (cache.Read(2, first, Read).Answer!.Result!.JointId, true));
        Assert.Equal(2, cache.Computed);

        // Another joint shows no answer of the first joint, also when the read of the first joint ends after the change.
        Assert.Null(cache.Read(2, second, Read).Answer);
        reads[1].SetResult(Answer(first));
        Assert.Null(cache.Read(2, second, Read).Answer);
        Assert.Equal(3, cache.Computed);
        reads[2].SetResult(Answer(second));
        Assert.Equal(second, cache.Read(2, second, Read).Answer?.Result?.JointId);
        Assert.Equal(3, cache.Computed);
    }

    private static readonly LiveBody Base = new(Guid.Parse("85000000-0000-0000-0000-000000000001"), "Box", "Base", true);
    private static readonly LiveBody Arm = new(Guid.Parse("85000000-0000-0000-0000-000000000002"), "Box", "Arm", true);
    private static readonly Guid PivotId = Guid.Parse("85000000-0000-0000-0000-000000000003");
    private static readonly IReadOnlyList<LiveBody> Bodies = [Base, Arm];

    private static void Step(AppWindow ui, Vector2 display, Guid? selection, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, display, Vector2.One, Bodies, selection, new DocumentLine("lamp.3de", null));
    }

    private static AppWindow Selected(Vector2 display, JointShown? joint)
    {
        var ui = new AppWindow(Document.Millimetre);
        ui.Pieces.JointControls.Show(joint);
        for (var i = 0; i < 3; i++)
            Step(ui, display, Arm.Id);
        return ui;
    }

    // Items 1 and 2: the child of a pivot has "Turn" with the angle, and no "Move"; the child of a
    // fixed joint has neither; a body that no joint holds keeps "Move". The font has the sign of degrees.
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(390, 844)]
    public void The_Child_Of_A_Pivot_Has_Turn_In_The_Place_Of_Move(int width, int height)
    {
        var display = new Vector2(width, height);
        using (var ui = Selected(display, new JointShown(Arm.Id, PivotId, JointRecord.Pivot, TurnHandle.FromDegrees(30)!)))
        {
            var names = ui.Commands.Of(Bodies, Arm.Id).Select(command => command.Name).ToList();
            Assert.Contains(CommandRun.Named(JointControls.TurnLabel), names);
            Assert.DoesNotContain(WindowCommands.MoveLabel, names);
            Assert.True(FontTests.HasGlyph('°'));
        }

        using (var ui = Selected(display, new JointShown(Arm.Id, PivotId, JointRecord.Fixed, JointValue.None)))
        {
            Assert.DoesNotContain(CommandRun.Named(JointControls.TurnLabel), ui.Names(Bodies, Arm.Id));
            Assert.DoesNotContain(WindowCommands.MoveLabel, ui.Commands.Of(Bodies, Arm.Id).Select(command => command.Name));
        }

        // Phase R27 (TASK-0503): the "Turn" of a body that no joint holds is the turn of the body, in BodyPlaceTests.
        using (var ui = Selected(display, null))
        {
            Assert.Contains(WindowCommands.MoveLabel, ui.Names(Bodies, Arm.Id));
        }
    }

    // Item 2: "Turn" opens the pad of the angle in degrees with the angle now; an apply of 90 gives one SetJointValue with the exact
    // numbers (0, 1).
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(390, 844)]
    public void Turn_Opens_The_Pad_Of_The_Angle(int width, int height)
    {
        var display = new Vector2(width, height);
        using var ui = Selected(display, new JointShown(Arm.Id, PivotId, JointRecord.Pivot, TurnHandle.FromDegrees(30)!));
        ui.TakeActions();
        ui.Run(Bodies, Arm.Id, CommandRun.Named(JointControls.TurnLabel));
        Step(ui, display, Arm.Id);
        Assert.Empty(ui.TakeActions());
        var pad = ui.Pieces.NumberPad.Pad ?? throw new InvalidOperationException("Turn opened no pad.");
        Assert.Equal(CommandRun.Named(JointControls.TurnLabel), pad.Title);
        Assert.Equal(JointControls.DegreeUnit, pad.Unit);
        Assert.Equal([new Client.Core.Numeric.PadField("angle", "30")], pad.Fields);

        pad.Clear();
        Step(ui, display, Arm.Id, new TextSample("90", 0));
        Step(ui, display, Arm.Id, new KeySample(InputKey.Enter, true, KeyModifiers.None, 0));
        Assert.Equal([new SetJointValueAction(PivotId, 0, 1)], ui.TakeActions());
    }

    // Items 3 and 6: the window draws the knob, the mark of the contact and the note of the travel from the picture that the host
    // gives, and nothing with no picture.
    [Fact]
    public void The_Window_Draws_The_Knob_The_Contact_And_The_Note()
    {
        var display = new Vector2(1280, 720);
        var circle = Enumerable.Range(0, TurnHandle.CircleParts + 1).Select(i => new Vector2(640 + (80 * MathF.Cos(i * MathF.Tau / TurnHandle.CircleParts)), 300 + (80 * MathF.Sin(i * MathF.Tau / TurnHandle.CircleParts)))).ToArray();
        var picture = new TurnHandle.Picture(new Vector2(640, 300), circle, circle[..19], circle[..5], circle[4..19], new Vector2(720, 300), circle[4], false);
        using var ui = Selected(display, new JointShown(Arm.Id, PivotId, JointRecord.Pivot, new JointValue(1, 0, 0), picture, TurnHandle.Travel.Contact, "Arm touches Plate at 20°"));
        var knob = ui.ItemRectangle(JointControls.TurnKnobItem) ?? throw new InvalidOperationException("No knob.");
        Assert.True(Vector2.Distance(new Vector2((knob.X + knob.Z) / 2f, (knob.Y + knob.W) / 2f), picture.Knob) < 0.01f);
        var contact = ui.ItemRectangle(JointControls.TurnContactItem) ?? throw new InvalidOperationException("No contact mark.");
        Assert.True(Vector2.Distance(new Vector2((contact.X + contact.Z) / 2f, (contact.Y + contact.W) / 2f), circle[4]) < 0.01f);
        var note = ui.ItemRectangle(JointControls.TurnNoteItem) ?? throw new InvalidOperationException("No note.");
        Assert.True(note.Y > 380, $"The note at {note} is not under the circle.");

        ui.Pieces.JointControls.Show(new JointShown(Arm.Id, PivotId, JointRecord.Pivot, new JointValue(1, 0, 0)));
        Step(ui, display, Arm.Id);
        Assert.Null(ui.ItemRectangle(JointControls.TurnKnobItem));
        Assert.Null(ui.ItemRectangle(JointControls.TurnNoteItem));
    }
}
