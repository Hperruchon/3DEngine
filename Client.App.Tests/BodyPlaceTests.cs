using System.Numerics;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0202 (phase R27, TASK-0503): the turn and the snap of a body that no joint holds. "Turn" opens a pad of an angle about the
// axis of the Document nearest to the view, and its apply sends one PlaceBody that turns the body about the centre of its box;
// "Snap" shows when a face of the body is selected, and the next tap on a face of another body sends one PlaceByConnectors. An
// agent or an undo that changes the armed body sends nothing. ADR-0202 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class BodyPlaceTests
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

    private static async Task<Aabb> BoxOf(DocumentSession session, Guid body)
        => ((Aabb)(await session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!);

    private static Task<BodyPlacement> PlacementOf(DocumentSession session, Guid body)
        => session.Read((document, _) => Placements.Of(document.Bodies.Single(record => record.Handle.Id == body)));

    private static void Near(Aabb expected, Aabb actual, double close = 1e-6)
        => Assert.True(
            Math.Abs(expected.MinX - actual.MinX) < close && Math.Abs(expected.MinY - actual.MinY) < close && Math.Abs(expected.MinZ - actual.MinZ) < close
            && Math.Abs(expected.MaxX - actual.MaxX) < close && Math.Abs(expected.MaxY - actual.MaxY) < close && Math.Abs(expected.MaxZ - actual.MaxZ) < close,
            $"Expected {expected}, got {actual}.");

    private static IReadOnlyList<string> LogOf(DocumentSession session)
        => session.Read((document, _) => document.Log.Select(entry => entry.Command.Name).ToList()).GetAwaiter().GetResult();

    // Item 2: a whole number of quarter turns gives exact numbers, a whole turn and an angle that is not finite give no turn, and a
    // negative angle is the same turn as its positive remainder.
    [Fact]
    public void A_Quarter_Turn_Gives_Exact_Numbers_And_A_Whole_Turn_Gives_None()
    {
        var half = Math.Sqrt(0.5);
        Assert.Equal((half, half), BodyTurn.Half(90));
        Assert.Equal((0.0, 1.0), BodyTurn.Half(180));
        Assert.Equal((-half, half), BodyTurn.Half(270));
        Assert.Equal((-half, half), BodyTurn.Half(-90));
        Assert.Equal((half, half), BodyTurn.Half(450));
        Assert.Null(BodyTurn.Half(0));
        Assert.Null(BodyTurn.Half(360));
        Assert.Null(BodyTurn.Half(-720));
        Assert.Null(BodyTurn.Half(double.NaN));
        Assert.Null(BodyTurn.Half(double.PositiveInfinity));
        Assert.Equal(new BodyPlacement(half, 0, 0, half, 0, 0, 0), BodyTurn.Turned(BodyPlacement.Identity, (0, 0, 0), 2, 90));
        Assert.Null(BodyTurn.Turned(BodyPlacement.Identity, (0, 0, 0), 2, 360));
        Assert.Null(BodyTurn.Turned(BodyPlacement.Identity, (0, 0, 0), 3, 90));
    }

    // Item 2: the axis of the pad is the axis of the Document nearest to the direction of the view.
    [Fact]
    public void The_Axis_Of_The_Turn_Is_The_Axis_Nearest_To_The_View()
    {
        Assert.Equal(2, BodyTurn.ViewAxis(new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 80 }));
        Assert.Equal(1, BodyTurn.ViewAxis(new Camera { ZUp = true, YawDegrees = 10, PitchDegrees = 5 }));
        Assert.Equal(0, BodyTurn.ViewAxis(new Camera { ZUp = true, YawDegrees = 80, PitchDegrees = 5 }));
        Assert.Equal(1, BodyTurn.ViewAxis(new Camera { ZUp = false, YawDegrees = 30, PitchDegrees = 80 }));
    }

    // Item 2: the new placement turns the body about the centre of its box, so the centre stays and the sizes of the box follow the
    // turn; two turns compose; the command is one PlaceBody that keeps the handle of the body.
    [Fact]
    public async Task A_Turn_Turns_The_Body_About_The_Centre_Of_Its_Box()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var body = await Box(host.Session, 40, 30, 10, 5, 7, 2);
        var actions = new BodyActions(host.Session);
        var before = LogOf(host.Session).Count;

        var turned = BodyTurn.Turned(await PlacementOf(host.Session, body), (5, 7, 2), 2, 90) ?? throw new InvalidOperationException("No turn.");
        Assert.Null(actions.Place(body, turned));
        Near(new Aabb(-10, -13, -3, 20, 27, 7), await BoxOf(host.Session, body));
        Assert.Equal(["PlaceBody"], LogOf(host.Session).Skip(before));

        turned = BodyTurn.Turned(await PlacementOf(host.Session, body), (5, 7, 2), 0, 90) ?? throw new InvalidOperationException("No turn.");
        Assert.Null(actions.Place(body, turned));
        Near(new Aabb(-10, 2, -18, 20, 12, 22), await BoxOf(host.Session, body));

        var placement = await PlacementOf(host.Session, body);
        Assert.True(Math.Abs((placement.Qw * placement.Qw) + (placement.Qx * placement.Qx) + (placement.Qy * placement.Qy) + (placement.Qz * placement.Qz) - 1) < Close);
        Assert.Single(await host.Session.Read((document, _) => document.Bodies.Where(record => record.Handle.Id == body).ToList()));
    }

    // Item 4: a snap of the child by its face "-z" to the face "+z" of the parent sends one PlaceByConnectors, which puts the child
    // on the parent, face to face; a part of the parent that GetFaceAt does not name sends nothing.
    [Fact]
    public async Task A_Snap_Puts_The_Child_On_The_Face_Of_The_Parent()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var parent = await Box(host.Session, 40, 30, 10);
        var child = await Box(host.Session, 20, 10, 6, 60, 0, 0);
        var actions = new BodyActions(host.Session);
        var under = new PickHit(child, 1) { Point = (60, 0, -3), Normal = (0, 0, -1) };
        PickHit? Pick(double x, double y) => under;
        Assert.True(actions.Apply(new SelectIntent(1, 1), Pick, []));
        Assert.True(actions.Apply(new SelectIntent(1, 1), Pick, []));
        var face = actions.Face ?? throw new InvalidOperationException("No face of the child.");
        Assert.Equal("-z", face.Element);
        var before = LogOf(host.Session).Count;

        Assert.Null(actions.Snap(child, face, new PickHit(parent, 1) { Point = (0, 0, 5), Normal = (0, 0, 1) }));
        Assert.Equal(["PlaceByConnectors"], LogOf(host.Session).Skip(before));
        var box = await BoxOf(host.Session, child);
        Assert.True(Math.Abs(box.MinZ - 5) < 1e-6 && Math.Abs(box.MaxZ - 11) < 1e-6, $"The child at {box} is not on the face +z.");
        Assert.True(Math.Abs(box.MinX + box.MaxX) < 1e-6 && Math.Abs(box.MinY + box.MaxY) < 1e-6, $"The child at {box} is not on the centre of the face.");
        // The face "-z" of the child, and not another face, is on the parent: the turn of the snap keeps the axis z of the child up.
        var turn = await PlacementOf(host.Session, child);
        Assert.True(1 - (2 * ((turn.Qx * turn.Qx) + (turn.Qy * turn.Qy))) > 1 - Close, $"The snap turned the child over: {turn}.");
        Assert.Equal(child, actions.Selection);

        Assert.Equal(SnapArm.UnnamedFaceMessage, actions.Snap(child, face, new PickHit(parent, 1) { Point = (0, 0, 0), Normal = (0, 0, 1) }));
        Assert.Equal(before + 1, LogOf(host.Session).Count);
    }

    // Items 3 and 4: the arm takes the next tap and the key Escape; a change of the armed body since the arm, a tap on no body and a
    // tap on the armed body send nothing.
    [Fact]
    public void The_Arm_Takes_The_Next_Tap_And_A_Changed_Body_Sends_Nothing()
    {
        var arm = new SnapArm();
        var body = Guid.NewGuid();
        var other = Guid.NewGuid();
        var face = new DatumReference(body, "-z", null);
        var placement = new BodyPlacement(1, 0, 0, 0, 60, 0, 0);
        Assert.Equal(SnapArm.NoFaceMessage, arm.Arm(body, null, placement));
        Assert.Null(arm.Armed);
        Assert.False(arm.Take(new SelectIntent(1, 2), out _));
        Assert.Equal(SnapArm.NoFaceMessage, arm.Arm(null, face, placement));

        Assert.Equal(SnapArm.ArmedMessage, arm.Arm(body, face, placement));
        Assert.False(arm.Take(new OrbitIntent(1, 1), out _));
        Assert.True(arm.Take(new SelectIntent(1, 2), out var tap));
        Assert.Equal(new SelectIntent(1, 2), tap);
        Assert.True(arm.Take(new CancelIntent(ByKey: true), out tap));
        Assert.Null(tap);
        Assert.Null(arm.Armed);

        var armed = (body, face, placement);
        Assert.Null(SnapArm.Refusal(armed, body, face, placement, other));
        Assert.Equal(SnapArm.SameBodyMessage, SnapArm.Refusal(armed, body, face, placement, body));
        Assert.Equal(SnapArm.SameBodyMessage, SnapArm.Refusal(armed, body, face, placement, null));
        Assert.Equal(SnapArm.ChangedMessage, SnapArm.Refusal(armed, other, face, placement, other));
        Assert.Equal(SnapArm.ChangedMessage, SnapArm.Refusal(armed, body, new DatumReference(body, "+z", null), placement, other));
        Assert.Equal(SnapArm.ChangedMessage, SnapArm.Refusal(armed, body, face, placement with { Dx = 61 }, other));
        Assert.Equal(SnapArm.ChangedMessage, SnapArm.Refusal(armed, body, face, null, other));
    }

    private static readonly LiveBody Base = new(Guid.Parse("86000000-0000-0000-0000-000000000001"), "Box", "Base", true);
    private static readonly LiveBody Arm = new(Guid.Parse("86000000-0000-0000-0000-000000000002"), "Box", "Arm", true);
    private static readonly LiveBody Mesh = new(Guid.Parse("86000000-0000-0000-0000-000000000003"), ImportStlCommandHandler.MeshKind, "Scan", true);
    private static readonly IReadOnlyList<LiveBody> Bodies = [Base, Arm, Mesh];
    private static readonly FaceLine Face = new("Face -z of Arm", true, []);

    private static void Step(WindowUi ui, Vector2 display, Guid selection, FaceLine? face, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, display, Vector2.One, Bodies, selection, new DocumentLine("lamp.3de", null), face: face);
    }

    private static WindowUi Selected(Vector2 display, Guid selection, FaceLine? face, JointShown? joint = null)
    {
        var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        ui.Pieces.JointControls.Show(joint);
        for (var i = 0; i < 3; i++)
            Step(ui, display, selection, face);
        return ui;
    }

    // Items 1 and 3: a body that no joint holds has "Move" and "Turn", and "Snap" when a face is selected; a body that a joint
    // holds has neither "Turn" nor "Snap". ADR-0212 (phase R36, TASK-0520) gives the tools of a mesh body (MeshToolTests).
    [Fact]
    public void A_Free_Body_Has_Turn_And_With_A_Face_Snap()
    {
        var display = new Vector2(1440, 900);
        using (var ui = Selected(display, Arm.Id, null))
        {
            Assert.Contains(WindowUi.MoveLabel, ui.Names(Bodies, Arm.Id));
            Assert.Contains(CommandRun.Named(JointControls.TurnLabel), ui.Names(Bodies, Arm.Id));
            Assert.DoesNotContain(CommandRun.Named(PlaceControls.SnapLabel), ui.Names(Bodies, Arm.Id));
        }

        using (var ui = Selected(display, Arm.Id, Face))
            Assert.Contains(CommandRun.Named(PlaceControls.SnapLabel), ui.Names(Bodies, Arm.Id));

        using (var ui = Selected(display, Arm.Id, Face, new JointShown(Arm.Id, Guid.NewGuid(), JointRecord.Fixed, JointValue.None)))
        {
            Assert.DoesNotContain(CommandRun.Named(JointControls.TurnLabel), ui.Names(Bodies, Arm.Id));
            Assert.DoesNotContain(CommandRun.Named(PlaceControls.SnapLabel), ui.Names(Bodies, Arm.Id));
        }
    }

    // Item 2: "Turn" of a free body opens the pad "Turn about" the axis of the view, at 0 degrees, and an apply of 90 gives one
    // TurnBodyAction with that axis; "Snap" gives one SnapBodyAction.
    [Theory]
    [InlineData(1440, 900)]
    [InlineData(390, 844)]
    public void Turn_Opens_The_Pad_Of_The_Turn_And_Snap_Arms_The_Tap(int width, int height)
    {
        var display = new Vector2(width, height);
        using var ui = Selected(display, Arm.Id, Face);
        ui.Pieces.PlaceControls.Show(0, null);
        ui.TakeActions();
        void Use(string label)
        {
            ui.Run(Bodies, Arm.Id, label);
            Step(ui, display, Arm.Id, Face);
        }

        Use(CommandRun.Named(JointControls.TurnLabel));
        Assert.Empty(ui.TakeActions());
        var pad = ui.Pieces.NumberPad.Pad ?? throw new InvalidOperationException("Turn opened no pad.");
        Assert.Equal("Turn about x", pad.Title);
        Assert.Equal(JointControls.DegreeUnit, pad.Unit);
        Assert.Equal([new Client.Core.Numeric.PadField("angle", "0")], pad.Fields);

        pad.Clear();
        Step(ui, display, Arm.Id, Face, new TextSample("90", 0));
        Step(ui, display, Arm.Id, Face, new KeySample(InputKey.Enter, true, KeyModifiers.None, 0));
        Assert.Equal([new TurnBodyAction(Arm.Id, 0, 90)], ui.TakeActions());
        ui.Pieces.NumberPad.End(null);
        Step(ui, display, Arm.Id, Face);
        Step(ui, display, Arm.Id, Face);

        Use(CommandRun.Named(PlaceControls.SnapLabel));
        Assert.Equal([new SnapBodyAction(Arm.Id)], ui.TakeActions());
    }
}
