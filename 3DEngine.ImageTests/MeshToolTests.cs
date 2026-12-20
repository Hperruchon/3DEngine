using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Queries;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Picking;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0212 (phase R36, TASK-0520): the mesh tools of the window. A mesh body that no joint holds has "Turn", "Snap" with no
// selected face, and "Joint", and no "Move". A tap on a mesh gives a connector of the mode "frame" in the frame of the body; the
// snap puts the two tap points together; the tool "Joint" takes three taps on each rim and a kind, and sends one AddJoint of two
// rims that face the eye. The turn handle of R23 reads the frame of a mesh connector. ADR-0212 names this file in its enforced-by
// field.
[Collection(DearImGui.Collection)]
public sealed class MeshToolTests
{
    private const double Close = 1e-9;

    // A cube of 10 mm from (0, 0, 0) to (10, 10, 10), as MeshConnectorTests gives it.
    private static readonly float[][] Cube =
    [
        [0, 0, 0, 0, 10, 0, 10, 10, 0], [0, 0, 0, 10, 10, 0, 10, 0, 0],
        [0, 0, 10, 10, 0, 10, 10, 10, 10], [0, 0, 10, 10, 10, 10, 0, 10, 10],
        [0, 0, 0, 10, 0, 0, 10, 0, 10], [0, 0, 0, 10, 0, 10, 0, 0, 10],
        [0, 10, 0, 0, 10, 10, 10, 10, 10], [0, 10, 0, 10, 10, 10, 10, 10, 0],
        [0, 0, 0, 0, 0, 10, 0, 10, 10], [0, 0, 0, 0, 10, 10, 0, 10, 0],
        [10, 0, 0, 10, 10, 0, 10, 10, 10], [10, 0, 0, 10, 10, 10, 10, 0, 10],
    ];

    private static byte[] Stl(float[][] triangles)
    {
        var bytes = new byte[84 + (50 * triangles.Length)];
        Encoding.ASCII.GetBytes("a test cube").CopyTo(bytes, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(80), (uint)triangles.Length);
        for (var t = 0; t < triangles.Length; t++)
        {
            for (var i = 0; i < 9; i++)
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(84 + (50 * t) + 12 + (i * 4)), triangles[t][i]);
        }

        return bytes;
    }

    private static (DocumentSession Session, AssetBytes Assets) NewSession()
    {
        var assets = new AssetBytes();
        return (new DocumentSession(EngineHosting.CreateDefault(new InProcessMeshBackend(), assets: assets)), assets);
    }

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task Place(DocumentSession session, Guid body, double x, double y, double z)
        => await Applied(session, new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = y, Dz = z });

    private static async Task<Guid> Mesh(DocumentSession session, AssetBytes assets, double x = 0, double y = 0, double z = 0)
    {
        var mesh = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(Cube)), BodyName = "cube.stl" }), "bodyId");
        if (x != 0 || y != 0 || z != 0)
            await Place(session, mesh, x, y, z);
        return mesh;
    }

    private static async Task<Aabb> BoxOf(DocumentSession session, Guid body)
        => ((Aabb)(await session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!);

    private static Task<BodyPlacement> PlacementOf(DocumentSession session, Guid body)
        => session.Read((document, _) => Placements.Of(document.Bodies.Single(record => record.Handle.Id == body)));

    private static IReadOnlyList<Command> LogOf(DocumentSession session)
        => session.Read((document, _) => document.Log.Select(entry => entry.Command).ToList()).GetAwaiter().GetResult();

    private static void Near(Aabb expected, Aabb actual, double close = 1e-6)
        => Assert.True(
            Math.Abs(expected.MinX - actual.MinX) < close && Math.Abs(expected.MinY - actual.MinY) < close && Math.Abs(expected.MinZ - actual.MinZ) < close
            && Math.Abs(expected.MaxX - actual.MaxX) < close && Math.Abs(expected.MaxY - actual.MaxY) < close && Math.Abs(expected.MaxZ - actual.MaxZ) < close,
            $"Expected {expected}, got {actual}.");

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual)
        => Assert.True(Math.Abs(expected.X - actual.X) < Close && Math.Abs(expected.Y - actual.Y) < Close && Math.Abs(expected.Z - actual.Z) < Close,
            $"Expected {expected}, got {actual}.");

    // A hit on a body at a point of the scene, with the normal of the triangle turned to the eye and its first corner.
    private static PickHit Hit(Guid body, (double X, double Y, double Z) point, (double X, double Y, double Z) normal, (double X, double Y, double Z) corner)
        => new(body, 1) { Point = point, Normal = normal, Corner = corner };

    // Item 3: a point of the scene goes into the frame of the body by the inverse of its placement; the connector of a tap gives
    // the tap point, the normal and the first corner of the triangle in that frame.
    [Fact]
    public void The_Tap_Of_A_Mesh_Goes_Into_The_Frame_Of_The_Body()
    {
        var half = Math.Sqrt(0.5);
        var placement = new BodyPlacement(half, 0, 0, half, 40, -3, 7);
        (double X, double Y, double Z) point = (2, 5, 9);
        var scene = Placements.Apply(placement, point.X, point.Y, point.Z);
        Near(point, MeshTap.ToBody(placement, scene));
        Near((0, 0, 1), MeshTap.DirectionToBody(placement, Placements.Direction(placement, 0, 0, 1)));
        Near((1, 0, 0), MeshTap.DirectionToBody(placement, Placements.Direction(placement, 1, 0, 0)));
        Near((2, 5, 9), MeshTap.ToBody(placement with { Qw = 2 * half, Qz = 2 * half }, scene));

        var body = Guid.NewGuid();
        var connector = MeshTap.Frame(Hit(body, Placements.Apply(placement, 5, 5, 10), Placements.Direction(placement, 0, 0, 1), Placements.Apply(placement, 0, 0, 10)), placement);
        Assert.Equal(MeshConnector.Frame, connector.Mode);
        Near((5, 5, 10), connector.P1);
        Near((0, 0, 1), connector.P2);
        Near((0, 0, 10), connector.P3);

        // Items 5 and 6: a tap of a rim keeps the direction to the eye, also in the frame of the body.
        var tap = MeshTap.Of(Hit(body, Placements.Apply(placement, 5, 5, 10), (0, 0, 1), (0, 0, 0)), placement, Placements.Direction(placement, 0, 1, 0));
        Near((5, 5, 10), tap.Point);
        Near((0, 1, 0), tap.Eye);
    }

    // Item 3: the pick gives the first corner of the hit triangle, in the order of the vertices of the tessellation, and the normal
    // turned to the eye.
    [Fact]
    public void The_Pick_Gives_The_First_Corner_Of_The_Hit_Triangle()
    {
        var body = Guid.NewGuid();
        var triangle = new PickBody(body, [0, 0, 0, 10, 0, 0, 0, 10, 0, 0, 0, 5, 10, 0, 5, 0, 10, 5], [3, 4, 5, 0, 1, 2], true);
        var hit = Picker.Nearest(new Ray((2, 2, 20), (0, 0, -1)), [triangle]) ?? throw new InvalidOperationException("No hit.");
        Near((2, 2, 5), hit.Point);
        Near((0, 0, 1), hit.Normal);
        Near((0, 0, 5), hit.Corner);

        var below = Picker.Nearest(new Ray((2, 2, -20), (0, 0, 1)), [triangle]) ?? throw new InvalidOperationException("No hit.");
        Near((0, 0, -1), below.Normal);
        Near((0, 0, 0), below.Corner);
    }

    // Item 6: the window puts the points of a rim in the order whose normal points to the eye, whatever the order of the taps.
    [Fact]
    public void The_Points_Of_A_Rim_Face_The_Eye_In_Each_Order_Of_The_Taps()
    {
        static MeshTapPoint Up((double X, double Y, double Z) p) => new(p, (0, 0, 1));
        static MeshTapPoint Down((double X, double Y, double Z) p) => new(p, (0, 0, -1));
        (double X, double Y, double Z) a = (10, 5, 10), b = (5, 10, 10), c = (0, 5, 10);

        Assert.Equal(new MeshConnector(MeshConnector.Rim, a, b, c), MeshTap.Rim(Up(a), Up(b), Up(c)));
        Assert.Equal(new MeshConnector(MeshConnector.Rim, a, b, c), MeshTap.Rim(Up(a), Up(c), Up(b)));
        Assert.Equal(new MeshConnector(MeshConnector.Rim, a, c, b), MeshTap.Rim(Down(a), Down(b), Down(c)));
        Assert.Equal(new MeshConnector(MeshConnector.Rim, a, c, b), MeshTap.Rim(Down(a), Down(c), Down(b)));
    }

    // Item 4: each pair of sides of "Snap" with a mesh sends one PlaceByConnectors, and the tap point of the child goes to the tap
    // point of a mesh parent, or to the origin of the face of a parent with faces.
    [Fact]
    public async Task A_Snap_With_A_Mesh_Puts_The_Tap_Points_Together()
    {
        var (session, assets) = NewSession();
        var actions = new BodyActions(session);
        var parentMesh = await Mesh(session, assets);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }), "bodyId");
        await Place(session, box, -60, 0, 0);
        var childMesh = await Mesh(session, assets, 60, 0, 0);

        // A mesh child on a mesh parent: the centre of the bottom of the child goes to the centre of the top of the parent.
        var childTap = MeshTap.Frame(Hit(childMesh, (65, 5, 0), (0, 0, -1), (60, 0, 0)), await PlacementOf(session, childMesh));
        var before = LogOf(session).Count;
        Assert.Null(actions.Snap(childMesh, null, Hit(parentMesh, (5, 5, 10), (0, 0, 1), (0, 0, 10)), childTap,
            MeshTap.Frame(Hit(parentMesh, (5, 5, 10), (0, 0, 1), (0, 0, 10)), await PlacementOf(session, parentMesh))));
        var placed = Assert.IsType<PlaceByConnectorsCommand>(Assert.Single(LogOf(session).Skip(before)));
        Assert.Equal((MeshConnector.Frame, MeshConnector.Frame), (placed.ParentMesh, placed.ChildMesh));
        Assert.Null(placed.ParentElement);
        Near(new Aabb(0, 0, 10, 10, 10, 20), await BoxOf(session, childMesh));

        // A mesh child on the face +z of a box: the tap point goes to the origin of the face, the centre of the face.
        Assert.Null(actions.Snap(childMesh, null, Hit(box, (-60, 0, 5), (0, 0, 1), (-80, -15, 5)), childTap));
        var onBox = await BoxOf(session, childMesh);
        Assert.True(Math.Abs(onBox.MinZ - 5) < 1e-6 && Math.Abs(onBox.MaxZ - 15) < 1e-6, $"The child at {onBox} is not on the face +z.");
        Assert.True(Math.Abs(onBox.MinX + onBox.MaxX + 120) < 1e-6 && Math.Abs(onBox.MinY + onBox.MaxY) < 1e-6, $"The child at {onBox} is not on the centre of the face.");

        // A box child by its face -z on a mesh parent: the origin of the face goes to the tap point.
        Assert.True(actions.Apply(new SelectIntent(1, 1), (_, _) => Hit(box, (-60, 0, -5), (0, 0, -1), (-80, -15, -5)), []));
        Assert.True(actions.Apply(new SelectIntent(1, 1), (_, _) => Hit(box, (-60, 0, -5), (0, 0, -1), (-80, -15, -5)), []));
        var face = actions.Face ?? throw new InvalidOperationException("No face of the box.");
        Assert.Equal("-z", face.Element);
        Assert.Null(actions.Snap(box, face, Hit(parentMesh, (5, 5, 10), (0, 0, 1), (0, 0, 10)), null,
            MeshTap.Frame(Hit(parentMesh, (5, 5, 10), (0, 0, 1), (0, 0, 10)), await PlacementOf(session, parentMesh))));
        var onMesh = await BoxOf(session, box);
        Assert.True(Math.Abs(onMesh.MinZ - 10) < 1e-6 && Math.Abs(onMesh.MaxZ - 20) < 1e-6, $"The box at {onMesh} is not on the top of the mesh.");
        Assert.True(Math.Abs(onMesh.MinX + onMesh.MaxX - 10) < 1e-6 && Math.Abs(onMesh.MinY + onMesh.MaxY - 10) < 1e-6, $"The box at {onMesh} is not on the tap point.");

        // A tap on the first corner gives no direction U, and the engine refuses it.
        var corner = MeshTap.Frame(Hit(parentMesh, (0, 0, 10), (0, 0, 1), (0, 0, 10)), await PlacementOf(session, parentMesh));
        before = LogOf(session).Count;
        Assert.StartsWith("E-JOINT-CONNECTOR-INVALID", actions.Snap(childMesh, null, Hit(parentMesh, (0, 0, 10), (0, 0, 1), (0, 0, 10)), childTap, corner));
        Assert.Equal(before, LogOf(session).Count);
    }

    // Item 4: the arm of the snap of a mesh body takes a first tap on the body itself; a change of the body or a first tap on
    // another body ends it.
    [Fact]
    public void The_Snap_Of_A_Mesh_Takes_A_First_Tap_On_The_Body()
    {
        var arm = new SnapArm();
        var body = Guid.NewGuid();
        var other = Guid.NewGuid();
        var placement = new BodyPlacement(1, 0, 0, 0, 60, 0, 0);
        Assert.Equal(SnapArm.NoBodyMessage, arm.ArmMesh(null, placement));
        Assert.Null(arm.Armed);

        Assert.Equal(SnapArm.MeshChildMessage, arm.ArmMesh(body, placement));
        Assert.True(arm.WaitsForChild);
        var armed = arm.Armed ?? throw new InvalidOperationException("No arm.");
        Assert.Null(SnapArm.ChildRefusal(armed, body, placement, body));
        Assert.Equal(SnapArm.NotChildMessage, SnapArm.ChildRefusal(armed, body, placement, other));
        Assert.Equal(SnapArm.NotChildMessage, SnapArm.ChildRefusal(armed, body, placement, null));
        Assert.Equal(SnapArm.ChangedMessage, SnapArm.ChildRefusal(armed, other, placement, body));
        Assert.Equal(SnapArm.ChangedMessage, SnapArm.ChildRefusal(armed, body, placement with { Dz = 1 }, body));

        var connector = new MeshConnector(MeshConnector.Frame, (5, 5, 0), (0, 0, -1), (0, 0, 0));
        Assert.Equal(SnapArm.MeshArmedMessage, arm.TakeChild(connector));
        Assert.False(arm.WaitsForChild);
        Assert.Equal(connector, arm.ChildMesh);
        Assert.Null(SnapArm.Refusal(armed, body, null, placement, other));
        Assert.True(arm.Take(new CancelIntent(ByKey: true), out _));
        Assert.Null(arm.Armed);
        Assert.Null(arm.ChildMesh);
    }

    // Items 5 and 6: three taps on the rim of the child, three on the rim of the parent and a kind give one AddJoint of two rims;
    // the bottom rim of the child meets the top rim of the parent. Item 7: the turn handle reads the frame of the mesh connector.
    [Fact]
    public async Task The_Joint_Tool_Joins_Two_Meshes_At_Their_Rims()
    {
        var (session, assets) = NewSession();
        var actions = new BodyActions(session);
        var parent = await Mesh(session, assets);
        var child = await Mesh(session, assets, 40, 0, 0);
        var childPlacement = await PlacementOf(session, child);
        var parentPlacement = await PlacementOf(session, parent);
        var arm = new JointArm();
        // The taps hit the wall of each hole, so each normal of a triangle is at a right angle to the rim; the direction to the eye
        // gives the side (item 6). The eye is below the child and above the parent, with a small tilt.
        (double X, double Y, double Z) Below = (0.2, 0.1, -1), Above = (-0.1, 0.3, 1);

        Assert.Equal(JointArm.MeshFirstMessage, arm.Arm(child));
        Assert.Equal(JointArm.ChildMessage(2), arm.Tap(Hit(child, (50, 5, 0), (1, 0, 0), (40, 0, 0)), true, childPlacement, Below));
        Assert.Equal(JointArm.ChildMessage(3), arm.Tap(Hit(child, (45, 10, 0), (0, 1, 0), (40, 0, 0)), true, childPlacement, Below));
        Assert.Equal(JointArm.ParentMessage(1), arm.Tap(Hit(child, (40, 5, 0), (-1, 0, 0), (40, 0, 0)), true, childPlacement, Below));
        Assert.Equal(JointArm.ParentMessage(2), arm.Tap(Hit(parent, (10, 5, 10), (1, 0, 0), (0, 0, 10)), true, parentPlacement, Above));
        Assert.Equal(JointArm.ParentMessage(3), arm.Tap(Hit(parent, (5, 10, 10), (0, 1, 0), (0, 0, 10)), true, parentPlacement, Above));
        Assert.False(arm.Ready);
        Assert.Equal(JointArm.ChooseMessage, arm.Tap(Hit(parent, (0, 5, 10), (-1, 0, 0), (0, 0, 10)), true, parentPlacement, Above));
        Assert.True(arm.Ready);

        var joint = arm.Send() ?? throw new InvalidOperationException("No joint.");
        Assert.Null(arm.Child);
        Assert.Equal(new MeshConnector(MeshConnector.Rim, (10, 5, 0), (0, 5, 0), (5, 10, 0)), joint.ChildRim);
        Assert.Equal(new MeshConnector(MeshConnector.Rim, (10, 5, 10), (5, 10, 10), (0, 5, 10)), joint.ParentRim);
        var before = LogOf(session).Count;
        Assert.Null(actions.AddJoint(JointRecord.Pivot, joint.Child, joint.ChildRim, joint.Parent, joint.ParentRim));
        var added = Assert.IsType<AddJointCommand>(Assert.Single(LogOf(session).Skip(before)));
        Assert.Equal((MeshConnector.Rim, MeshConnector.Rim, 1.0, 0.0), (added.ParentMesh, added.ChildMesh, added.Cos, added.Sin));
        Near(new Aabb(0, 0, 10, 10, 10, 20), await BoxOf(session, child));

        var record = await session.Read((document, _) => document.Joints.Single());
        Assert.Equal((JointRecord.Pivot, parent, child), (record.Kind, record.ParentBodyId, record.ChildBodyId));
        var live = new[] { new LiveBody(parent, ImportStlCommandHandler.MeshKind, "Base", true), new LiveBody(child, ImportStlCommandHandler.MeshKind, "Leg", true) };
        Assert.Equal(record, TurnHandle.HolderOf([record], live, child));
        var axis = TurnHandle.Of(record, parentPlacement);
        Near((5, 5, 10), axis.Pivot);
        Near((0, 0, 1), axis.Normal);
        Near((1, 0, 0), axis.U);

        // A slider and a fixed joint take their numbers: a slider at the distance 0, a fixed joint with no value.
        var fourth = await Mesh(session, assets, 120, 0, 0);
        before = LogOf(session).Count;
        Assert.Null(actions.AddJoint(JointRecord.Fixed, fourth, new MeshConnector(MeshConnector.Rim, (10, 5, 10), (5, 10, 10), (0, 5, 10)), parent,
            new MeshConnector(MeshConnector.Rim, (10, 5, 0), (0, 5, 0), (5, 10, 0))));
        var fixedJoint = Assert.IsType<AddJointCommand>(Assert.Single(LogOf(session).Skip(before)));
        Assert.Equal(((double?)null, (double?)null, (double?)null), (fixedJoint.Cos, fixedJoint.Sin, fixedJoint.Distance));
        Near(new Aabb(0, 0, -10, 10, 10, 0), await BoxOf(session, fourth));

        var third = await Mesh(session, assets, 80, 0, 0);
        var rim = new MeshConnector(MeshConnector.Rim, (10, 5, 0), (0, 5, 0), (5, 10, 0));
        before = LogOf(session).Count;
        Assert.Null(actions.AddJoint(JointRecord.Slider, third, rim, child, new MeshConnector(MeshConnector.Rim, (10, 5, 10), (5, 10, 10), (0, 5, 10))));
        var slider = Assert.IsType<AddJointCommand>(Assert.Single(LogOf(session).Skip(before)));
        Assert.Equal((0.0, (double?)null), (slider.Distance, slider.Cos));
        Near(new Aabb(0, 0, 20, 10, 10, 30), await BoxOf(session, third));
    }

    // Item 5: a tap on another body, on the child as a parent, on a body that is not a mesh, on a second parent, or a tap of the
    // scene after the sixth tap ends the arm; the key Escape ends it; each end sends nothing.
    [Fact]
    public void A_Wrong_Tap_Of_The_Joint_Tool_Ends_The_Arm()
    {
        var (child, parent, other) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var placement = BodyPlacement.Identity;
        PickHit On(Guid body, double x) => Hit(body, (x, 0, 0), (0, 0, 1), (0, 0, 0));
        JointArm Armed(int childTaps, int parentTaps)
        {
            var arm = new JointArm();
            arm.Arm(child);
            for (var i = 0; i < childTaps; i++)
                arm.Tap(On(child, i), true, placement, (0, 0, 1));
            for (var i = 0; i < parentTaps; i++)
                arm.Tap(On(parent, i), true, placement, (0, 0, 1));
            return arm;
        }

        var arm = Armed(1, 0);
        Assert.Equal(JointArm.NotChildMessage, arm.Tap(On(other, 0), true, placement, (0, 0, 1)));
        Assert.Null(arm.Child);
        Assert.Equal(JointArm.NotChildMessage, Armed(0, 0).Tap(null, false, placement, (0, 0, 1)));
        Assert.Equal(JointArm.NotParentMessage, Armed(3, 0).Tap(On(child, 9), true, placement, (0, 0, 1)));
        Assert.Equal(JointArm.NotParentMessage, Armed(3, 0).Tap(On(other, 0), false, placement, (0, 0, 1)));
        Assert.Equal(JointArm.NotParentMessage, Armed(3, 0).Tap(null, false, placement, (0, 0, 1)));
        Assert.Equal(JointArm.NotParentMessage, Armed(3, 1).Tap(On(other, 0), true, placement, (0, 0, 1)));
        arm = Armed(3, 3);
        Assert.True(arm.Ready);
        Assert.Equal(JointArm.StoppedMessage, arm.Tap(On(parent, 0), true, placement, (0, 0, 1)));
        Assert.Null(arm.Send());

        arm = Armed(2, 0);
        Assert.False(arm.Take(new OrbitIntent(1, 1), out _));
        Assert.True(arm.Take(new SelectIntent(1, 2), out var tap));
        Assert.Equal(new SelectIntent(1, 2), tap);
        Assert.True(arm.Take(new CancelIntent(ByKey: true), out tap));
        Assert.Null(tap);
        Assert.Null(arm.Child);
        Assert.False(arm.Take(new SelectIntent(1, 2), out _));
        Assert.Null(Armed(3, 2).Send());
    }

    private static readonly LiveBody Base = new(Guid.Parse("86000000-0000-0000-0000-000000000011"), "Box", "Base", true);
    private static readonly LiveBody Scan = new(Guid.Parse("86000000-0000-0000-0000-000000000012"), ImportStlCommandHandler.MeshKind, "Scan", true);
    private static readonly IReadOnlyList<LiveBody> Bodies = [Base, Scan];

    private static void Step(DesktopUi ui, Vector2 display, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, display, Vector2.One, Bodies, Scan.Id, new DocumentLine("robot.3de", null), ringCentre: display / 2f, ringBody: 80f);
    }

    private static DesktopUi Selected(Vector2 display, JointShown? joint = null, Guid? choice = null)
    {
        var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        ui.ShowJoint(joint);
        ui.ShowJointChoice(choice);
        for (var i = 0; i < 3; i++)
            Step(ui, display);
        return ui;
    }

    private static void Press(DesktopUi ui, Vector2 display, string label)
    {
        var box = ui.ItemRectangle(DesktopUi.RingTextItem(label)) ?? throw new InvalidOperationException($"No {label} on the ring.");
        var at = new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f);
        Step(ui, display, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, display, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
        Step(ui, display);
    }

    private static IReadOnlyList<string> CommandNames(DesktopUi ui) => [.. ui.Commands(Bodies, Scan.Id).Select(command => command.Name)];

    // Item 1: a free mesh body has "Turn", "Snap" with no selected face and "Joint", and no "Move", on a ring with room and in the
    // command line; a portrait ring has room for "Turn" only, because a mesh body has no "Move", and the command line keeps the
    // three. A mesh body that a pivot holds has the "Turn" of its joint only.
    [Fact]
    public void A_Free_Mesh_Body_Has_Turn_Snap_And_Joint_And_No_Move()
    {
        var landscape = new Vector2(1440, 900);
        using (var ui = Selected(landscape))
        {
            Assert.Equal([DesktopUi.TurnLabel, DesktopUi.SnapLabel, DesktopUi.JointLabel], ui.RingLabels.Take(3));
            Assert.DoesNotContain(DesktopUi.MoveLabel, ui.RingLabels);
            Assert.NotNull(ui.ItemRectangle(DesktopUi.RingIconItem(DesktopUi.JointLabel)));
            var names = CommandNames(ui);
            Assert.Contains(DesktopUi.TurnLabel, names);
            Assert.Contains(DesktopUi.SnapLabel, names);
            Assert.Contains(DesktopUi.JointLabel, names);
            Assert.DoesNotContain(DesktopUi.MoveLabel, names);
        }

        using (var ui = Selected(new Vector2(390, 844)))
        {
            Assert.DoesNotContain(DesktopUi.JointLabel, ui.RingLabels);
            Assert.DoesNotContain(DesktopUi.SnapLabel, ui.RingLabels);
            Assert.Equal(DesktopUi.TurnLabel, ui.RingLabels[0]);
            var names = CommandNames(ui);
            Assert.Contains(DesktopUi.JointLabel, names);
            Assert.Contains(DesktopUi.SnapLabel, names);
        }

        using (var ui = Selected(landscape, new JointShown(Scan.Id, Guid.NewGuid(), JointRecord.Pivot, new JointValue(1, 0, 0))))
        {
            Assert.Contains(DesktopUi.TurnLabel, ui.RingLabels);
            foreach (var label in new[] { DesktopUi.SnapLabel, DesktopUi.JointLabel, DesktopUi.MoveLabel })
            {
                Assert.DoesNotContain(label, ui.RingLabels);
                Assert.DoesNotContain(label, CommandNames(ui));
            }
        }
    }

    // Item 5: "Joint" gives one JointArmAction and "Snap" one SnapBodyAction; after the sixth tap the ring of the child shows the
    // three kinds only, and a kind gives one JointKindAction, on the ring and in the command line.
    [Fact]
    public void Joint_Arms_The_Taps_And_A_Kind_Sends_The_Joint()
    {
        var display = new Vector2(1440, 900);
        using (var ui = Selected(display))
        {
            ui.TakeActions();
            Press(ui, display, DesktopUi.JointLabel);
            Assert.Equal([new JointArmAction(Scan.Id)], ui.TakeActions());
            Press(ui, display, DesktopUi.SnapLabel);
            Assert.Equal([new SnapBodyAction(Scan.Id)], ui.TakeActions());
        }

        using (var ui = Selected(display, choice: Scan.Id))
        {
            Assert.Equal([DesktopUi.FixedLabel, DesktopUi.PivotLabel, DesktopUi.SliderLabel], ui.RingLabels);
            // "Fixed" is also a kind of a constraint, so it keeps the plate of a wide label and has no icon.
            Assert.Null(ui.ItemRectangle(DesktopUi.RingIconItem(DesktopUi.FixedLabel)));
            foreach (var label in new[] { DesktopUi.PivotLabel, DesktopUi.SliderLabel })
                Assert.NotNull(ui.ItemRectangle(DesktopUi.RingIconItem(label)));
            ui.TakeActions();
            Press(ui, display, DesktopUi.PivotLabel);
            Assert.Equal([new JointKindAction(JointRecord.Pivot)], ui.TakeActions());
            ui.Commands(Bodies, Scan.Id).Single(command => command.Name == DesktopUi.SliderLabel).Run();
            Assert.Equal([new JointKindAction(JointRecord.Slider)], ui.TakeActions());
        }

        using (var ui = Selected(display, choice: Base.Id))
            Assert.DoesNotContain(DesktopUi.PivotLabel, ui.RingLabels);
    }

    // ADR-0228 item 4 (phase P11c1, TASK-0540): "Joint" on a native body. A tap on a face of one other native body and a kind send one
    // AddJoint with the option asPlaced, and the child stays where it is; a mesh parent takes three taps on its rim.
    [Fact]
    public async Task The_Joint_Tool_Joins_A_Native_Body_Where_It_Is()
    {
        var (session, assets) = NewSession();
        var actions = new BodyActions(session);
        var side = Output(await Applied(session, new CreateBoxCommand { SizeX = 18, SizeY = 300, SizeZ = 400 }), "bodyId");
        var board = Output(await Applied(session, new CreateBoxCommand { SizeX = 400, SizeY = 300, SizeZ = 18 }), "bodyId");
        await Applied(session, new PlaceBodyCommand { BodyId = board, Qw = 0.98, Qx = 0, Qy = 0, Qz = 0.2, Dx = 209, Dy = 2.5, Dz = 150 });
        var before = await PlacementOf(session, board);
        var arm = new JointArm();

        Assert.Equal(JointArm.AsPlacedMessage, arm.Arm(board, mesh: false));
        var onSide = Hit(side, (9, 10, 20), (1, 0, 0), (9, 0, 0));
        Assert.Equal(JointArm.ChooseAsPlacedMessage, arm.Tap(onSide, false, BodyPlacement.Identity, (1, 0, 0), actions.FaceAt(onSide)));
        Assert.True(arm.Ready);
        var placed = arm.SendAsPlaced() ?? throw new InvalidOperationException("No joint.");
        Assert.Null(arm.Child);
        Assert.Equal((board, side, "+x", (MeshConnector?)null), (placed.Child, placed.Parent, placed.ParentFace?.Element, placed.ParentRim));
        var count = LogOf(session).Count;
        Assert.Null(actions.AddJointAsPlaced(JointRecord.Fixed, placed.Child, placed.Parent, placed.ParentFace, placed.ParentRim));
        var added = Assert.IsType<AddJointCommand>(Assert.Single(LogOf(session).Skip(count)));
        Assert.True(added.AsPlaced);
        Assert.Equal((side, "+x", (double?)null), (added.ParentFeatureId, added.ParentElement, added.Cos));
        Assert.Equal(before, await PlacementOf(session, board));

        // A mesh parent: three taps on its rim, as for the six taps, then a kind; the child stays where it is.
        var cube = await Mesh(session, assets, 0, 0, 300);
        var top = await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 4, SizeZ = 4 });
        var pin = Output(top, "bodyId");
        await Place(session, pin, 5, 5, 320);
        var pinAt = await PlacementOf(session, pin);
        var cubeAt = await PlacementOf(session, cube);
        (double X, double Y, double Z) Above = (-0.1, 0.3, 1);
        arm.Arm(pin, mesh: false);
        Assert.Equal(JointArm.ParentMessage(2), arm.Tap(Hit(cube, (10, 5, 310), (1, 0, 0), (0, 0, 310)), true, cubeAt, Above));
        Assert.Equal(JointArm.ParentMessage(3), arm.Tap(Hit(cube, (5, 10, 310), (0, 1, 0), (0, 0, 310)), true, cubeAt, Above));
        Assert.Equal(JointArm.ChooseAsPlacedMessage, arm.Tap(Hit(cube, (0, 5, 310), (-1, 0, 0), (0, 0, 310)), true, cubeAt, Above));
        Assert.Null(arm.Send());
        arm.Arm(pin, mesh: false);
        foreach (var point in new[] { (10.0, 5.0), (5.0, 10.0), (0.0, 5.0) })
            arm.Tap(Hit(cube, (point.Item1, point.Item2, 310), (1, 0, 0), (0, 0, 310)), true, cubeAt, Above);
        var rim = arm.SendAsPlaced() ?? throw new InvalidOperationException("No joint.");
        Assert.Equal((pin, cube, (Engine.Contracts.Sketch.DatumReference?)null), (rim.Child, rim.Parent, rim.ParentFace));
        Assert.Equal(new MeshConnector(MeshConnector.Rim, (10, 5, 10), (5, 10, 10), (0, 5, 10)), rim.ParentRim);
        Assert.Null(actions.AddJointAsPlaced(JointRecord.Pivot, rim.Child, rim.Parent, rim.ParentFace, rim.ParentRim));
        Assert.Equal(pinAt, await PlacementOf(session, pin));
        Assert.Equal(2, await session.Read((document, _) => document.Joints.Count));
    }

    // ADR-0228 item 4: a native child takes no tap on itself and no tap of the empty scene; a tap on a part of another native body
    // that names no face ends the arm; a mesh parent takes its three taps on one body. A first tap of a mesh child on one other
    // body makes a joint as placed, and Send gives nothing for it, as SendAsPlaced gives nothing for the six taps.
    [Fact]
    public void A_Wrong_Tap_Of_A_Joint_As_Placed_Ends_The_Arm()
    {
        var (child, parent, other) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var placement = BodyPlacement.Identity;
        var face = new Engine.Contracts.Sketch.DatumReference(parent, "+x", null);
        PickHit On(Guid body, double x) => Hit(body, (x, 0, 0), (0, 0, 1), (0, 0, 0));
        JointArm Native()
        {
            var arm = new JointArm();
            arm.Arm(child, mesh: false);
            return arm;
        }

        Assert.Equal(JointArm.NotFaceMessage, Native().Tap(On(child, 0), false, placement, (0, 0, 1), face));
        Assert.Equal(JointArm.NotFaceMessage, Native().Tap(null, false, placement, (0, 0, 1)));
        var arm = Native();
        Assert.Equal(JointArm.NotFaceMessage, arm.Tap(On(parent, 0), false, placement, (0, 0, 1)));
        Assert.Null(arm.Child);
        arm = Native();
        arm.Tap(On(parent, 0), true, placement, (0, 0, 1));
        Assert.Equal(JointArm.NotParentMessage, arm.Tap(On(other, 0), true, placement, (0, 0, 1)));
        Assert.Null(arm.Child);

        arm = new JointArm();
        Assert.Equal(JointArm.MeshFirstMessage, arm.Arm(child));
        Assert.Equal(JointArm.ChooseAsPlacedMessage, arm.Tap(On(parent, 0), false, placement, (0, 0, 1), face));
        Assert.True(arm.AsPlaced);
        Assert.Null(arm.Send());
        arm.Arm(child);
        for (var i = 0; i < 3; i++)
            arm.Tap(On(child, i), true, placement, (0, 0, 1));
        for (var i = 0; i < 3; i++)
            arm.Tap(On(parent, i), true, placement, (0, 0, 1));
        Assert.True(arm.Ready);
        Assert.Null(arm.SendAsPlaced());
    }

    // ADR-0228 item 4: a native body that no joint holds has "Joint" on the ring and in the command line, and each gives one
    // JointArmAction; a body that a joint holds has no "Joint".
    [Fact]
    public void A_Free_Native_Body_Has_Joint()
    {
        var display = new Vector2(1440, 900);
        using (var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre))
        {
            for (var i = 0; i < 3; i++)
                ui.Frame(1f / 60f, display, Vector2.One, Bodies, Base.Id, new DocumentLine("robot.3de", null), ringCentre: display / 2f, ringBody: 80f);
            Assert.Contains(DesktopUi.JointLabel, ui.RingLabels);
            ui.TakeActions();
            ui.Commands(Bodies, Base.Id).Single(command => command.Name == DesktopUi.JointLabel).Run();
            Assert.Equal([new JointArmAction(Base.Id)], ui.TakeActions());
        }

        using (var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre))
        {
            ui.ShowJoint(new JointShown(Base.Id, Guid.NewGuid(), JointRecord.Fixed, JointValue.None));
            for (var i = 0; i < 3; i++)
                ui.Frame(1f / 60f, display, Vector2.One, Bodies, Base.Id, new DocumentLine("robot.3de", null), ringCentre: display / 2f, ringBody: 80f);
            Assert.DoesNotContain(DesktopUi.JointLabel, ui.RingLabels);
            Assert.DoesNotContain(DesktopUi.JointLabel, ui.Commands(Bodies, Base.Id).Select(command => command.Name));
        }
    }
}
