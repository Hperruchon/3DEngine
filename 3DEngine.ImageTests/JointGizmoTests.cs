using System.Numerics;
using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using ThreeDEngine.Core.Gizmo;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Core.Picking;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0240 (phase R38b1, TASK-0553): the joint gizmo of a held body and the card "Status". The gizmo is in the frame of the free
// moves of the joint that holds the body: a free arrow takes a press, a locked arrow is grey and takes none, and the end of a drag
// sends one SetJointValue with a whole tenth of the unit of the Document. The card gives the state of the body and each parent
// constraint, and a planar constraint that fails gives how far its face is. ADR-0240 names this file in its enforced-by field.
//
// The scene: a parent box of 40 x 30 x 10 and a child box of 20 x 10 x 6, each with its centre at the origin, and a joint from the
// face "+x" of the parent to the face "-z" of the child. The parent connector is at (20, 0, 0), and its normal is +x.
[Collection(DearImGui.Collection)]
public sealed class JointGizmoTests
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

    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double x = 0)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }), "bodyId");
        if (x != 0)
            await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = 0, Dz = 0 });
        return box;
    }

    private static AddJointCommand Joint(string kind, Guid parent, Guid child) => new()
    {
        Kind = kind, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
        ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z",
        Distance = kind == JointRecord.Slider ? 0 : null, LowerDistance = kind == JointRecord.Slider ? 0 : null, UpperDistance = kind == JointRecord.Slider ? 10 : null,
        Cos = kind == JointRecord.Pivot ? 1 : null, Sin = kind == JointRecord.Pivot ? 0 : null,
    };

    private sealed record Scene(LocalSessionHost Host, Guid Parent, Guid Child, JointRecord Joint, JointGizmo.Shown Shown);

    private static async Task<Scene> Joined(string kind)
    {
        var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var parent = await Box(host.Session, 40, 30, 10);
        var child = await Box(host.Session, 20, 10, 6);
        var id = Output(await Applied(host.Session, Joint(kind, parent, child)), "jointId");
        var (joint, placement, motions) = await host.Session.Read((document, _) => (
            document.Joints.Single(item => item.Id == id),
            Placements.Of(document.Bodies.Single(body => body.Handle.Id == parent)),
            GetFreeMotionsQueryHandler.Of(document).Bodies.Single(body => body.BodyId == child).Motions));
        return new Scene(host, parent, child, joint, JointGizmo.Of(joint, TurnHandle.Of(joint, placement), motions));
    }

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual)
        => Assert.True(Math.Abs(expected.X - actual.X) < Close && Math.Abs(expected.Y - actual.Y) < Close && Math.Abs(expected.Z - actual.Z) < Close,
            $"Expected {expected}, got {actual}.");

    // A camera that sees the parent connector and the axis x at an angle.
    private static Camera Seen()
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 25, FarPlane = 5000f };
        camera.Frame((-20, -15, -5), (40, 15, 15), 1280f / 720f);
        return camera;
    }

    private static Vector2 Pixel(Camera camera, (double X, double Y, double Z) point)
        => SketchOverlay.Segment(camera, 1280, 720, point, point)?.A ?? throw new InvalidOperationException($"No pixel for {point}.");

    // Item 1: a slider frees the arrow of the normal of its parent connector and locks the two others; a planar joint frees the two
    // arrows of its face and the square between them; a fixed joint and a pivot free no arrow, and their arrows are the axes of the
    // parent connector.
    [Fact]
    public async Task The_Gizmo_Frees_The_Arrows_Of_The_Free_Moves_Of_The_Joint()
    {
        var slider = await Joined(JointRecord.Slider);
        using (slider.Host)
        {
            Assert.Equal([GizmoHandle.X], slider.Shown.Free);
            Near((1, 0, 0), slider.Shown.Frame.X);
            Near((20, 0, 0), slider.Shown.Origin);
            var frame = slider.Shown.Frame;
            Assert.True(Math.Abs(Dot(frame.X, frame.Y)) < Close && Math.Abs(Dot(frame.Y, frame.Z)) < Close && Math.Abs(Dot(frame.Z, frame.X)) < Close);
        }

        var planar = await Joined(JointRecord.Planar);
        using (planar.Host)
        {
            Assert.Equal(new HashSet<GizmoHandle> { GizmoHandle.X, GizmoHandle.Y, GizmoHandle.XY }, planar.Shown.Free.ToHashSet());
            Assert.True(Math.Abs(Math.Abs(planar.Shown.Frame.Z.X) - 1) < Close, $"The third axis {planar.Shown.Frame.Z} is not the normal x.");
        }

        foreach (var kind in new[] { JointRecord.Fixed, JointRecord.Pivot })
        {
            var held = await Joined(kind);
            using (held.Host)
            {
                Assert.Empty(held.Shown.Free);
                Near(held.Shown.Connector.U, held.Shown.Frame.X);
                Near(held.Shown.Connector.Normal, held.Shown.Frame.Z);
            }
        }
    }

    // Item 2: a locked arrow takes no press and draws grey; a locked square does not draw. With no set of free handles, the translate
    // gizmo of a free body keeps each handle.
    [Fact]
    public async Task A_Locked_Arrow_Takes_No_Press_And_Is_Grey()
    {
        var slider = await Joined(JointRecord.Slider);
        using var hosted = slider.Host;
        var camera = Seen();
        var layout = TranslateGizmo.Layout(camera, 1280, 720, slider.Shown.Origin, slider.Shown.Frame) ?? throw new InvalidOperationException("No layout.");
        var x = Vector2.Lerp(layout.Origin, layout.Ends[GizmoHandle.X], 0.7f);
        var y = Vector2.Lerp(layout.Origin, layout.Ends[GizmoHandle.Y], 0.7f);
        Assert.Equal(GizmoHandle.X, TranslateGizmo.Hit(layout, x.X, x.Y, slider.Shown.Free));
        Assert.Null(TranslateGizmo.Hit(layout, y.X, y.Y, slider.Shown.Free));
        Assert.Equal(GizmoHandle.Y, TranslateGizmo.Hit(layout, y.X, y.Y));

        var shapes = TranslateGizmo.Shapes(layout, null, slider.Shown.Free);
        Assert.Equal([GizmoHandle.X, GizmoHandle.Y, GizmoHandle.Z], shapes.Select(shape => shape.Handle));
        Assert.Equal([false, true, true], shapes.Select(shape => shape.Colour == TranslateGizmo.Locked));
        Assert.Equal(6, TranslateGizmo.Shapes(layout, null).Count);
    }

    // Item 4: a drag gives a whole tenth of the unit of the Document along the free move, and a distance of a slider outside its
    // limits gives the nearer limit. A planar joint takes the parts along U and V. The text of the value has the unit of the Document.
    [Fact]
    public async Task A_Drag_Gives_A_Whole_Tenth_And_Stops_At_The_Limit()
    {
        var slider = await Joined(JointRecord.Slider);
        using (slider.Host)
        {
            Assert.Equal(3.0, JointGizmo.Moved(slider.Shown, (3.04, 5, 7)).Distance);
            Assert.Equal(10.0, JointGizmo.Moved(slider.Shown, (12, 0, 0)).Distance);
            Assert.Equal(0.0, JointGizmo.Moved(slider.Shown, (-1, 0, 0)).Distance);
            Assert.Equal(new Vector3(2.5f, 0, 0), JointGizmo.Shift(slider.Shown, slider.Joint.Value with { Distance = 2.5 }));
            Assert.Equal("2.5 mm", JointGizmo.Text(slider.Joint, slider.Joint.Value with { Distance = 2.5 }, Document.Millimetre));
        }

        var planar = await Joined(JointRecord.Planar);
        using (planar.Host)
        {
            var c = planar.Shown.Connector;
            var offset = ((2 * c.U.X) + (-1.26 * c.V.X), (2 * c.U.Y) + (-1.26 * c.V.Y), (2 * c.U.Z) + (-1.26 * c.V.Z));
            var moved = JointGizmo.Moved(planar.Shown, offset);
            var start = planar.Joint.Value;
            Assert.Equal((start.U + 2.0, start.V - 1.3), (moved.U, moved.V));
            Assert.Equal(planar.Joint.Value.Distance, moved.Distance);
            Assert.Equal("U 2 mm, V -1.3 mm", JointGizmo.Text(planar.Joint, start with { U = 2, V = -1.3 }, Document.Millimetre));
        }
    }

    // Item 4: the end of a drag of the free arrow sends one SetJointValue with the distance, and the drawing of the child follows the
    // drag; a cancel and a press on a locked arrow send nothing.
    [Fact]
    public async Task The_End_Of_A_Drag_Sends_One_SetJointValue_And_A_Locked_Arrow_Sends_None()
    {
        var slider = await Joined(JointRecord.Slider);
        using var hosted = slider.Host;
        var session = slider.Host.Session;
        var camera = Seen();
        var move = new JointMoveActions(session);
        var previews = new List<Vector3?>();
        void Preview(JointRecord _, Vector3? shift) => previews.Add(shift);
        var from = Pixel(camera, (22, 0, 0));
        var to = Pixel(camera, (25, 0, 0));
        var count = await session.Read((document, _) => document.Log.Count);

        Assert.True(move.Apply(new GizmoStartIntent(GizmoHandle.Y, from.X, from.Y), camera, 1280, 720, slider.Shown, Preview, move.Send, out _));
        Assert.Null(move.Value);
        Assert.True(move.Apply(new GizmoStartIntent(GizmoHandle.X, from.X, from.Y), camera, 1280, 720, slider.Shown, Preview, move.Send, out _));
        Assert.True(move.Apply(new GizmoMoveIntent(to.X, to.Y), camera, 1280, 720, slider.Shown, Preview, move.Send, out _));
        Assert.Equal(3.0, move.Value?.Distance);
        Assert.True(move.Apply(new GizmoCancelIntent(), camera, 1280, 720, slider.Shown, Preview, move.Send, out _));
        Assert.Equal([new Vector3(3, 0, 0), null], previews);
        Assert.Equal(count, await session.Read((document, _) => document.Log.Count));

        // The ring of a turn is not a handle of the joint gizmo, and an arrow of the joint gizmo is not the ring of the turn.
        Assert.False(move.Apply(new GizmoStartIntent(GizmoHandle.Turn, from.X, from.Y), camera, 1280, 720, slider.Shown, Preview, move.Send, out _));
        var turn = new TurnActions(session);
        Assert.False(turn.Apply(new GizmoStartIntent(GizmoHandle.X, from.X, from.Y), camera, 1280, 720, (slider.Joint, slider.Shown.Connector), (_, _, _) => { }, turn.Send, out _));
        Assert.Null(turn.Value);

        // A drag that ends at its start sends nothing.
        Assert.True(move.Apply(new GizmoStartIntent(GizmoHandle.X, from.X, from.Y), camera, 1280, 720, slider.Shown, Preview, move.Send, out _));
        Assert.True(move.Apply(new GizmoEndIntent(from.X, from.Y), camera, 1280, 720, slider.Shown, Preview, move.Send, out _));
        Assert.Equal(count, await session.Read((document, _) => document.Log.Count));

        Assert.True(move.Apply(new GizmoStartIntent(GizmoHandle.X, from.X, from.Y), camera, 1280, 720, slider.Shown, Preview, move.Send, out _));
        Assert.True(move.Apply(new GizmoEndIntent(to.X, to.Y), camera, 1280, 720, slider.Shown, Preview, move.Send, out var rejection));
        Assert.Null(rejection);
        Assert.Null(previews[^1]);
        Assert.Equal(count + 1, await session.Read((document, _) => document.Log.Count));
        Assert.Equal(3.0, await session.Read((document, _) => document.Joints.Single(joint => joint.Id == slider.Joint.Id).Value.Distance));
    }

    // Finding V246 (TASK-0553): the choices of the host are functions that a test drives. The gizmo shows on a held body and not on
    // its parent; a pivot always has a ring, a planar joint has one when its turn is free, and a slider has none; during a drag the
    // gizmo moves with the value; a press takes a free arrow first, then the ring, and a locked arrow gives nothing.
    [Fact]
    public async Task The_Host_Choices_Of_The_Gizmo_And_Of_The_Ring()
    {
        var planar = await Joined(JointRecord.Planar);
        using var hosted = planar.Host;
        var session = planar.Host.Session;
        var (joints, placements, motions) = await session.Read((document, _) => (
            document.Joints.ToList(),
            document.Bodies.ToDictionary(body => body.Handle.Id, Placements.Of),
            GetFreeMotionsQueryHandler.Of(document).Bodies.Single(body => body.BodyId == planar.Child).Motions));
        IReadOnlyList<LiveBody> live = [new(planar.Parent, "Box", "Base", true), new(planar.Child, "Box", "Arm", true)];

        var shown = JointGizmo.ForBody(planar.Child, joints, live, id => placements[id], motions) ?? throw new InvalidOperationException("No gizmo.");
        Assert.Equal(planar.Shown.Frame, shown.Frame);
        Assert.Equal(planar.Shown.Free.ToHashSet(), shown.Free.ToHashSet());
        Assert.Null(JointGizmo.ForBody(planar.Parent, joints, live, id => placements[id], []));

        var c = planar.Shown.Connector;
        Assert.NotNull(JointGizmo.Ring(planar.Joint, c, motions));
        Assert.Null(JointGizmo.Ring(planar.Joint, c, []));
        Assert.Same(c, JointGizmo.Ring(planar.Joint with { Kind = JointRecord.Pivot }, c, []));
        Assert.Null(JointGizmo.Ring(planar.Joint with { Kind = JointRecord.Slider }, c, motions));

        var camera = Seen();
        var rest = JointGizmo.Layout(camera, 1280, 720, shown, null) ?? throw new InvalidOperationException("No layout.");
        var dragged = JointGizmo.Layout(camera, 1280, 720, shown, planar.Joint.Value with { U = planar.Joint.Value.U + 2 }) ?? throw new InvalidOperationException("No layout.");
        var o = shown.Origin;
        Assert.True(Vector2.Distance(Pixel(camera, (o.X + (2 * c.U.X), o.Y + (2 * c.U.Y), o.Z + (2 * c.U.Z))), dragged.Origin) < 0.01f);
        Assert.True(Vector2.Distance(Pixel(camera, o), rest.Origin) < 0.01f);

        var onX = Vector2.Lerp(rest.Origin, rest.Ends[GizmoHandle.X], 0.7f);
        var onZ = Vector2.Lerp(rest.Origin, rest.Ends[GizmoHandle.Z], 0.7f);
        Assert.Equal(GizmoHandle.X, JointGizmo.Hit(rest, shown.Free, null, onX.X, onX.Y));
        Assert.Null(JointGizmo.Hit(rest, shown.Free, null, onZ.X, onZ.Y));
        var ring = TurnHandle.Layout(camera, 1280, 720, JointGizmo.TurnAxis(planar.Joint, c), planar.Joint.Value, null, null) ?? throw new InvalidOperationException("No ring.");
        Assert.Equal(GizmoHandle.Turn, JointGizmo.Hit(rest, shown.Free, ring, ring.Knob.X, ring.Knob.Y));

        // Where the free arrow X meets the ring, the arrow wins.
        var both = Enumerable.Range(1, 99).Select(i => Vector2.Lerp(rest.Origin, rest.Ends[GizmoHandle.X], i / 100f))
            .First(point => TurnHandle.Hit(ring, point.X, point.Y) && TranslateGizmo.Hit(rest, point.X, point.Y, shown.Free) == GizmoHandle.X);
        Assert.Equal(GizmoHandle.X, JointGizmo.Hit(rest, shown.Free, ring, both.X, both.Y));
    }

    // ADR-0241 item 1 (phase R38b2, TASK-0554): a press on the body takes the handle Body when the joint has a free move or is a pivot
    // with its ring; a press on a free arrow or on the ring keeps that handle; a press beside the body, and a press on a body whose
    // joint is fixed, take no handle, so they orbit.
    [Fact]
    public async Task A_Press_On_The_Body_Takes_The_Body_When_It_Can_Move()
    {
        var camera = Seen();
        foreach (var kind in new[] { JointRecord.Slider, JointRecord.Planar, JointRecord.Pivot, JointRecord.Fixed })
        {
            var held = await Joined(kind);
            using var hosted = held.Host;
            var layout = JointGizmo.Layout(camera, 1280, 720, held.Shown, null) ?? throw new InvalidOperationException("No layout.");
            var ring = kind == JointRecord.Pivot ? TurnHandle.Layout(camera, 1280, 720, held.Shown.Connector, held.Joint.Value, held.Joint.Limits, null) : null;
            var moves = kind is JointRecord.Slider or JointRecord.Planar || ring is not null;
            Assert.Equal(moves ? GizmoHandle.Body : null, JointGizmo.Press(layout, held.Shown, ring, 4, 4, (_, _) => true));
            Assert.Null(JointGizmo.Press(layout, held.Shown, ring, 4, 4, (_, _) => false));
            if (kind == JointRecord.Pivot)
                Assert.Null(JointGizmo.Press(layout, held.Shown, null, 4, 4, (_, _) => true));
            if (kind == JointRecord.Slider)
            {
                var onX = Vector2.Lerp(layout.Origin, layout.Ends[GizmoHandle.X], 0.7f);
                Assert.Equal(GizmoHandle.X, JointGizmo.Press(layout, held.Shown, ring, onX.X, onX.Y, (_, _) => true));
            }
        }
    }

    // ADR-0241 item 1: the point under a pixel on the body, and none when another body is in front or no body is there.
    [Fact]
    public void The_Point_Of_The_Body_Is_Under_The_Press_And_Not_Behind_Another_Body()
    {
        var camera = Seen();
        PickBody Square(Guid id, double z, bool visible = true, double half = 10)
            => new(id, [-half, -half, z, half, -half, z, half, half, z, -half, half, z], [0, 1, 2, 0, 2, 3], visible);
        var (low, high) = (Guid.NewGuid(), Guid.NewGuid());
        var at = Pixel(camera, (2, 3, 5));

        // The pixel is in single precision, so the point is within 0.001.
        var point = JointGizmo.PointOn(camera, 1280, 720, [Square(low, 0), Square(high, 5)], high, at.X, at.Y) ?? throw new InvalidOperationException("No point.");
        Assert.True(Math.Abs(point.X - 2) < 1e-3 && Math.Abs(point.Y - 3) < 1e-3 && Math.Abs(point.Z - 5) < 1e-9, $"The point is {point}.");
        Assert.Null(JointGizmo.PointOn(camera, 1280, 720, [Square(low, 0, half: 1000), Square(high, 5)], low, at.X, at.Y));
        Assert.NotNull(JointGizmo.PointOn(camera, 1280, 720, [Square(low, 0, half: 1000), Square(high, 5, visible: false)], low, at.X, at.Y));
        var beside = Pixel(camera, (40, 30, 5));
        Assert.Null(JointGizmo.PointOn(camera, 1280, 720, [Square(low, 0), Square(high, 5)], high, beside.X, beside.Y));
    }

    // ADR-0241 item 2: a press on the body moves it along its free moves from the point under the press, so that point follows the
    // pointer: a slider takes its free arrow, and a planar joint the square of its face. The press on the body of a fixed joint
    // starts no drag.
    [Fact]
    public async Task A_Drag_Of_The_Body_Keeps_The_Point_Under_The_Pointer()
    {
        var camera = Seen();
        static (double X, double Y, double Z) Plus((double X, double Y, double Z) p, double k, (double X, double Y, double Z) d) => (p.X + (k * d.X), p.Y + (k * d.Y), p.Z + (k * d.Z));
        void Nothing(JointRecord _, Vector3? shift) { }

        var slider = await Joined(JointRecord.Slider);
        using (slider.Host)
        {
            var c = slider.Shown.Connector;
            var point = Plus(Plus(slider.Shown.Origin, 6, c.U), 4, c.V);
            var (from, to) = (Pixel(camera, point), Pixel(camera, Plus(point, 8, c.Normal)));
            var move = new JointMoveActions(slider.Host.Session);
            Assert.True(move.Apply(new GizmoStartIntent(GizmoHandle.Body, from.X, from.Y), camera, 1280, 720, slider.Shown, Nothing, move.Send, out _, (_, _) => point));
            Assert.Equal(GizmoHandle.X, move.Active);
            Assert.True(move.Apply(new GizmoMoveIntent(to.X, to.Y), camera, 1280, 720, slider.Shown, Nothing, move.Send, out _));
            Assert.Equal(8.0, move.Value?.Distance);
        }

        var planar = await Joined(JointRecord.Planar);
        using (planar.Host)
        {
            var c = planar.Shown.Connector;
            var point = Plus(planar.Shown.Origin, 6, c.Normal);
            var (from, to) = (Pixel(camera, point), Pixel(camera, Plus(point, 10, c.U)));
            var move = new JointMoveActions(planar.Host.Session);
            Assert.True(move.Apply(new GizmoStartIntent(GizmoHandle.Body, from.X, from.Y), camera, 1280, 720, planar.Shown, Nothing, move.Send, out _, (_, _) => point));
            Assert.Equal(GizmoHandle.XY, move.Active);
            Assert.True(move.Apply(new GizmoMoveIntent(to.X, to.Y), camera, 1280, 720, planar.Shown, Nothing, move.Send, out _));
            Assert.Equal(planar.Joint.Value.U + 10, move.Value?.U ?? double.NaN, 9);
            Assert.Equal(planar.Joint.Value.V, move.Value?.V ?? double.NaN, 9);
            var count = await planar.Host.Session.Read((document, _) => document.Log.Count);
            Assert.True(move.Apply(new GizmoEndIntent(to.X, to.Y), camera, 1280, 720, planar.Shown, Nothing, move.Send, out var rejection));
            Assert.Null(rejection);
            Assert.Equal(count + 1, await planar.Host.Session.Read((document, _) => document.Log.Count));
        }

        var fixedJoint = await Joined(JointRecord.Fixed);
        using (fixedJoint.Host)
        {
            var move = new JointMoveActions(fixedJoint.Host.Session);
            Assert.True(move.Apply(new GizmoStartIntent(GizmoHandle.Body, 4, 4), camera, 1280, 720, fixedJoint.Shown, Nothing, move.Send, out _, (_, _) => (0, 0, 0)));
            Assert.Null(move.Value);
            Assert.Null(move.Active);
        }
    }

    // ADR-0241 item 2: a press on the body of a pivot turns it as its ring does, and the turn drag takes no press on the body of
    // another kind, so the move drag gets it.
    [Fact]
    public async Task A_Drag_Of_The_Body_Of_A_Pivot_Turns_It()
    {
        var camera = Seen();
        var pivot = await Joined(JointRecord.Pivot);
        using (pivot.Host)
        {
            var c = pivot.Shown.Connector;
            var from = Pixel(camera, (c.Pivot.X + (8 * c.U.X), c.Pivot.Y + (8 * c.U.Y), c.Pivot.Z + (8 * c.U.Z)));
            var to = Pixel(camera, (c.Pivot.X + (8 * c.V.X), c.Pivot.Y + (8 * c.V.Y), c.Pivot.Z + (8 * c.V.Z)));
            var turn = new TurnActions(pivot.Host.Session);
            Assert.True(turn.Apply(new GizmoStartIntent(GizmoHandle.Body, from.X, from.Y), camera, 1280, 720, (pivot.Joint, c), (_, _, _) => { }, turn.Send, out _));
            Assert.True(turn.Apply(new GizmoMoveIntent(to.X, to.Y), camera, 1280, 720, (pivot.Joint, c), (_, _, _) => { }, turn.Send, out _));
            Assert.True(Math.Abs(turn.Value?.Cos ?? 1) < 1e-6 && Math.Abs(Math.Abs(turn.Value?.Sin ?? 0) - 1) < 1e-6, $"The turn is {turn.Value}.");
        }

        var slider = await Joined(JointRecord.Slider);
        using (slider.Host)
        {
            var turn = new TurnActions(slider.Host.Session);
            Assert.False(turn.Apply(new GizmoStartIntent(GizmoHandle.Body, 4, 4), camera, 1280, 720, (slider.Joint, slider.Shown.Connector), (_, _, _) => { }, turn.Send, out _));
        }
    }

    // Item 3: the turn of a planar joint is about the normal through the point that its value gives.
    [Fact]
    public async Task The_Turn_Of_A_Planar_Joint_Is_About_The_Point_Of_Its_Value()
    {
        var planar = await Joined(JointRecord.Planar);
        using var hosted = planar.Host;
        var c = planar.Shown.Connector;
        var joint = planar.Joint with { Value = planar.Joint.Value with { U = 2, V = -3 } };
        var axis = JointGizmo.TurnAxis(joint, c);
        Near((c.Pivot.X + (2 * c.U.X) - (3 * c.V.X), c.Pivot.Y + (2 * c.U.Y) - (3 * c.V.Y), c.Pivot.Z + (2 * c.U.Z) - (3 * c.V.Z)), axis.Pivot);
        Near(c.Normal, axis.Normal);
        Assert.Same(c, JointGizmo.TurnAxis(planar.Joint with { Kind = JointRecord.Pivot }, c));
    }

    // Item 5: the card of a board that a slider places and a planar face checks. After the slider moves the board 3 into the right
    // side, the check fails, and its line gives -3 mm and 0 degrees.
    [Fact]
    public async Task The_Card_Gives_The_State_And_How_Far_A_Failed_Face_Is()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var session = host.Session;
        var left = await Box(session, 2, 40, 60, x: -16);
        var right = await Box(session, 2, 40, 60, x: 16);
        var board = await Box(session, 30, 20, 2);
        var slider = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = left, ParentFeatureId = left, ParentElement = "+x",
            ChildBodyId = board, ChildFeatureId = board, ChildElement = "-x", Distance = 0, LowerDistance = 0, UpperDistance = 5,
        }), "jointId");
        await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Planar, ParentBodyId = right, ParentFeatureId = right, ParentElement = "-x",
            ChildBodyId = board, ChildFeatureId = board, ChildElement = "+x",
        });
        await Applied(session, new SetJointValueCommand { JointId = slider, Distance = 3 });
        var (joints, motions) = await session.Read((document, _) => (document.Joints.ToList(), GetFreeMotionsQueryHandler.Of(document)));
        IReadOnlyList<LiveBody> bodies = [new(left, "Box", "Left", true), new(right, "Box", "Right", true), new(board, "Box", "Board", true)];

        Assert.Equal(
            [
                new ConstraintCard.Line("partly fixed: 1 move", false),
                new ConstraintCard.Line("slider on Left: places", false),
                new ConstraintCard.Line("planar on Right: fails, -3 mm from its face, 0° off", true),
            ],
            ConstraintCard.Of(board, joints, bodies, motions, Document.Millimetre));
        Assert.Equal([new ConstraintCard.Line(ConstraintCard.ReadingText, false)], ConstraintCard.Of(board, joints, bodies, null, Document.Millimetre));
        Assert.Equal([new ConstraintCard.Line("free", false)], ConstraintCard.Of(left, joints, bodies, motions, Document.Millimetre));
    }

    // Finding V242 (TASK-0553): the reads that hold the session start again after a change of a shape, a place or a joint, and not
    // after a hide, a rename, a sheet, a requirement or a group. TASK-0627: the read of the screws takes the same count, so an event of
    // a screw counts.
    [Fact]
    public void Only_A_Change_Of_A_Shape_A_Place_Or_A_Joint_Counts()
    {
        var body = Guid.NewGuid();
        EventRecord Changed(string name, bool visible, double dx) => new(1, DateTime.UnixEpoch, Guid.Empty, null, "body.changed", new Dictionary<string, object?>
        {
            ["bodyId"] = body, ["name"] = name, ["visible"] = visible, ["geometry"] = "g1", ["fault"] = null,
            ["role"] = "print", ["placement"] = new Dictionary<string, object?> { ["qw"] = 1.0, ["dx"] = dx },
        });
        EventRecord Of(string kind) => new(1, DateTime.UnixEpoch, Guid.Empty, null, kind, new Dictionary<string, object?>());
        var shapes = new ShapeChanges();

        Assert.True(shapes.Take(Changed("Arm", true, 0)));
        Assert.False(shapes.Take(Changed("Arm 2", true, 0)));
        Assert.False(shapes.Take(Changed("Arm 2", false, 0)));
        Assert.True(shapes.Take(Changed("Arm 2", false, 5)));
        Assert.Equal([false, false, false, true, true, true, true, true], new[] { "sheet.created", "requirement.changed", "group.created", "joint.changed", "body.created", "sketch.created", "screw.created", "screw.removed" }.Select(kind => shapes.Take(Of(kind))));
        Assert.Equal(7, shapes.Count);
    }

    private static readonly LiveBody Base = new(Guid.Parse("85300000-0000-0000-0000-000000000001"), "Box", "Base", true);
    private static readonly LiveBody Arm = new(Guid.Parse("85300000-0000-0000-0000-000000000002"), "Box", "Arm", true);
    private static readonly Guid SliderId = Guid.Parse("85300000-0000-0000-0000-000000000003");
    private static readonly IReadOnlyList<LiveBody> Bodies = [Base, Arm];

    private static void Step(DesktopUi ui, Vector2 display, Guid? selection, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, display, Vector2.One, Bodies, selection, new DocumentLine("lamp.3de", null), ringCentre: selection is null ? null : display / 2f, ringBody: 80f);
    }

    private static PointerSample Pointer(Vector2 at, PointerPhase phase, ulong ms)
        => new(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, phase, ms * 1_000_000);

    // Item 5: "Status" is on the ring and in the command line of a body that a joint holds, and not of a body that no joint holds. A
    // tap opens the card with the lines of the host, the line of a constraint that fails is in it, and a second tap closes the card.
    // A change of the selection closes it too.
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(390, 844)]
    public void Status_Opens_The_Card_Of_A_Held_Body(int width, int height)
    {
        var display = new Vector2(width, height);
        using (var free = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre))
        {
            Step(free, display, Arm.Id);
            Assert.DoesNotContain(DesktopUi.BodyStatusLabel, free.RingLabels);
            Assert.DoesNotContain(DesktopUi.BodyStatusLabel, free.Commands(Bodies, Arm.Id).Select(command => command.Name));
        }

        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        ui.ShowJoint(new JointShown(Arm.Id, SliderId, JointRecord.Slider, JointValue.None));
        for (var i = 0; i < 3; i++)
            Step(ui, display, Arm.Id);
        Assert.Contains(DesktopUi.BodyStatusLabel, ui.RingLabels);
        Assert.Contains(DesktopUi.BodyStatusLabel, ui.Commands(Bodies, Arm.Id).Select(command => command.Name));
        Assert.Null(ui.StatusBody);

        var box = ui.ItemRectangle(DesktopUi.RingTextItem(DesktopUi.BodyStatusLabel)) ?? throw new InvalidOperationException("No Status on the ring.");
        var at = new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f);
        Step(ui, display, Arm.Id, Pointer(at, PointerPhase.Down, 0));
        Step(ui, display, Arm.Id, Pointer(at, PointerPhase.Up, 50));
        Assert.Equal(Arm.Id, ui.StatusBody);
        ui.ShowStatusCard([new ConstraintCard.Line("partly fixed: 1 move", false), new ConstraintCard.Line("planar on Base: fails, 2 mm from its face, 0° off", true)]);
        // A new window of ImGui takes its size in its first frame and its place in the next one.
        Step(ui, display, Arm.Id);
        Step(ui, display, Arm.Id);
        var card = ui.ItemRectangle(DesktopUi.StatusCardItem) ?? throw new InvalidOperationException("No card.");
        Assert.True(card.X >= 0 && card.Z <= width && card.Y >= 0 && card.W <= height, $"The card {card} is not inside the display.");
        var status = ui.ItemRectangle(DesktopUi.RingTextItem(DesktopUi.BodyStatusLabel))!.Value;
        Assert.False(card.X < status.Z && status.X < card.Z && card.Y < status.W && status.Y < card.W, $"The card {card} covers Status {status}.");
        Assert.NotNull(ui.ItemRectangle(DesktopUi.StatusCardLineItem(1)));

        var again = ui.ItemRectangle(DesktopUi.RingTextItem(DesktopUi.BodyStatusLabel)) ?? throw new InvalidOperationException("No Status on the ring.");
        at = new Vector2((again.X + again.Z) / 2f, (again.Y + again.W) / 2f);
        Step(ui, display, Arm.Id, Pointer(at, PointerPhase.Down, 1000));
        Step(ui, display, Arm.Id, Pointer(at, PointerPhase.Up, 1050));
        Assert.True(ui.StatusBody is null, $"card {card}, Status {again}, display {width} x {height}");

        ui.Commands(Bodies, Arm.Id).Single(command => command.Name == DesktopUi.BodyStatusLabel).Run();
        Assert.Equal(Arm.Id, ui.StatusBody);
        Step(ui, display, Base.Id);
        Assert.Null(ui.StatusBody);
    }

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
