using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Client.Core.Input;
using Client.Core.Picking;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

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
        return (new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend(), assets: assets)), assets);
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
}
