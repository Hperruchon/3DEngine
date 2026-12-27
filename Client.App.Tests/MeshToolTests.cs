using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Client.Core.Input;
using Client.Core.Picking;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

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

    private static readonly LiveBody Base = new(Guid.Parse("86000000-0000-0000-0000-000000000011"), "Box", "Base", true);
    private static readonly LiveBody Scan = new(Guid.Parse("86000000-0000-0000-0000-000000000012"), ImportStlCommandHandler.MeshKind, "Scan", true);
    private static readonly IReadOnlyList<LiveBody> Bodies = [Base, Scan];
}
