using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Joints;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0227 (phase K32, TASK-0539): a joint follows an edit. The scene is a shelf: the side is a square of 200 x 200 on the plane
// XY, extruded by 18, so its face "end" is at z = 18; the board is a box of 200 x 200 x 10. A fixed joint from the face "end" of
// the side to the face "-z" of the board puts the board from z = 18 to z = 28.
public sealed class JointFollowTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-joint-follow-" + Guid.NewGuid().ToString("N"));

    public JointFollowTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private const double Close = 1e-9;

    private static DocumentSession NewSession(IGeometryBackend backend) => new(EngineHosting.CreateDefault(backend));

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

    private static async Task<(double Low, double High)> Heights(DocumentSession session, Guid body)
    {
        var result = await session.Query<object>(new GetBoundingBoxQuery { BodyId = body });
        Assert.True(result.Error is null, result.Error?.Message);
        return (((Aabb)result.Result!).MinZ, ((Aabb)result.Result!).MaxZ);
    }

    private static void Near((double Low, double High) expected, (double Low, double High) actual, string what)
        => Assert.True(Math.Abs(expected.Low - actual.Low) < Close && Math.Abs(expected.High - actual.High) < Close, $"{what}: expected {expected}, got {actual}.");

    // The faces of the body, from the walk of the log: the feature list must hold the placements of the follow too.
    private static async Task<IReadOnlyList<FaceConnector>> Faces(DocumentSession session, Guid body)
    {
        var result = await session.Query<ConnectorsInfo>(new GetConnectorsQuery { BodyId = body });
        Assert.True(result.Error is null, result.Error?.Message);
        return result.Result!.Faces;
    }

    private static async Task<double> Bottom(DocumentSession session, Guid board)
        => Assert.Single(await Faces(session, board), face => face.Reference == new DatumReference(board, "-z", null)).Point!.Z;

    private static Task<JointRecord> Joint(DocumentSession session) => session.Read((document, _) => document.Joints.Single());

    private static Task<BodyRecord> Body(DocumentSession session, Guid id) => session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == id));

    // A square of 200 x 200 at the origin of the plane XY, extruded by the distance.
    private static async Task<Guid> Side(DocumentSession session, double distance)
    {
        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(-100, -100), (100, -100), (100, 100), (-100, 100)];
        var points = new Guid[4];
        for (var i = 0; i < 4; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        for (var i = 0; i < 4; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % 4] });
        return Output(await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = distance }));
    }

    private static async Task<(Guid Side, Guid Board, Guid Joint)> Shelf(DocumentSession session)
    {
        var side = await Side(session, 18);
        await Applied(session, new RenameBodyCommand { BodyId = side, NewName = "Side" });
        var board = Output(await Applied(session, new CreateBoxCommand { SizeX = 200, SizeY = 200, SizeZ = 10 }));
        var joint = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Fixed,
            ParentBodyId = side,
            ParentFeatureId = side,
            ParentElement = "end",
            ChildBodyId = board,
            ChildFeatureId = board,
            ChildElement = "-z",
        }), "jointId");
        Near((18, 28), await Heights(session, board), "the board on the side");
        return (side, board, joint);
    }

    // The acceptance of K32: a shelf keeps its joint, and the name and the origin of its side, after a Translate of the side and
    // after a new thickness of the side, and the board follows. An Undo gives back the joint and the place of the board; an open
    // of the file gives the same records as the live session.
    [NativeManifoldFact]
    public async Task A_Shelf_Keeps_Its_Joint_After_A_Translate_And_A_New_Thickness_Of_The_Side()
    {
        using var backend = new ManifoldGeometryBackend();
        var path = Path.Combine(_folder, "shelf" + DocumentFile.Extension);
        var live = NewSession(backend);
        DocumentFile.Create(live, path);
        var (side, board, joint) = await Shelf(live);

        var moved = Output(await Applied(live, new TranslateCommand { BodyId = side, Dx = 0, Dy = 0, Dz = 50 }));
        Assert.Equal((joint, moved, board), ((await Joint(live)).Id, (await Joint(live)).ParentBodyId, (await Joint(live)).ChildBodyId));
        Near((68, 78), await Heights(live, board), "the board after the Translate of the side");
        Assert.Equal(68, await Bottom(live, board), 9);
        var record = await Body(live, moved);
        Assert.Equal(("Side", new BodyOrigin(side, "Extrude")), (record.Name, record.Origin));

        await Applied(live, new UndoCommand());
        Assert.Equal(side, (await Joint(live)).ParentBodyId);
        Near((18, 28), await Heights(live, board), "the board after the Undo");
        Assert.Equal(18, await Bottom(live, board), 9);
        await Applied(live, new RedoCommand());
        Near((68, 78), await Heights(live, board), "the board after the Redo");

        await Applied(live, new SetExtrudeDistanceCommand { ExtrudeId = side, Distance = 30 });
        Near((50, 80), await Heights(live, moved), "the side of the new thickness");
        Near((80, 90), await Heights(live, board), "the board after the new thickness");
        Assert.Equal(80, await Bottom(live, board), 9);
        var faces = await Faces(live, board);
        Assert.Equal(("Side", new BodyOrigin(side, "Extrude")), ((await Body(live, moved)).Name, (await Body(live, moved)).Origin));
        var records = await live.Read((document, _) => (document.Joints.Single(), document.Bodies.OrderBy(body => body.Handle.Id).ToList()));
        live.Close();

        using var other = new ManifoldGeometryBackend();
        var opened = NewSession(other);
        await DocumentFile.Open(opened, path);
        var again = await opened.Read((document, _) => (document.Joints.Single(), document.Bodies.OrderBy(body => body.Handle.Id).ToList()));
        Assert.Equal(records.Item1, again.Item1);
        Assert.Equal(records.Item2, again.Item2);
        Near((80, 90), await Heights(opened, board), "the board after the open");
        Assert.Equal(faces, await Faces(opened, board));
        opened.Close();
    }

    // Item 6 (the answer Q2 A): the joint gives the place of its tight child, so a Translate and a Rotate of the child are refused,
    // as a PlaceBody is. A loose joint gives no place, so the Translate applies and the joint follows the new body.
    [NativeManifoldFact]
    public async Task A_Translate_Or_A_Rotate_Of_A_Tight_Child_Is_Refused()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var (_, board, joint) = await Shelf(session);
        Assert.Equal(DiagnosticCodes.JointPlaced, await Refused(session, new TranslateCommand { BodyId = board, Dx = 1, Dy = 0, Dz = 0 }));
        Assert.Equal(DiagnosticCodes.JointPlaced, await Refused(session, new RotateCommand { BodyId = board, Qw = 0, Qx = 0, Qy = 0, Qz = 1 }));

        await Applied(session, new SetJointStateCommand { JointId = joint, State = JointRecord.Loose });
        var moved = Output(await Applied(session, new TranslateCommand { BodyId = board, Dx = 0, Dy = 0, Dz = 5 }));
        Assert.Equal(moved, (await Joint(session)).ChildBodyId);
        Near((23, 33), await Heights(session, moved), "the loose board after its Translate");
    }

    // Item 1: a boolean that consumes the side gives the joint to its result, and a boolean of the two bodies of the joint, which
    // ends them at one body, leaves the joint as it was.
    [NativeManifoldFact]
    public async Task A_Boolean_Gives_The_Joint_To_Its_Result()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var (side, board, joint) = await Shelf(session);
        var tool = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 4, SizeZ = 100 }));
        var cut = Output(await Applied(session, new SubtractCommand { MinuendBodyId = side, SubtrahendBodyId = tool }));
        Assert.Equal(cut, (await Joint(session)).ParentBodyId);
        Near((18, 28), await Heights(session, board), "the board after the cut of the side");

        var before = await Joint(session);
        await Applied(session, new SetJointStateCommand { JointId = joint, State = JointRecord.Loose });
        var loose = await Joint(session);
        await Applied(session, new UnionCommand { FirstBodyId = cut, SecondBodyId = board });
        Assert.Equal(loose, await Joint(session));
        Assert.Equal(before with { State = JointRecord.Loose }, loose);
    }
}
