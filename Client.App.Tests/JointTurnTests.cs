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

    private static readonly LiveBody Base = new(Guid.Parse("85000000-0000-0000-0000-000000000001"), "Box", "Base", true);
    private static readonly LiveBody Arm = new(Guid.Parse("85000000-0000-0000-0000-000000000002"), "Box", "Arm", true);
    private static readonly IReadOnlyList<LiveBody> Bodies = [Base, Arm];
}
