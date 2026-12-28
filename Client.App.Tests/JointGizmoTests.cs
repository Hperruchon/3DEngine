using System.Numerics;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Gizmo;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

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
        Distance = Slides(kind) ? 0 : null, LowerDistance = Slides(kind) ? 0 : null, UpperDistance = Slides(kind) ? 10 : null,
        Cos = kind == JointRecord.Pivot ? 1 : null, Sin = kind == JointRecord.Pivot ? 0 : null,
    };

    private static bool Slides(string kind) => kind is JointRecord.Slider or JointRecord.TurningSlide;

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

    // Row S11.3: a drag of the part of a turning slide along its axis slides it to its limit, a drag across it turns it and keeps the
    // distance, and less than eight points of the screen do nothing.
    [Fact]
    public async Task A_Drag_Of_The_Part_Of_A_Turning_Slide_Slides_Or_Turns()
    {
        var scene = await Joined(JointRecord.TurningSlide);
        using var hosted = scene.Host;
        var session = scene.Host.Session;
        var camera = Seen();
        var (move, turn, choice) = (new JointMoveActions(session), new TurnActions(session), new SlideOrTurn());
        var count = await session.Read((document, _) => document.Log.Count);

        async Task<JointValue> Drag(Vector2 from, Vector2 to)
        {
            var (joint, placement, motions) = await session.Read((document, _) => (document.Joints.Single(item => item.Id == scene.Joint.Id),
                Placements.Of(document.Bodies.Single(body => body.Handle.Id == scene.Parent)),
                GetFreeMotionsQueryHandler.Of(document).Bodies.Single(body => body.BodyId == scene.Child).Motions));
            var shown = JointGizmo.Of(joint, TurnHandle.Of(joint, placement), motions);
            var ring = JointGizmo.Ring(joint, shown.Connector, motions)!;
            Assert.Equal((shown.Origin, TurnHandle.RadiusPoints), (ring.Pivot, ring.Points));
            Intent[] intents = [new GizmoStartIntent(GizmoHandle.Body, from.X, from.Y), new GizmoMoveIntent(to.X, to.Y), new GizmoEndIntent(to.X, to.Y)];
            foreach (var intent in choice.Of(intents, camera, 1280, 720, shown))
            {
                if (!turn.Apply(intent, camera, 1280, 720, (joint, ring), (_, _, _) => { }, turn.Send, out var refused, (_, _) => (22, 0, 3)))
                    Assert.True(move.Apply(intent, camera, 1280, 720, shown, (_, _) => { }, move.Send, out refused, (_, _) => (22, 0, 3)));
                Assert.Null(refused);
            }

            return await session.Read((document, _) => document.Joints.Single(item => item.Id == scene.Joint.Id).Value);
        }

        var press = Pixel(camera, (22, 0, 3));
        await Drag(press, press + new Vector2(5, 0));
        Assert.Equal(count, await session.Read((document, _) => document.Log.Count));
        Assert.Equal((1.0, 10.0), await Drag(press, Pixel(camera, (62, 0, 3))) is var slid ? (slid.Cos, slid.Distance) : default);
        var turned = await Drag(Pixel(camera, (30, 0, 8)), Pixel(camera, (30, 8, 0)));
        // The plane of the ring is at x = 30 now, so the pointer goes from +z to +y: a quarter turn, and the slide stays.
        Assert.Equal((0.0, 1.0, 10.0), (turned.Cos, Math.Abs(turned.Sin), turned.Distance));
        Assert.Equal(count + 2, await session.Read((document, _) => document.Log.Count));
        Assert.Equal(CommandStatus.Applied, (await session.Apply(new UndoCommand())).Status);
        Assert.Equal((1.0, 10.0), await session.Read((document, _) => document.Joints.Single(item => item.Id == scene.Joint.Id).Value is var back ? (back.Cos, back.Distance) : default));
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

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
