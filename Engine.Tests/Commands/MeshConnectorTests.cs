using System.Buffers.Binary;
using System.Text;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Joints;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;

namespace Engine.Tests.Commands;

// ADR-0209 (phase K26, TASK-0515): the connector of a mesh body. ADR-0209 names this file in enforced-by. Each test holds one
// rule of the ADR: the frame of each mode, the refusals, the place of the child, the zero of the angle, the flip by the order of
// the points, the frame at each placement, PlaceByConnectors, Undo and an open. The mesh is the cube of an STL file from
// (0, 0, 0) to (10, 10, 10). Its rim "top" is a circle of radius 5 about (5, 5, 10), with the normal +z and U = +x; its rim
// "bottom" is the same circle at z = 0, with the normal -z and U = +x.
public sealed class MeshConnectorTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-mesh-joint-" + Guid.NewGuid().ToString("N"));

    public MeshConnectorTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private const double Close = 1e-9;

    private static readonly double[] Top = [10, 5, 10, 5, 10, 10, 0, 5, 10];
    private static readonly double[] Bottom = [10, 5, 0, 5, 0, 0, 0, 5, 0];
    private static readonly double[] BottomReversed = [10, 5, 0, 5, 10, 0, 0, 5, 0];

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

    private static async Task<string> Refused(DocumentSession session, Command command)
        => (await RefusedWith(session, command)).Code;

    private static async Task<ErrorDetail> RefusedWith(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.Equal(CommandStatus.Rejected, result.Status);
        return result.Error!;
    }

    // The bits of the twelve numbers of a frame, so that -0 and +0 differ.
    private static long[] Bits(DatumFrame frame)
        => [.. new[] { frame.Origin.X, frame.Origin.Y, frame.Origin.Z, frame.U.X, frame.U.Y, frame.U.Z, frame.V.X, frame.V.Y, frame.V.Z, frame.Normal.X, frame.Normal.Y, frame.Normal.Z }
            .Select(BitConverter.DoubleToInt64Bits)];

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Mesh(DocumentSession session, AssetBytes assets)
        => Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(Cube())), BodyName = "cube.stl" }), "bodyId");

    // A joint between two mesh bodies, with the nine numbers of each side.
    private static AddJointCommand Joint(string kind, Guid parent, string parentMode, double[] p, Guid child, string childMode, double[] c) => new()
    {
        Kind = kind,
        ParentBodyId = parent,
        ParentMesh = parentMode,
        ParentX1 = p[0], ParentY1 = p[1], ParentZ1 = p[2], ParentX2 = p[3], ParentY2 = p[4], ParentZ2 = p[5], ParentX3 = p[6], ParentY3 = p[7], ParentZ3 = p[8],
        ChildBodyId = child,
        ChildMesh = childMode,
        ChildX1 = c[0], ChildY1 = c[1], ChildZ1 = c[2], ChildX2 = c[3], ChildY2 = c[4], ChildZ2 = c[5], ChildX3 = c[6], ChildY3 = c[7], ChildZ3 = c[8],
    };

    private static Task<BodyPlacement> Placement(DocumentSession session, Guid body)
        => session.Read((document, _) => Placements.Of(document.Bodies.Single(record => record.Handle.Id == body)));

    private static async Task<IReadOnlyList<JointRecord>> Joints(DocumentSession session)
    {
        var result = await session.Query<JointsInfo>(new GetJointsQuery());
        Assert.True(result.Error is null, result.Error?.Message);
        return result.Result!.Joints;
    }

    private static Task<IReadOnlyList<BodyRecord>> Bodies(DocumentSession session)
        => session.Read<IReadOnlyList<BodyRecord>>((document, _) => document.Bodies.OrderBy(body => body.Handle.Id).ToList());

    // The point of the body in the Document, with the placement of the body.
    private static async Task<(double X, double Y, double Z)> At(DocumentSession session, Guid body, double x, double y, double z)
        => Placements.Apply(await Placement(session, body), x, y, z);

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual, double close = Close)
        => Assert.True(
            Math.Abs(actual.X - expected.X) < close && Math.Abs(actual.Y - expected.Y) < close && Math.Abs(actual.Z - expected.Z) < close,
            $"Expected {expected}, got {actual}.");

    private static (double X, double Y, double Z) Of(DatumPoint point) => (point.X, point.Y, point.Z);

    private static (double X, double Y, double Z) Of(DatumAxis axis) => (axis.X, axis.Y, axis.Z);

    // Item 3, the mode "rim": three points on a circle give its centre, the normal by the right-hand rule on their order, and U
    // from the centre to the first point. The unit circle gives exact bits; a circle of radius 4 in a general plane gives them
    // within the rounding of the steps.
    [Fact]
    public void The_Rim_Gives_The_Centre_The_Normal_And_U_Of_The_Circle()
    {
        var unit = JointTree.RimFrame((1, 0, 0), (0, 1, 0), (-1, 0, 0))!;
        Assert.Equal(new DatumFrame(new DatumPoint(0, 0, 0), new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1)), unit);

        var (c, n, e1, e2) = ((3.0, -2.0, 5.0), (1 / 3.0, 2 / 3.0, 2 / 3.0), (2 / 3.0, -2 / 3.0, 1 / 3.0), (2 / 3.0, 1 / 3.0, -2 / 3.0));
        (double, double, double) On(double a, double b)
            => (c.Item1 + (4 * ((a * e1.Item1) + (b * e2.Item1))), c.Item2 + (4 * ((a * e1.Item2) + (b * e2.Item2))), c.Item3 + (4 * ((a * e1.Item3) + (b * e2.Item3))));
        var general = JointTree.RimFrame(On(1, 0), On(0, 1), On(-1, 0))!;
        Near(c, Of(general.Origin), 1e-12);
        Near(n, Of(general.Normal), 1e-12);
        Near(e1, Of(general.U), 1e-12);
        Near(e2, Of(general.V), 1e-12);

        var reversed = JointTree.RimFrame(On(1, 0), On(-1, 0), On(0, 1))!;
        Near((-n.Item1, -n.Item2, -n.Item3), Of(reversed.Normal), 1e-12);
        Near(e1, Of(reversed.U), 1e-12);
    }

    // Item 3, the mode "frame": the origin, the normal divided by its length, and U from the point for U less its part along the
    // normal; V = normal × U. A very large or a very small normal gives the same unit normal, because each direction is first
    // divided by its largest part.
    [Fact]
    public void The_Frame_Mode_Gives_The_Origin_The_Normal_And_U()
    {
        var expected = new DatumFrame(new DatumPoint(1, 2, 3), new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1));
        Assert.Equal(expected, JointTree.MeshFrame((1, 2, 3), (0, 0, 2), (4, 2, 10)));
        Assert.Equal(Bits(expected), Bits(JointTree.MeshFrame((1, 2, 3), (0, 0, 1e300), (4, 2, 10))!));
        Assert.Equal(Bits(expected), Bits(JointTree.MeshFrame((1, 2, 3), (0, 0, 1e-160), (4, 2, 10))!));

        Assert.Null(JointTree.MeshFrame((1, 2, 3), (0, 0, 0), (4, 2, 10)));
        Assert.Null(JointTree.MeshFrame((1, 2, 3), (0, 0, 1), (1, 2, 10)));
        Assert.Null(JointTree.MeshFrame((1, 2, 3), (0, 0, double.NaN), (4, 2, 10)));
        Assert.Null(JointTree.RimFrame((0, 0, 0), (1, 1, 1), (2, 2, 2)));
        Assert.Null(JointTree.RimFrame((1, 0, 0), (1, 0, 0), (-1, 0, 0)));
        Assert.Null(JointTree.RimFrame((0, 0, 0), (1e300, 0, 0), (0, 1e300, 0)));
    }

    // Item 3: decimal numbers on one line leave a rounding remainder, so the exact cross product is not zero. A sine of at most
    // 1e-6 counts as one line, and no frame comes from the remainder.
    [Fact]
    public void Decimal_Points_On_One_Line_Give_No_Frame()
    {
        Assert.Null(JointTree.RimFrame((1.1, 2.2, 3.3), (2.2, 4.4, 6.6), (3.3, 6.6, 9.9)));
        Assert.Null(JointTree.MeshFrame((0, 0, 0), (1, 2, 3), (0.1, 0.2, 0.3)));
        Assert.Null(JointTree.RimFrame((0, 0, 0), (1, 0, 0), (2, 1e-7, 0)));
        Assert.NotNull(JointTree.RimFrame((0, 0, 0), (1, 0, 0), (2, 1e-5, 0)));
    }

    // Items 2 and 3: a mesh frame names no face and no datum, its mode is "frame" or "rim", it takes nine finite numbers, and the
    // numbers give a frame. Each refusal is E-JOINT-CONNECTOR-INVALID and adds no joint. ADR-0228 item 3 (TASK-0540): a mesh frame
    // takes a native body too; until TASK-0540 a box was refused with "is not a mesh body".
    [Fact]
    public async Task A_Mesh_Connector_That_Gives_No_Frame_Is_Refused()
    {
        var (session, assets) = NewSession();
        var (parent, child) = (await Mesh(session, assets), await Mesh(session, assets));
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 4, SizeZ = 4 }), "bodyId");
        var good = Joint(JointRecord.Fixed, parent, "rim", Top, child, "rim", Bottom);

        (AddJointCommand Command, string Says)[] bad =
        [
            (good with { ChildX1 = null }, "nine finite numbers"),
            (good with { ChildX1 = double.NaN }, "nine finite numbers"),
            (good with { ChildY2 = double.PositiveInfinity }, "nine finite numbers"),
            (good with { ChildMesh = "circle" }, "is not a mode of a mesh frame"),
            (good with { ChildMesh = null }, "is not a mode of a mesh frame"),
            (good with { ParentMesh = "rim", ParentX3 = 0, ParentY3 = 15, ParentZ3 = 10 }, "give no circle"),
            (good with { ChildMesh = "frame", ChildX2 = 0, ChildY2 = 0, ChildZ2 = 0 }, "give no frame"),
            (good with { ChildMesh = "frame", ChildX1 = 0, ChildY1 = 0, ChildZ1 = 0, ChildX2 = 0, ChildY2 = 0, ChildZ2 = 1, ChildX3 = 0, ChildY3 = 0, ChildZ3 = 4 }, "give no frame"),
            (good with { ChildDatumId = Guid.NewGuid() }, "names a face or a datum and a mesh frame"),
            (good with { ChildFeatureId = child, ChildElement = "+z" }, "names a face or a datum and a mesh frame"),
            (good with { ChildMesh = null, ChildX1 = null, ChildY1 = null, ChildZ1 = null, ChildX2 = null, ChildY2 = null, ChildZ2 = null, ChildX3 = null, ChildY3 = null, ChildZ3 = null },
                "is a mesh body: its connector is a mode and nine numbers"),
        ];
        foreach (var (command, says) in bad)
        {
            var error = await RefusedWith(session, command);
            Assert.Equal(DiagnosticCodes.JointConnectorInvalid, error.Code);
            Assert.Contains(says, error.Message, StringComparison.Ordinal);
        }

        Assert.Empty(await Joints(session));
        await Applied(session, good);
        await Applied(session, good with { ParentBodyId = child, ChildBodyId = box });
    }

    // Items 3 and 4 (the answers Q3 A and Q4 A): a fixed joint puts the centre of the child rim on the centre of the parent rim,
    // with the two normals opposite and the two directions U the same, as two faces that meet. The bottom of the child cube
    // goes on the top of the parent cube with no turn.
    [Fact]
    public async Task A_Rim_Joint_Puts_The_Child_Rim_On_The_Parent_Rim_With_Opposite_Normals()
    {
        var (session, assets) = NewSession();
        var (parent, child) = (await Mesh(session, assets), await Mesh(session, assets));
        await Applied(session, Joint(JointRecord.Fixed, parent, "rim", Top, child, "rim", Bottom));

        var placed = await Placement(session, child);
        Near((0, 0, 10), (placed.Dx, placed.Dy, placed.Dz));
        Near((5, 5, 10), await At(session, child, 5, 5, 0));
        Near((10, 10, 20), await At(session, child, 10, 10, 10));
    }

    // Item 4 (the answer Q4 A): the order of the points gives the direction of the normal, so a child rim in the other order turns
    // the child a half turn about U, as a pin through two parts that goes in the same direction as the hole of the parent.
    [Fact]
    public async Task The_Other_Order_Of_The_Child_Rim_Turns_The_Child_A_Half_Turn_About_U()
    {
        var (session, assets) = NewSession();
        var (parent, child) = (await Mesh(session, assets), await Mesh(session, assets));
        await Applied(session, Joint(JointRecord.Fixed, parent, "rim", Top, child, "rim", BottomReversed));

        Near((5, 5, 10), await At(session, child, 5, 5, 0));
        Near((5, 5, 0), await At(session, child, 5, 5, 10));
        Near((10, 0, 0), await At(session, child, 10, 10, 10));
    }

    // Item 4 (the answer Q3 A): the zero of the angle of a pivot is U, from the centre of the rim to its first point. A turn of
    // (0, 1) about the parent normal +z takes the first point of the child rim from +x to +y of the parent rim.
    [Fact]
    public async Task A_Pivot_On_A_Mesh_Turns_From_The_First_Point_Of_The_Rim()
    {
        var (session, assets) = NewSession();
        var (parent, child) = (await Mesh(session, assets), await Mesh(session, assets));
        var joint = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "rim", Top, child, "rim", Bottom) with { Cos = 1, Sin = 0 }), "jointId");
        Near((10, 5, 10), await At(session, child, 10, 5, 0));

        await Applied(session, new SetJointValueCommand { JointId = joint, Cos = 0, Sin = 1 });
        Near((5, 10, 10), await At(session, child, 10, 5, 0));
        Near((5, 5, 10), await At(session, child, 5, 5, 0));
    }

    // Item 1: the numbers are in the frame of the body, which is the frame of the STL file, so the record holds the same frame,
    // bit for bit, at each placement of the body, and the child follows a later PlaceBody of the parent.
    [Fact]
    public async Task The_Frame_Of_A_Mesh_Connector_Is_The_Same_At_Each_Placement_Of_The_Body()
    {
        var place = new PlaceBodyCommand { BodyId = Guid.Empty, Qw = 0.9, Qx = 0.3, Qy = -0.2, Qz = 0.25, Dx = 12.5, Dy = -3.25, Dz = 7.1 };
        async Task<(JointRecord Joint, DocumentSession Session, Guid Parent, Guid Child)> Scene(bool placed)
        {
            var (session, assets) = NewSession();
            var (parent, child) = (await Mesh(session, assets), await Mesh(session, assets));
            if (placed)
                await Applied(session, place with { BodyId = parent });
            await Applied(session, Joint(JointRecord.Fixed, parent, "frame", [5, 5, 10, 0, 0, 3, 9, 5, 10], child, "rim", Bottom));
            return (Assert.Single(await Joints(session)), session, parent, child);
        }

        var (still, _, _, _) = await Scene(false);
        var (moved, session, parent, child) = await Scene(true);
        Assert.Equal(still.Parent, moved.Parent);
        Assert.Equal(still.Child, moved.Child);
        Assert.Equal(Bits(still.Parent.Frame), Bits(moved.Parent.Frame));
        Assert.Equal(Bits(still.Child.Frame), Bits(moved.Child.Frame));
        Assert.Null(moved.Parent.Face);
        Assert.Null(moved.Parent.DatumId);
        Near(await At(session, parent, 5, 5, 10), await At(session, child, 5, 5, 0));

        await Applied(session, place with { BodyId = parent, Qw = 0.5, Qx = -0.5, Qy = 0.5, Qz = 0.5, Dx = -4, Dy = 2, Dz = 0.5 });
        Near(await At(session, parent, 5, 5, 10), await At(session, child, 5, 5, 0));
        Near(await At(session, parent, 10, 5, 10), await At(session, child, 10, 5, 0));
    }

    // ADR-0194 item 4 with item 2: PlaceByConnectors places a mesh child on the face of a box one time and records no joint. The
    // face "+x" of a box of 40 x 30 x 10 with its centre at the origin has its centre at (20, 0, 0) and its normal +x.
    [Fact]
    public async Task PlaceByConnectors_Places_A_Mesh_Child_On_The_Face_Of_A_Box()
    {
        var (session, assets) = NewSession();
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }), "bodyId");
        var mesh = await Mesh(session, assets);
        await Applied(session, new PlaceByConnectorsCommand
        {
            ParentBodyId = box, ParentFeatureId = box, ParentElement = "+x",
            ChildBodyId = mesh, ChildMesh = "frame", ChildX1 = 5, ChildY1 = 5, ChildZ1 = 0, ChildX2 = 0, ChildY2 = 0, ChildZ2 = -1, ChildX3 = 10, ChildY3 = 5, ChildZ3 = 0,
        });

        Assert.Empty(await Joints(session));
        Near((20, 0, 0), await At(session, mesh, 5, 5, 0));
        Near((30, 0, 0), await At(session, mesh, 5, 5, 10));
    }

    // ADR-0194 item 4 with item 2: PlaceByConnectors takes a mesh frame for the parent too. A box of 4 x 4 x 4 with its centre at
    // the origin has its face "-z" at (0, 0, -2) with the normal -z, so its centre goes to 2 above the centre of the rim "top".
    // A mesh frame on a body that is not a mesh body is refused, and the child keeps its place.
    [Fact]
    public async Task PlaceByConnectors_Takes_A_Mesh_Parent_And_Refuses_A_Mesh_Frame_On_A_Box()
    {
        var (session, assets) = NewSession();
        var mesh = await Mesh(session, assets);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 4, SizeZ = 4 }), "bodyId");
        var onMesh = new PlaceByConnectorsCommand
        {
            ParentBodyId = mesh, ParentMesh = "rim",
            ParentX1 = Top[0], ParentY1 = Top[1], ParentZ1 = Top[2], ParentX2 = Top[3], ParentY2 = Top[4], ParentZ2 = Top[5], ParentX3 = Top[6], ParentY3 = Top[7], ParentZ3 = Top[8],
            ChildBodyId = box, ChildFeatureId = box, ChildElement = "-z",
        };
        var wrong = onMesh with { ParentBodyId = box, ChildBodyId = mesh, ChildFeatureId = null, ChildElement = null };
        Assert.Equal(DiagnosticCodes.JointConnectorInvalid, await Refused(session, wrong));
        Near((5, 5, 0), await At(session, mesh, 5, 5, 0));

        await Applied(session, onMesh);
        Assert.Empty(await Joints(session));
        Near((5, 5, 10), await At(session, box, 0, 0, -2));
        Near((5, 5, 14), await At(session, box, 0, 0, 2));
    }

    // Items 1 and 5: the log holds the mode and the numbers, so an Undo removes the joint and gives the child its placement back,
    // and an open of the file gives the same joints and the same placement of the child, bit for bit.
    [Fact]
    public async Task An_Undo_And_An_Open_Give_The_Same_Mesh_Joint()
    {
        var path = Path.Combine(_folder, "mesh-joints" + DocumentFile.Extension);
        var (live, assets) = NewSession();
        DocumentFile.Create(live, path);
        var (parent, child) = (await Mesh(live, assets), await Mesh(live, assets));
        var before = await Bodies(live);
        await Applied(live, Joint(JointRecord.Pivot, parent, "rim", Top, child, "rim", Bottom) with { Cos = 0.28, Sin = 0.96 });
        var after = await Bodies(live);
        var joints = await Joints(live);
        var placed = await Placement(live, child);

        await Applied(live, new UndoCommand());
        Assert.Empty(await Joints(live));
        Assert.Equal(before, await Bodies(live));
        await Applied(live, new RedoCommand());
        Assert.Equal(after, await Bodies(live));
        live.Close();

        var (opened, again) = NewSession();
        again.Add(Stl(Cube()));
        await DocumentFile.Open(opened, path);
        Assert.Equal(after, await Bodies(opened));
        Assert.Equal(joints, await Joints(opened));
        var reopened = Assert.Single(await Joints(opened));
        Assert.Equal(Bits(joints[0].Parent.Frame), Bits(reopened.Parent.Frame));
        Assert.Equal(Bits(joints[0].Child.Frame), Bits(reopened.Child.Frame));
        var again2 = await Placement(opened, child);
        Assert.Equal(
            new[] { placed.Qw, placed.Qx, placed.Qy, placed.Qz, placed.Dx, placed.Dy, placed.Dz }.Select(BitConverter.DoubleToInt64Bits),
            new[] { again2.Qw, again2.Qx, again2.Qy, again2.Qz, again2.Dx, again2.Dy, again2.Dz }.Select(BitConverter.DoubleToInt64Bits));
        opened.Close();
    }

    // The 12 triangles of the cube from (0, 0, 0) to (10, 10, 10), each counter-clockwise when seen from outside.
    private static float[][] Cube() =>
    [
        [0, 0, 0, 0, 10, 0, 10, 10, 0], [0, 0, 0, 10, 10, 0, 10, 0, 0],
        [0, 0, 10, 10, 0, 10, 10, 10, 10], [0, 0, 10, 10, 10, 10, 0, 10, 10],
        [0, 0, 0, 10, 0, 0, 10, 0, 10], [0, 0, 0, 10, 0, 10, 0, 0, 10],
        [0, 10, 0, 0, 10, 10, 10, 10, 10], [0, 10, 0, 10, 10, 10, 10, 10, 0],
        [0, 0, 0, 0, 0, 10, 0, 10, 10], [0, 0, 0, 0, 10, 10, 0, 10, 0],
        [10, 0, 0, 10, 10, 0, 10, 10, 10], [10, 0, 0, 10, 10, 10, 10, 0, 10],
    ];

    // A binary STL file of the triangles, with a normal of zero for each.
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
}
