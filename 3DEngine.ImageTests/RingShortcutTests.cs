using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Picking;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0233 (phase R38c, TASK-0545): the two shortcuts of a joint on the ring of a body. "Fix here" makes a fixed joint as placed
// with one tap on a face of the other body; "Face on face" makes a planar joint with a tap on a face of the body and a tap on a
// face of the other body. ADR-0233 names this file in its enforced-by field.
//
// The scene: a side of 18 x 300 x 400 at the origin, whose face "+x" is the plane x = 9, and a board of 400 x 300 x 18 turned by a
// quarter turn about y, so that its face "-z" looks along -x, at (300, 2, 150).
[Collection(DearImGui.Collection)]
public sealed class RingShortcutTests
{
    private static readonly double Half = Math.Sqrt(0.5);

    private static readonly LiveBody Base = new(Guid.Parse("87000000-0000-0000-0000-000000000011"), "Box", "Base", true);
    private static readonly LiveBody Scan = new(Guid.Parse("87000000-0000-0000-0000-000000000012"), ImportStlCommandHandler.MeshKind, "Scan", true);
    private static readonly IReadOnlyList<LiveBody> Bodies = [Base, Scan];

    // A cube of 10 mm from the origin, as the cube of MeshToolTests.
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

    private static Task<BodyPlacement> PlacementOf(DocumentSession session, Guid body)
        => session.Read((document, _) => Placements.Of(document.Bodies.Single(record => record.Handle.Id == body)));

    private static Task<IReadOnlyList<JointRecord>> Joints(DocumentSession session)
        => session.Read<IReadOnlyList<JointRecord>>((document, _) => [.. document.Joints]);

    private static PickHit Hit(Guid body, (double X, double Y, double Z) point, (double X, double Y, double Z) normal, (double X, double Y, double Z) corner)
        => new(body, 1) { Point = point, Normal = normal, Corner = corner };

    private static async Task<(DocumentSession Session, AssetBytes Assets, BodyActions Actions, Guid Side, Guid Board)> Scene()
    {
        var (session, assets) = NewSession();
        var side = Output(await Applied(session, new CreateBoxCommand { SizeX = 18, SizeY = 300, SizeZ = 400 }), "bodyId");
        var board = Output(await Applied(session, new CreateBoxCommand { SizeX = 400, SizeY = 300, SizeZ = 18 }), "bodyId");
        await Applied(session, new PlaceBodyCommand { BodyId = board, Qw = Half, Qx = 0, Qy = Half, Qz = 0, Dx = 300, Dy = 2, Dz = 150 });
        return (session, assets, new BodyActions(session), side, board);
    }

    // A tap on the face "+x" of the side, and a tap on the face "-z" of the board.
    private static PickHit OnSide(Guid side) => Hit(side, (9, 10, 20), (1, 0, 0), (9, 0, 0));

    private static PickHit OnBoard(Guid board) => Hit(board, (291, 2, 150), (-1, 0, 0), (291, 0, 0));

    // Item 1: the ring and the command line of a body that no joint holds have "Fix here" and "Face on face" after "Joint", and
    // each gives its action; a body that a joint holds has neither.
    [Fact]
    public void A_Free_Body_Has_The_Two_Shortcuts_After_Joint()
    {
        var display = new Vector2(1440, 900);
        foreach (var body in Bodies)
        {
            using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
            for (var i = 0; i < 3; i++)
                ui.Frame(1f / 60f, display, Vector2.One, Bodies, body.Id, new DocumentLine("shelf.3de", null), ringCentre: display / 2f, ringBody: 80f);
            var labels = ui.RingLabels.ToList();
            var joint = labels.IndexOf(DesktopUi.JointLabel);
            Assert.True(joint >= 0, $"No Joint on the ring of {body.Name}: {string.Join(", ", labels)}.");
            Assert.Equal([DesktopUi.FixHereLabel, DesktopUi.FaceOnFaceLabel], labels.Skip(joint + 1).Take(2));
            ui.TakeActions();
            ui.Commands(Bodies, body.Id).Single(command => command.Name == DesktopUi.FixHereLabel).Run();
            Assert.Equal([new FixHereAction(body.Id)], ui.TakeActions());
            ui.Commands(Bodies, body.Id).Single(command => command.Name == DesktopUi.FaceOnFaceLabel).Run();
            Assert.Equal([new FaceOnFaceAction(body.Id)], ui.TakeActions());
        }

        using (var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre))
        {
            ui.ShowJoint(new JointShown(Base.Id, Guid.NewGuid(), JointRecord.Fixed, JointValue.None));
            for (var i = 0; i < 3; i++)
                ui.Frame(1f / 60f, display, Vector2.One, Bodies, Base.Id, new DocumentLine("shelf.3de", null), ringCentre: display / 2f, ringBody: 80f);
            Assert.DoesNotContain(DesktopUi.FixHereLabel, ui.RingLabels);
            Assert.DoesNotContain(DesktopUi.FaceOnFaceLabel, ui.RingLabels);
            Assert.DoesNotContain(DesktopUi.FaceOnFaceLabel, ui.Commands(Bodies, Base.Id).Select(command => command.Name));
        }
    }

    // Item 1: a ring with no room for each tool loses "Face on face" first, then "Fix here", then "Joint"; the command line keeps
    // them.
    [Theory]
    [InlineData(390, 844)]
    [InlineData(640, 360)]
    [InlineData(1280, 720)]
    public void A_Small_Ring_Loses_Face_On_Face_First(int width, int height)
    {
        var display = new Vector2(width, height);
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        for (var i = 0; i < 3; i++)
            ui.Frame(1f / 60f, display, Vector2.One, Bodies, Base.Id, new DocumentLine("shelf.3de", null), ringCentre: display / 2f, ringBody: 60f);
        var labels = ui.RingLabels;
        var order = new[] { DesktopUi.FaceOnFaceLabel, DesktopUi.FixHereLabel, DesktopUi.JointLabel };
        for (var i = 0; i + 1 < order.Length; i++)
            Assert.True(!labels.Contains(order[i + 1]) ? !labels.Contains(order[i]) : true, $"{order[i]} stays while {order[i + 1]} leaves at {display}: {string.Join(", ", labels)}.");
        Assert.Contains(DesktopUi.FaceOnFaceLabel, ui.Commands(Bodies, Base.Id).Select(command => command.Name));
    }

    // Item 1: on the phone of the owner in portrait the ring has no room for "Face on face", so the order is not only proved on rings
    // that keep each tool.
    [Fact]
    public void A_Phone_Ring_Has_No_Face_On_Face()
    {
        var display = new Vector2(390, 844);
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        for (var i = 0; i < 3; i++)
            ui.Frame(1f / 60f, display, Vector2.One, Bodies, Base.Id, new DocumentLine("shelf.3de", null), ringCentre: display / 2f, ringBody: 60f);
        Assert.DoesNotContain(DesktopUi.FaceOnFaceLabel, ui.RingLabels);
    }

    // Item 2: "Fix here" and one tap on a face of the other body give one fixed joint as placed, with no choice of the kind; the
    // board stays where it is. A mesh parent takes three taps on its rim.
    [Fact]
    public async Task Fix_Here_Makes_A_Fixed_Joint_As_Placed_With_One_Tap()
    {
        var (session, assets, actions, side, board) = await Scene();
        var before = await PlacementOf(session, board);
        var arm = new JointArm();
        Assert.Equal(JointArm.FixHereMessage, arm.ArmFixHere(board));
        Assert.Equal(JointRecord.Fixed, arm.Kind);
        arm.Tap(OnSide(side), false, BodyPlacement.Identity, (1, 0, 0), actions.FaceAt(OnSide(side)));
        Assert.True(arm.Ready);
        var placed = arm.SendAsPlaced() ?? throw new InvalidOperationException("No joint.");
        Assert.Null(arm.Kind);
        Assert.Null(actions.AddJointAsPlaced(JointRecord.Fixed, placed.Child, placed.Parent, placed.ParentFace, placed.ParentRim));
        var joint = Assert.Single(await Joints(session));
        Assert.Equal((JointRecord.Fixed, true, side, board), (joint.Kind, joint.AsPlaced, joint.ParentBodyId, joint.ChildBodyId));
        Assert.Equal(before, await PlacementOf(session, board));

        // A mesh parent: three taps on its rim.
        var cube = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(Cube)), BodyName = "cube.stl" }), "bodyId");
        await Applied(session, new PlaceBodyCommand { BodyId = cube, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 600 });
        var pin = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 4, SizeZ = 4 }), "bodyId");
        await Applied(session, new PlaceBodyCommand { BodyId = pin, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 5, Dy = 5, Dz = 620 });
        var cubeAt = await PlacementOf(session, cube);
        arm.ArmFixHere(pin);
        foreach (var point in new[] { (10.0, 5.0), (5.0, 10.0), (0.0, 5.0) })
        {
            Assert.False(arm.Ready);
            arm.Tap(Hit(cube, (point.Item1, point.Item2, 610), (1, 0, 0), (0, 0, 610)), true, cubeAt, (-0.1, 0.3, 1));
        }

        Assert.True(arm.Ready);
        Assert.Equal(JointRecord.Fixed, arm.Kind);
    }

    // Item 2: the first tap of "Fix here" must be on one other body; a tap on the body itself ends the arm.
    [Fact]
    public async Task Fix_Here_Refuses_A_Tap_On_The_Body_Itself()
    {
        var (_, _, actions, _, board) = await Scene();
        var arm = new JointArm();
        arm.ArmFixHere(board);
        Assert.Equal(JointArm.NotFaceMessage, arm.Tap(OnBoard(board), false, BodyPlacement.Identity, (1, 0, 0), null));
        Assert.Null(arm.Child);
        Assert.Null(arm.Kind);
        Assert.Equal(JointArm.AsPlacedMessage, arm.Arm(board, mesh: false));
        Assert.Null(arm.Kind);
    }

    // Item 3: "Face on face", a tap on the face "-z" of the board and a tap on the face "+x" of the side give one planar joint;
    // the board moves onto the face and keeps its place along it.
    [Fact]
    public async Task Face_On_Face_Puts_The_Board_On_The_Side()
    {
        var (session, _, actions, side, board) = await Scene();
        var arm = new FaceOnFaceArm();
        Assert.Equal(FaceOnFaceArm.ArmedMessage, arm.Arm(board));
        Assert.Equal(FaceOnFaceArm.ParentMessage, arm.Tap(OnBoard(board), false, BodyPlacement.Identity, actions.FaceAt(OnBoard(board))));
        Assert.False(arm.Ready);
        arm.Tap(OnSide(side), false, BodyPlacement.Identity, actions.FaceAt(OnSide(side)));
        Assert.True(arm.Ready);
        var faces = arm.Send() ?? throw new InvalidOperationException("No joint.");
        Assert.Null(arm.Child);
        Assert.Equal(("-z", "+x"), (faces.ChildFace?.Element, faces.ParentFace?.Element));
        Assert.Null(actions.AddFaceOnFace(faces.Child, faces.ChildFace, faces.ChildMesh, faces.Parent, faces.ParentFace, faces.ParentMesh));

        var joint = Assert.Single(await Joints(session));
        Assert.Equal((JointRecord.Planar, false, side, board), (joint.Kind, joint.AsPlaced, joint.ParentBodyId, joint.ChildBodyId));
        var at = await PlacementOf(session, board);
        Assert.Equal(18, at.Dx, 9);
        Assert.Equal(2, at.Dy, 9);
        Assert.Equal(150, at.Dz, 9);
    }

    // Item 3: a side of a mesh body is the connector of its tap, as "Snap" takes it.
    [Fact]
    public async Task Face_On_Face_Takes_A_Side_Of_A_Mesh()
    {
        var (session, assets, actions, side, _) = await Scene();
        var cube = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(Cube)), BodyName = "cube.stl" }), "bodyId");
        await Applied(session, new PlaceBodyCommand { BodyId = cube, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 100, Dy = 0, Dz = 0 });
        var cubeAt = await PlacementOf(session, cube);
        var arm = new FaceOnFaceArm();
        arm.Arm(cube);
        arm.Tap(Hit(cube, (100, 5, 5), (-1, 0, 0), (100, 0, 0)), true, cubeAt, null);
        Assert.Equal(new MeshConnector(MeshConnector.Frame, (0, 5, 5), (-1, 0, 0), (0, 0, 0)), arm.ChildFace?.Mesh);
        arm.Tap(OnSide(side), false, BodyPlacement.Identity, actions.FaceAt(OnSide(side)));
        var faces = arm.Send() ?? throw new InvalidOperationException("No joint.");
        Assert.Null(actions.AddFaceOnFace(faces.Child, faces.ChildFace, faces.ChildMesh, faces.Parent, faces.ParentFace, faces.ParentMesh));
        Assert.Equal(9, (await PlacementOf(session, cube)).Dx, 9);
    }

    // Item 3: a first tap on another body, a second tap on the body itself, a part with no face name and the key Escape each end
    // the arm, and send nothing.
    [Fact]
    public async Task A_Wrong_Tap_Of_Face_On_Face_Ends_The_Arm()
    {
        var (_, _, actions, side, board) = await Scene();
        var arm = new FaceOnFaceArm();

        arm.Arm(board);
        Assert.Equal(FaceOnFaceArm.NotChildMessage, arm.Tap(OnSide(side), false, BodyPlacement.Identity, actions.FaceAt(OnSide(side))));
        Assert.Null(arm.Child);

        arm.Arm(board);
        arm.Tap(OnBoard(board), false, BodyPlacement.Identity, actions.FaceAt(OnBoard(board)));
        Assert.Equal(FaceOnFaceArm.NotParentMessage, arm.Tap(OnBoard(board), false, BodyPlacement.Identity, actions.FaceAt(OnBoard(board))));
        Assert.Null(arm.Send());

        arm.Arm(board);
        Assert.Equal(FaceOnFaceArm.UnnamedFaceMessage, arm.Tap(OnBoard(board), false, BodyPlacement.Identity, null));
        Assert.Null(arm.Child);

        arm.Arm(board);
        arm.Tap(OnBoard(board), false, BodyPlacement.Identity, actions.FaceAt(OnBoard(board)));
        Assert.Equal(FaceOnFaceArm.UnnamedFaceMessage, arm.Tap(OnSide(side), false, BodyPlacement.Identity, null));
        Assert.Null(arm.Child);

        arm.Arm(board);
        Assert.True(arm.Take(new CancelIntent { ByKey = true }, out var tap));
        Assert.Null(tap);
        Assert.Null(arm.Child);
        Assert.False(arm.Take(new CancelIntent { ByKey = true }, out _));
    }
}
