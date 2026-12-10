using System.Text.Json;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Export;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;

namespace Engine.Tests.Commands;

// ADR-0231 (phase P11c2, TASK-0543): the planar joint. ADR-0231 names this file in enforced-by. The scene is a side of 40 x 30 x 10
// and a board of 20 x 10 x 6, each with its centre at the origin. The face "+x" of the side is the plane x = 20; the face "-z" of
// the board has its centre at (0, 0, -3) in the board and its normal along -z.
public sealed class PlanarJointTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-planar-" + Guid.NewGuid().ToString("N"));

    public PlanarJointTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private const double Close = 1e-9;

    // The turn of the board that the tests give it by hand: a general turn, and the turn of 90° about y, which takes the face
    // "-z" of the board to -x, so the face already looks at the side.
    private static readonly double Half = Math.Sqrt(0.5);

    private static DocumentSession NewSession() => new(EngineHosting.CreateDefault(new InProcessMeshBackend()));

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

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Box(DocumentSession session, double x, double y, double z)
        => Output(await Applied(session, new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }), "bodyId");

    private static AddJointCommand Planar(Guid parent, string parentFace, Guid child, string childFace) => new()
    {
        Kind = JointRecord.Planar,
        ParentBodyId = parent,
        ParentFeatureId = parent,
        ParentElement = parentFace,
        ChildBodyId = child,
        ChildFeatureId = child,
        ChildElement = childFace,
    };

    private static Task<BodyPlacement> PlacementOf(DocumentSession session, Guid body)
        => session.Read((document, _) => Placements.Of(document.Bodies.Single(item => item.Handle.Id == body)));

    private static async Task<JointRecord> JointOf(DocumentSession session, Guid joint)
        => (await session.Query<JointsInfo>(new GetJointsQuery())).Result!.Joints.Single(item => item.Id == joint);

    private static async Task<(double X, double Y, double Z)> Point(DocumentSession session, Guid body, double x, double y, double z)
        => Placements.Apply(await PlacementOf(session, body), x, y, z);

    private static async Task<(double X, double Y, double Z)> Direction(DocumentSession session, Guid body, double x, double y, double z)
    {
        var (dx, dy, dz) = Placements.Direction(await PlacementOf(session, body), x, y, z);
        var length = Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
        return (dx / length, dy / length, dz / length);
    }

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual)
        => Assert.True(
            Math.Abs(actual.X - expected.X) < Close && Math.Abs(actual.Y - expected.Y) < Close && Math.Abs(actual.Z - expected.Z) < Close,
            $"Expected {expected}, got {actual}.");

    private static async Task<(DocumentSession Session, Guid Side, Guid Board)> Scene(BodyPlacement board)
    {
        var session = NewSession();
        var side = await Box(session, 40, 30, 10);
        var id = await Box(session, 20, 10, 6);
        await Applied(session, new PlaceBodyCommand { BodyId = id, Qw = board.Qw, Qx = board.Qx, Qy = board.Qy, Qz = board.Qz, Dx = board.Dx, Dy = board.Dy, Dz = board.Dz });
        return (session, side, id);
    }

    // Item 3: the board moves onto the face of the side at the offset, with its face "-z" against the face (the alignment
    // "opposite"), and keeps its place along the face: the point of its face keeps its y and its z.
    [Fact]
    public async Task The_Board_Moves_Onto_The_Face_And_Keeps_Its_Place_Along_It()
    {
        var (session, side, board) = await Scene(new BodyPlacement(0.7, 0.2, 0.45, -0.35, 55.5, 4.25, -2.75));
        var before = await Point(session, board, 0, 0, -3);
        var joint = Output(await Applied(session, Planar(side, "+x", board, "-z") with { Distance = 0.5 }), "jointId");

        Near((20.5, before.Y, before.Z), await Point(session, board, 0, 0, -3));
        Near((-1, 0, 0), await Direction(session, board, 0, 0, -1));
        var record = await JointOf(session, joint);
        Assert.Equal(JointRecord.Opposite, record.Alignment);
        Assert.Null(record.Limits);
        Assert.Equal(0.5, record.Value.Distance);
        session.Close();
    }

    // Item 3: a board whose face already looks at the side keeps its turn about the normal: its x axis stays where it is.
    [Fact]
    public async Task A_Board_That_Looks_At_The_Face_Keeps_Its_Turn()
    {
        var (session, side, board) = await Scene(new BodyPlacement(Half, 0, Half, 0, 60, 2.5, 1.25));
        var axis = await Direction(session, board, 1, 0, 0);
        await Applied(session, Planar(side, "+x", board, "-z"));

        Near(axis, await Direction(session, board, 1, 0, 0));
        Near((20, 2.5, 1.25), await Point(session, board, 0, 0, -3));
        session.Close();
    }

    // Items 2 and 4: a SetJointValue with u and v only slides the board along the face and keeps its turn and its offset; the
    // turn turns it about the normal at that point.
    [Fact]
    public async Task U_And_V_Slide_The_Board_Along_The_Face()
    {
        var (session, side, board) = await Scene(new BodyPlacement(Half, 0, Half, 0, 60, 2.5, 1.25));
        var joint = Output(await Applied(session, Planar(side, "+x", board, "-z") with { Distance = 0.25 }), "jointId");
        var axis = await Direction(session, board, 1, 0, 0);
        var frame = (await JointOf(session, joint)).Parent.Frame;

        await Applied(session, new SetJointValueCommand { JointId = joint, U = 5, V = -2 });
        var (o, u, v, n) = (frame.Origin, frame.U, frame.V, frame.Normal);
        Near((o.X + (5 * u.X) - (2 * v.X) + (0.25 * n.X), o.Y + (5 * u.Y) - (2 * v.Y) + (0.25 * n.Y), o.Z + (5 * u.Z) - (2 * v.Z) + (0.25 * n.Z)),
            await Point(session, board, 0, 0, -3));
        Near(axis, await Direction(session, board, 1, 0, 0));
        var value = (await JointOf(session, joint)).Value;
        Assert.Equal((5.0, -2.0, 0.25), (value.U, value.V, value.Distance));

        // The turn (1, 0) and then the turn (0, 1): the x axis of the board turns by 90° counterclockwise about the normal of the
        // face, n × x, and the point of the face of the board stays.
        var at = await Point(session, board, 0, 0, -3);
        await Applied(session, new SetJointValueCommand { JointId = joint, Cos = 1, Sin = 0 });
        var first = await Direction(session, board, 1, 0, 0);
        await Applied(session, new SetJointValueCommand { JointId = joint, Cos = 0, Sin = 1 });
        Near(((n.Y * first.Z) - (n.Z * first.Y), (n.Z * first.X) - (n.X * first.Z), (n.X * first.Y) - (n.Y * first.X)), await Direction(session, board, 1, 0, 0));
        Near(at, await Point(session, board, 0, 0, -3));
        value = (await JointOf(session, joint)).Value;
        Assert.Equal((5.0, -2.0, 0.25), (value.U, value.V, value.Distance));
        session.Close();
    }

    // Item 2: a move of the side carries the board, and the board keeps its place on the face.
    [Fact]
    public async Task A_Move_Of_The_Side_Carries_The_Board()
    {
        var (session, side, board) = await Scene(new BodyPlacement(Half, 0, Half, 0, 60, 2.5, 1.25));
        var joint = Output(await Applied(session, Planar(side, "+x", board, "-z")), "jointId");
        await Applied(session, new SetJointValueCommand { JointId = joint, U = 3, V = 1 });
        var before = await Point(session, board, 0, 0, -3);

        await Applied(session, new PlaceBodyCommand { BodyId = side, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 1.5, Dy = -4, Dz = 10 });
        Near((before.X + 1.5, before.Y - 4, before.Z + 10), await Point(session, board, 0, 0, -3));
        session.Close();
    }

    // Item 1: with the alignment "same", the normal of the face of the child points the same way as the normal of the face of the
    // parent: no flip.
    [Fact]
    public async Task The_Alignment_Same_Gives_No_Flip()
    {
        var (session, side, board) = await Scene(new BodyPlacement(0.7, 0.2, 0.45, -0.35, 55.5, 4.25, -2.75));
        var joint = Output(await Applied(session, Planar(side, "+x", board, "+z") with { Alignment = JointRecord.Same }), "jointId");

        Near((1, 0, 0), await Direction(session, board, 0, 0, 1));
        Assert.Equal(20, (await Point(session, board, 0, 0, 3)).X, 9);
        Assert.Equal(JointRecord.Same, (await JointOf(session, joint)).Alignment);
        session.Close();
    }

    // Item 3: a face of the child that looks the way of the normal of the parent face, by the test "parallel" of K33, has no turn
    // about the normal for the alignment "opposite", so the joint is refused; the alignment "same" takes it.
    [Fact]
    public async Task A_Face_That_Looks_The_Other_Way_Is_Refused()
    {
        var (session, side, board) = await Scene(new BodyPlacement(Half, 0, -Half, 0, 60, 2.5, 1.25));
        Assert.Equal(DiagnosticCodes.JointConnectorInvalid, await Refused(session, Planar(side, "+x", board, "-z")));
        // A face that is reversed within the sine of K33 but not exactly still has a turn of a small length, so only the test
        // "parallel" refuses it.
        var near = await Box(session, 20, 10, 6);
        await Applied(session, new PlaceBodyCommand { BodyId = near, Qw = Half, Qx = 1e-9, Qy = -Half, Qz = 0, Dx = 60, Dy = -20, Dz = 1.25 });
        Assert.Equal(DiagnosticCodes.JointConnectorInvalid, await Refused(session, Planar(side, "+x", near, "-z")));
        await Applied(session, Planar(side, "+x", board, "-z") with { Alignment = JointRecord.Same });
        Near((1, 0, 0), await Direction(session, board, 0, 0, -1));
        session.Close();
    }

    // Items 1, 3 and 4: the refusals of a planar joint and of the new fields.
    [Fact]
    public async Task The_Refusals_Of_A_Planar_Joint()
    {
        var (session, side, board) = await Scene(new BodyPlacement(Half, 0, Half, 0, 60, 2.5, 1.25));
        var third = await Box(session, 4, 4, 4);
        var add = Planar(side, "+x", board, "-z");
        var limits = await session.Apply(add with { CommandId = Guid.NewGuid(), LowerDistance = 0, UpperDistance = 1 });
        Assert.Equal(DiagnosticCodes.JointInvalid, limits.Error?.Code);
        Assert.Contains("has no limits", limits.Error!.Message, StringComparison.Ordinal);
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, add with { Cos = 1, Sin = 0 }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, add with { Distance = double.NaN }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, add with { Alignment = "up" }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, add with { Kind = JointRecord.Pivot, Cos = 1, Sin = 0, Alignment = JointRecord.Same }));

        var joint = Output(await Applied(session, add), "jointId");
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointValueCommand { JointId = joint }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointValueCommand { JointId = joint, Cos = 1 }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointValueCommand { JointId = joint, Cos = 0, Sin = 0 }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointValueCommand { JointId = joint, U = double.PositiveInfinity }));

        var slider = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = board, ParentFeatureId = board, ParentElement = "+z",
            ChildBodyId = third, ChildFeatureId = third, ChildElement = "-z", Distance = 0,
        }), "jointId");
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointValueCommand { JointId = slider, Distance = 1, U = 1 }));
        session.Close();
    }

    // Item 5: each consumer that cannot use a planar joint gives the one shared code, and names itself and the kind.
    [Fact]
    public async Task Each_Consumer_Refuses_A_Planar_Joint_With_The_Shared_Code()
    {
        var (session, side, board) = await Scene(new BodyPlacement(Half, 0, Half, 0, 60, 2.5, 1.25));
        var joint = Output(await Applied(session, Planar(side, "+x", board, "-z")), "jointId");

        var (_, urdf) = await session.Read((document, _) => UrdfExport.Write(document));
        Assert.Equal(DiagnosticCodes.JointKindUnsupported, urdf?.Code);
        Assert.Contains("URDF", urdf!.Message, StringComparison.Ordinal);
        Assert.Contains("planar", urdf.Message, StringComparison.Ordinal);

        var travel = await session.Query<object>(new CheckTravelQuery { JointId = joint });
        Assert.Equal(DiagnosticCodes.JointKindUnsupported, travel.Error?.Code);
        Assert.Contains("CheckTravel", travel.Error!.Message, StringComparison.Ordinal);
        var envelope = await session.Query<object>(new CheckEnvelopeQuery { BodyId = side, FeatureId = side, Element = "+z", JointId = joint });
        Assert.Equal(DiagnosticCodes.JointKindUnsupported, envelope.Error?.Code);
        Assert.Contains("CheckEnvelope", envelope.Error!.Message, StringComparison.Ordinal);
        var poses = await session.Query<object>(new CheckPosesQuery { Poses = $"{joint}:1" });
        Assert.Equal(DiagnosticCodes.JointKindUnsupported, poses.Error?.Code);
        Assert.Contains("CheckPoses", poses.Error!.Message, StringComparison.Ordinal);
        session.Close();
    }

    // Item 6: the free motions of each body, from the joints on its path to its root, the nearest joint first, with axes in the
    // Document. A root body has none.
    [Fact]
    public async Task The_Free_Motions_Of_Each_Body()
    {
        var (session, side, board) = await Scene(new BodyPlacement(Half, 0, Half, 0, 60, 2.5, 1.25));
        var third = await Box(session, 4, 4, 4);
        var planar = Output(await Applied(session, Planar(side, "+x", board, "-z")), "jointId");
        await Applied(session, new SetJointValueCommand { JointId = planar, U = 3, V = 1 });
        var slider = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = board, ParentFeatureId = board, ParentElement = "+z",
            ChildBodyId = third, ChildFeatureId = third, ChildElement = "-z", Distance = 0,
        }), "jointId");
        var frame = (await JointOf(session, planar)).Parent.Frame;

        var info = (await session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery())).Result!;
        Assert.Equal([side, board, third], info.Bodies.Select(body => body.BodyId));
        Assert.Empty(info.Bodies[0].Motions);

        var motions = info.Bodies[1].Motions;
        Assert.Equal([FreeMotion.Move, FreeMotion.Move, FreeMotion.Turn], motions.Select(motion => motion.Motion));
        Assert.All(motions, motion => Assert.Equal(planar, motion.JointId));
        Near((frame.U.X, frame.U.Y, frame.U.Z), (motions[0].Axis.X, motions[0].Axis.Y, motions[0].Axis.Z));
        Near((frame.V.X, frame.V.Y, frame.V.Z), (motions[1].Axis.X, motions[1].Axis.Y, motions[1].Axis.Z));
        Near((frame.Normal.X, frame.Normal.Y, frame.Normal.Z), (motions[2].Axis.X, motions[2].Axis.Y, motions[2].Axis.Z));
        Near(await Point(session, board, 0, 0, -3), (motions[2].Point.X, motions[2].Point.Y, motions[2].Point.Z));

        var below = info.Bodies[2].Motions;
        Assert.Equal([(slider, FreeMotion.Move), (planar, FreeMotion.Move), (planar, FreeMotion.Move), (planar, FreeMotion.Turn)],
            below.Select(motion => (motion.JointId, motion.Motion)));
        Near(await Direction(session, board, 0, 0, 1), (below[0].Axis.X, below[0].Axis.Y, below[0].Axis.Z));
        session.Close();
    }

    // Item 1: a value with U and V of 0, and an AddJoint with no alignment, keep the bytes of before P11c2; U and V read back.
    [Fact]
    public void An_Earlier_Value_And_Entry_Keep_Their_Bytes()
    {
        Assert.Equal("""{"Cos":1,"Sin":0,"Distance":2.5}""", JsonSerializer.Serialize(new JointValue(1, 0, 2.5)));
        var moved = new JointValue(0.6, 0.8, 0) { U = 3, V = -1.5 };
        Assert.Equal("""{"Cos":0.6,"Sin":0.8,"Distance":0,"U":3,"V":-1.5}""", JsonSerializer.Serialize(moved));
        Assert.Equal(moved, JsonSerializer.Deserialize<JointValue>(JsonSerializer.Serialize(moved)));

        var handler = new AddJointCommandHandler();
        var add = Planar(Guid.NewGuid(), "+x", Guid.NewGuid(), "-z");
        Assert.Null(handler.Encode(add)["alignment"]);
        Assert.Equal(JointRecord.Same, handler.Encode(add with { Alignment = JointRecord.Same })["alignment"]);
        var set = new SetJointValueCommandHandler();
        Assert.Null(set.Encode(new SetJointValueCommand { JointId = Guid.NewGuid(), Distance = 1 })["u"]);
    }

    // Items 1 to 3: the log holds the numbers of the commands, so an open of the file gives the same joints and the same
    // placements, bit for bit, and an Undo gives the place before the joint.
    [Fact]
    public async Task An_Open_And_An_Undo_Give_The_Same_Places()
    {
        var path = Path.Combine(_folder, "planar" + DocumentFile.Extension);
        var live = NewSession();
        DocumentFile.Create(live, path);
        var side = await Box(live, 40, 30, 10);
        var board = await Box(live, 20, 10, 6);
        var third = await Box(live, 4, 4, 4);
        await Applied(live, new PlaceBodyCommand { BodyId = board, Qw = 0.7, Qx = 0.2, Qy = 0.45, Qz = -0.35, Dx = 55.5, Dy = 4.25, Dz = -2.75 });
        var placed = await PlacementOf(live, board);
        var joint = Output(await Applied(live, Planar(side, "+x", board, "-z") with { Distance = 0.5 }), "jointId");
        await Applied(live, new SetJointValueCommand { JointId = joint, Cos = -0.35, Sin = 0.8, U = 1.75, V = -0.625 });
        await Applied(live, Planar(board, "+z", third, "+z") with { Alignment = JointRecord.Same, Distance = -0.5 });
        await Applied(live, new PlaceBodyCommand { BodyId = side, Qw = 0.9, Qx = 0.3, Qy = -0.2, Qz = 0.25, Dx = 12.5, Dy = -3.25, Dz = 7.1 });
        var bodies = await live.Read((document, _) => document.Bodies.ToList());
        var joints = (await live.Query<JointsInfo>(new GetJointsQuery())).Result!.Joints;
        live.Close();

        var opened = NewSession();
        await DocumentFile.Open(opened, path);
        Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
        Assert.Equal(joints, (await opened.Query<JointsInfo>(new GetJointsQuery())).Result!.Joints);
        for (var step = 0; step < 4; step++)
            await Applied(opened, new UndoCommand());
        Assert.Equal(placed, await PlacementOf(opened, board));
        opened.Close();
    }
}
