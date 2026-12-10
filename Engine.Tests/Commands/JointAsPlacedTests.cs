using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0228 (phase P11c1, TASK-0540): a joint at the current place of the child (J1) and a connector from numbers on each body
// (J2). The scene is a shelf that the person placed by hand: a side of 18 x 300 x 400 at the origin and a board of 400 x 300 x 18
// that a PlaceBody turned a little and moved to its place against the side.
public sealed class JointAsPlacedTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-joint-placed-" + Guid.NewGuid().ToString("N"));

    public JointAsPlacedTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private const double Close = 1e-9;

    // A small turn about z (cos and sin of about 3 degrees, as a quaternion of the half angle) and an offset.
    private static readonly BodyPlacement ByHand = new(0.99965732497555726, 0, 0, 0.026176948307873149, 209, 2.5, 150);

    private static DocumentSession NewSession(IGeometryBackend? backend = null) => new(EngineHosting.CreateDefault(backend ?? new InProcessMeshBackend()));

    // Each command gets a new identifier, because a copy with "with" keeps the identifier (ADR-0006 §7).
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<string> Refused(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.Equal(CommandStatus.Rejected, result.Status);
        return result.Error!.Code;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static Task<BodyRecord> Body(DocumentSession session, Guid id) => session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == id));

    private static Task<JointRecord> Joint(DocumentSession session) => session.Read((document, _) => document.Joints.Single());

    private static PlaceBodyCommand Place(Guid body, BodyPlacement p) => new() { BodyId = body, Qw = p.Qw, Qx = p.Qx, Qy = p.Qy, Qz = p.Qz, Dx = p.Dx, Dy = p.Dy, Dz = p.Dz };

    // Two placements are the same when they take three points to the same places.
    private static void Same(BodyPlacement expected, BodyPlacement actual, string what)
    {
        foreach (var (x, y, z) in new[] { (0.0, 0.0, 0.0), (100.0, -40.0, 7.0), (-3.0, 250.0, -90.0) })
        {
            var (a, b) = (Placements.Apply(expected, x, y, z), Placements.Apply(actual, x, y, z));
            Assert.True(Math.Abs(a.X - b.X) < Close && Math.Abs(a.Y - b.Y) < Close && Math.Abs(a.Z - b.Z) < Close, $"{what}: expected {a}, got {b}.");
        }
    }

    private static async Task<(DocumentSession Session, Guid Side, Guid Board)> Shelf(IGeometryBackend? backend = null, string? path = null)
    {
        var session = NewSession(backend);
        if (path is not null)
            DocumentFile.Create(session, path);
        var side = Output(await Applied(session, new CreateBoxCommand { SizeX = 18, SizeY = 300, SizeZ = 400 }));
        var board = Output(await Applied(session, new CreateBoxCommand { SizeX = 400, SizeY = 300, SizeZ = 18 }));
        await Applied(session, Place(board, ByHand));
        return (session, side, board);
    }

    private static AddJointCommand AsPlaced(string kind, Guid side, Guid board) => new()
    {
        Kind = kind,
        ParentBodyId = side,
        ParentFeatureId = side,
        ParentElement = "+x",
        ChildBodyId = board,
        AsPlaced = true,
    };

    // The acceptance of P11c1: the person fixes the board of a shelf that the person placed by hand, and nothing moves. The
    // joint holds the board: a PlaceBody of the side carries it, and the open of the file gives the same records.
    [Fact]
    public async Task A_Joint_As_Placed_Moves_Nothing_And_Holds_The_Child()
    {
        var path = Path.Combine(_folder, "shelf" + DocumentFile.Extension);
        var (session, side, board) = await Shelf(path: path);
        var before = await Body(session, board);
        var add = await Applied(session, AsPlaced(JointRecord.Fixed, side, board));
        Assert.Equal(before, await Body(session, board));
        var joint = await Joint(session);
        Assert.Equal((null, null), (joint.Child.Face, joint.Child.DatumId));
        Assert.Equal(JointValue.None, joint.Value);
        Same(ByHand, JointTree.Child(BodyPlacement.Identity, joint), "the placement that the joint gives");

        Assert.Equal(DiagnosticCodes.JointPlaced, await Refused(session, Place(board, BodyPlacement.Identity)));
        var moved = new BodyPlacement(1, 0, 0, 0, 0, 0, 25);
        await Applied(session, Place(side, moved));
        Same(Placements.Compose(moved, ByHand), Placements.Of(await Body(session, board)), "the board after a move of the side");
        var records = await session.Read((document, _) => (document.Joints.Single(), document.Bodies.OrderBy(body => body.Handle.Id).ToList()));
        session.Close();

        var opened = NewSession();
        await DocumentFile.Open(opened, path);
        var again = await opened.Read((document, _) => (document.Joints.Single(), document.Bodies.OrderBy(body => body.Handle.Id).ToList()));
        Assert.Equal(records.Item1, again.Item1);
        Assert.Equal(records.Item2, again.Item2);
        Assert.Equal(Output(add, "jointId"), again.Item1.Id);
        opened.Close();
    }

    // Item 1: each kind takes the option. A pivot as placed turns the board about the normal of the face "+x" of the side, through
    // the centre of the face, and a slider as placed moves it along that normal.
    [Theory]
    [InlineData(JointRecord.Pivot)]
    [InlineData(JointRecord.Slider)]
    public async Task A_Pivot_And_A_Slider_As_Placed_Start_At_Zero_And_Move_From_There(string kind)
    {
        var (session, side, board) = await Shelf();
        var joint = Output(await Applied(session, AsPlaced(kind, side, board)), "jointId");
        Same(ByHand, Placements.Of(await Body(session, board)), "the board at the zero");

        // The frame of the face "+x" of the side: its centre (9, 0, 0) and its normal x.
        var expected = kind == JointRecord.Pivot
            ? Placements.Compose(new BodyPlacement(1, 1, 0, 0, 9, 0, 0), Placements.Compose(new BodyPlacement(1, 0, 0, 0, -9, 0, 0), ByHand))
            : Placements.Compose(new BodyPlacement(1, 0, 0, 0, 5, 0, 0), ByHand);
        await Applied(session, kind == JointRecord.Pivot
            ? new SetJointValueCommand { JointId = joint, Cos = 0, Sin = 1 }
            : new SetJointValueCommand { JointId = joint, Distance = 5 });
        Same(expected, Placements.Of(await Body(session, board)), $"the board after a value of the {kind}");
    }

    // Items 1 and 2 (the answers Q1 A and Q2 A): the child side names nothing, the command gives no value, and the limits hold the
    // zero.
    [Fact]
    public async Task A_Joint_As_Placed_Refuses_A_Child_Connector_A_Value_And_Limits_Without_The_Zero()
    {
        var (session, side, board) = await Shelf();
        Assert.Equal(DiagnosticCodes.JointConnectorInvalid, await Refused(session, AsPlaced(JointRecord.Fixed, side, board) with { ChildFeatureId = board, ChildElement = "-z" }));
        Assert.Equal(DiagnosticCodes.JointConnectorInvalid, await Refused(session, AsPlaced(JointRecord.Fixed, side, board) with { ChildMesh = MeshPoints.Frame }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, AsPlaced(JointRecord.Pivot, side, board) with { Cos = 1, Sin = 0 }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, AsPlaced(JointRecord.Slider, side, board) with { Distance = 0 }));
        Assert.Equal(DiagnosticCodes.JointLimit, await Refused(session, AsPlaced(JointRecord.Slider, side, board) with { LowerDistance = 1, UpperDistance = 4 }));
        await Applied(session, AsPlaced(JointRecord.Slider, side, board) with { LowerDistance = -1, UpperDistance = 4 });
    }

    // Item 1: an entry with no option keeps the bytes of an entry of before P11c1, and an entry with the option reads back.
    [Fact]
    public void The_Option_Is_Written_Only_When_It_Is_True()
    {
        var handler = new AddJointCommandHandler();
        var command = AsPlaced(JointRecord.Fixed, Guid.NewGuid(), Guid.NewGuid());
        Assert.Null(handler.Encode(command with { AsPlaced = false })["asPlaced"]);
        Assert.Equal(true, handler.Encode(command)["asPlaced"]);
    }

    // Item 3 (J2): the modes of a mesh frame take a native body: a frame from three numbers on the side and on the board.
    [Fact]
    public async Task A_Connector_From_Numbers_Takes_A_Native_Body()
    {
        var session = NewSession();
        var side = Output(await Applied(session, new CreateBoxCommand { SizeX = 18, SizeY = 300, SizeZ = 400 }));
        var board = Output(await Applied(session, new CreateBoxCommand { SizeX = 400, SizeY = 300, SizeZ = 18 }));
        await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Fixed,
            ParentBodyId = side,
            ParentMesh = MeshPoints.Frame,
            ParentX1 = 9, ParentY1 = 0, ParentZ1 = 100, ParentX2 = 1, ParentY2 = 0, ParentZ2 = 0, ParentX3 = 9, ParentY3 = 1, ParentZ3 = 100,
            ChildBodyId = board,
            ChildMesh = MeshPoints.Frame,
            ChildX1 = -200, ChildY1 = 0, ChildZ1 = 0, ChildX2 = -1, ChildY2 = 0, ChildZ2 = 0, ChildX3 = -200, ChildY3 = 1, ChildZ3 = 0,
        });

        // The face -x of the board goes onto the point (9, 0, 100), normals opposite: the board is from x = 9 to x = 409.
        var at = Placements.Of(await Body(session, board));
        var (x, _, z) = Placements.Apply(at, -200, 0, 0);
        Assert.True(Math.Abs(x - 9) < Close && Math.Abs(z - 100) < Close, $"Expected (9, 0, 100), got ({x}, {z}).");
    }

    // Item 5 (the answer Q4 A): a frame from numbers goes through a Translate and a Rotate of its body, so the child of a joint
    // as placed stays at its place relative to the side. A face connector follows the side too (K32).
    [NativeManifoldTheory]
    [InlineData("numbers")]
    [InlineData("face")]
    public async Task A_Move_Of_The_Parent_Carries_The_Child_Of_A_Joint_As_Placed(string connector)
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, side, board) = await Shelf(backend);
        await Applied(session, connector == "face"
            ? AsPlaced(JointRecord.Fixed, side, board)
            : AsPlaced(JointRecord.Fixed, side, board) with
            {
                ParentFeatureId = null, ParentElement = null, ParentMesh = MeshPoints.Frame,
                ParentX1 = 9, ParentY1 = 0, ParentZ1 = 0, ParentX2 = 1, ParentY2 = 0, ParentZ2 = 0, ParentX3 = 9, ParentY3 = 1, ParentZ3 = 0,
            });

        var moved = Output(await Applied(session, new TranslateCommand { BodyId = side, Dx = 10, Dy = 0, Dz = 50 }));
        Assert.Equal(moved, (await Joint(session)).ParentBodyId);
        Same(Placements.Compose(new BodyPlacement(1, 0, 0, 0, 10, 0, 50), ByHand), Placements.Of(await Body(session, board)), "the board after a Translate of the side");

        // A quarter turn about z: the quaternion of the half angle, (1, 0, 0, 1) up to its length.
        var turned = Output(await Applied(session, new RotateCommand { BodyId = moved, Qw = 1, Qx = 0, Qy = 0, Qz = 1 }));
        Assert.Equal(turned, (await Joint(session)).ParentBodyId);
        var all = Placements.Compose(new BodyPlacement(1, 0, 0, 1, 0, 0, 0), Placements.Compose(new BodyPlacement(1, 0, 0, 0, 10, 0, 50), ByHand));
        Same(all, Placements.Of(await Body(session, board)), "the board after a Rotate of the side");
    }
}
