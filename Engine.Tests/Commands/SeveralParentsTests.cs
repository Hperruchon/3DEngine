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
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0237 (phase P11d2, TASK-0550): several parent joints of a body. ADR-0237 names this file in enforced-by. The scene is a
// shelf with the z axis up: a floor of 100 x 100 x 2 at the origin (its face "+z" is the plane z = 1), a left side of 2 x 40 x 60
// whose face "+x" is the plane x = -15, a back of 34 x 2 x 60 whose face "-y" is the plane y = 10, and a board of 30 x 20 x 2
// that starts with its centre at (0, 0, 20). Each box is centred on its origin.
public sealed class SeveralParentsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-parents-" + Guid.NewGuid().ToString("N"));

    public SeveralParentsTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private const double Close = 1e-9;

    private static DocumentSession NewSession() => new(EngineHosting.CreateDefault(new InProcessMeshBackend()));

    // Each command gets a new identifier, because a copy with "with" keeps the identifier (ADR-0006 §7).
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<ErrorDetail> Refused(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Rejected, $"{command.Name}: {result.Status}");
        return result.Error!;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Box(DocumentSession session, double x, double y, double z, double dx = 0, double dy = 0, double dz = 0)
    {
        var body = Output(await Applied(session, new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }));
        if (dx != 0 || dy != 0 || dz != 0)
            await Place(session, body, dx, dy, dz);
        return body;
    }

    private static Task<CommandResult> Place(DocumentSession session, Guid body, double dx, double dy, double dz)
        => Applied(session, new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = dx, Dy = dy, Dz = dz });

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

    private static async Task Centre(DocumentSession session, Guid body, (double X, double Y, double Z) expected)
    {
        var actual = Placements.Apply(await PlacementOf(session, body), 0, 0, 0);
        Assert.True(
            Math.Abs(actual.X - expected.X) < Close && Math.Abs(actual.Y - expected.Y) < Close && Math.Abs(actual.Z - expected.Z) < Close,
            $"Expected the centre {expected}, got {actual}.");
    }

    private static async Task<BodyMotions> MotionsOf(DocumentSession session, Guid body)
        => (await session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery())).Result!.Bodies.Single(item => item.BodyId == body);

    private sealed record Shelf(DocumentSession Session, Guid Floor, Guid Left, Guid Back, Guid Board, Guid OnLeft, Guid OnBack);

    // The board on the left side and on the back. Each joint is planar, the face of the board against the face of the parent.
    private static async Task<Shelf> NewShelf()
    {
        var session = NewSession();
        var floor = await Box(session, 100, 100, 2);
        var left = await Box(session, 2, 40, 60, dx: -16, dz: 31);
        var back = await Box(session, 34, 2, 60, dy: 11, dz: 31);
        var board = await Box(session, 30, 20, 2, dz: 20);
        var onLeft = Output(await Applied(session, Planar(left, "+x", board, "-x")), "jointId");
        var onBack = Output(await Applied(session, Planar(back, "-y", board, "+y")), "jointId");
        return new Shelf(session, floor, left, back, board, onLeft, onBack);
    }

    // The acceptance of row P11d2: a shelf board on the left side, on the back and at a distance from the floor is fixed, and a
    // move of the back moves it. Item 3: the first joint places the board, each later face fixes the degrees of freedom that it
    // can, and a move of a parent places the board from each of its parents.
    [Fact]
    public async Task A_Board_On_The_Side_The_Back_And_The_Floor_Is_Fixed_And_Follows_The_Back()
    {
        var shelf = await NewShelf();
        var session = shelf.Session;
        var onFloor = Output(await Applied(session, Planar(shelf.Floor, "+z", shelf.Board, "-z") with { Distance = 25 }), "jointId");
        await Centre(session, shelf.Board, (0, 0, 27));

        var motions = await MotionsOf(session, shelf.Board);
        Assert.Equal(BodyMotions.Fixed, motions.State);
        Assert.Empty(motions.Motions);
        Assert.Equal(
            [new ConstraintState(shelf.OnLeft, ConstraintStates.Places), new ConstraintState(shelf.OnBack, ConstraintStates.Places), new ConstraintState(onFloor, ConstraintStates.Places)],
            motions.Constraints);

        // The back moves by 5 along y and by 3 along x: the board follows along y only, because the left side holds it along x.
        await Place(session, shelf.Back, 3, 16, 31);
        await Centre(session, shelf.Board, (0, 5, 27));
        // The left side moves by 5 along -x: the board follows along x and keeps its place along y and z.
        await Place(session, shelf.Left, -21, 0, 31);
        await Centre(session, shelf.Board, (-5, 5, 27));
        // The floor moves up by 4: the board keeps its distance of 25 from the floor.
        await Place(session, shelf.Floor, 0, 0, 4);
        await Centre(session, shelf.Board, (-5, 5, 31));
        session.Close();
    }

    // Item 2: a body takes its turn after each of its parents under the moved body. The left side and the back are children of the
    // floor; the joint of the back comes last in the log, after the joints of the board. A move of the floor places the back
    // before the board, so the board follows the back along y.
    [Fact]
    public async Task A_Move_Of_The_Floor_Places_The_Board_After_Each_Parent()
    {
        var session = NewSession();
        var floor = await Box(session, 100, 100, 2);
        var left = await Box(session, 2, 40, 60, dx: -16, dz: 31);
        var back = await Box(session, 34, 2, 60, dy: 11, dz: 31);
        var board = await Box(session, 30, 20, 2, dz: 20);
        AddJointCommand AsPlaced(Guid child) => new() { Kind = JointRecord.Fixed, ParentBodyId = floor, ParentFeatureId = floor, ParentElement = "+z", ChildBodyId = child, AsPlaced = true };
        await Applied(session, AsPlaced(left));
        await Applied(session, Planar(left, "+x", board, "-x"));
        await Applied(session, Planar(floor, "+z", board, "-z") with { Distance = 25 });
        await Applied(session, Planar(back, "-y", board, "+y"));
        await Applied(session, AsPlaced(back));

        await Place(session, floor, 7, 3, 4);
        await Centre(session, board, (7, 3, 31));
        session.Close();
    }

    // Item 4: with the left side and the back only, the board has one free move, along z, and no free turn.
    [Fact]
    public async Task A_Board_On_Two_Faces_Is_Partly_Fixed_With_One_Move()
    {
        var shelf = await NewShelf();
        var motions = await MotionsOf(shelf.Session, shelf.Board);

        Assert.Equal(BodyMotions.PartlyFixed, motions.State);
        var move = Assert.Single(motions.Motions);
        Assert.Equal((FreeMotion.Move, shelf.OnLeft), (move.Motion, move.JointId));
        Assert.True(Math.Abs(Math.Abs(move.Axis.Z) - 1) < Close, $"The move goes along ({move.Axis.X}, {move.Axis.Y}, {move.Axis.Z}), not z.");
        Assert.Equal([ConstraintStates.Places, ConstraintStates.Places], motions.Constraints.Select(item => item.State));
        Assert.Equal(BodyMotions.Free, (await MotionsOf(shelf.Session, shelf.Back)).State);
        shelf.Session.Close();
    }

    // Item 4: the walk up to the root stops at a body with several parent joints. The left side is on a slider from the floor, and
    // a block is fixed on the board: the block has the one move that the faces of the board leave, and not the move of the slider.
    [Fact]
    public async Task The_Motions_Stop_At_A_Body_With_Several_Parents()
    {
        var session = NewSession();
        var floor = await Box(session, 100, 100, 2);
        var left = await Box(session, 2, 40, 60, dx: -16, dz: 31);
        var back = await Box(session, 34, 2, 60, dy: 11, dz: 31);
        var board = await Box(session, 30, 20, 2, dz: 20);
        var block = await Box(session, 2, 2, 2, dz: 22);
        var slider = Output(await Applied(session, new AddJointCommand { Kind = JointRecord.Slider, ParentBodyId = floor, ParentFeatureId = floor, ParentElement = "+z", ChildBodyId = left, AsPlaced = true }), "jointId");
        var onLeft = Output(await Applied(session, Planar(left, "+x", board, "-x")), "jointId");
        await Applied(session, Planar(back, "-y", board, "+y"));
        await Applied(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = board, ParentFeatureId = board, ParentElement = "+z", ChildBodyId = block, AsPlaced = true });

        Assert.Equal([(FreeMotion.Move, slider)], (await MotionsOf(session, left)).Motions.Select(motion => (motion.Motion, motion.JointId)));
        Assert.Equal([(FreeMotion.Move, onLeft)], (await MotionsOf(session, block)).Motions.Select(motion => (motion.Motion, motion.JointId)));
        session.Close();
    }

    // Item 3: a face that is parallel to a placing face and not at its offset fails. A failed check refuses no edit, and the
    // board keeps the place that the other faces give it. ADR-0240 item 5 (phase R38b1, TASK-0553): the state gives how far the face
    // is: the face of the board at x 15 is 2 in front of the face of the right side at x 17, and the two faces are parallel.
    [Fact]
    public async Task A_Face_That_Cannot_Hold_Fails_And_Refuses_No_Edit()
    {
        var shelf = await NewShelf();
        var session = shelf.Session;
        var right = await Box(session, 2, 40, 60, dx: 18, dz: 31);
        var onRight = Output(await Applied(session, Planar(right, "-x", shelf.Board, "+x")), "jointId");
        await Centre(session, shelf.Board, (0, 0, 20));

        var states = (await MotionsOf(session, shelf.Board)).Constraints;
        Assert.Equal((onRight, ConstraintStates.Fails), (states[^1].JointId, states[^1].State));
        var miss = states[^1].Miss!;
        Assert.Equal((2.0, 1.0, 0.0), (Math.Round(miss.Gap, 9), Math.Round(miss.Cos, 9), Math.Round(miss.Sin, 9)));
        Assert.Null(states[0].Miss);
        // With the right side 2 to the left, its face is on the face of the board, and the joint holds.
        await Place(session, right, 16, 0, 31);
        Assert.Equal(ConstraintStates.Holds, (await MotionsOf(session, shelf.Board)).Constraints[^1].State);
        session.Close();
    }

    // Item 1 (the answer Q1 B of 2026-12-13): a later parent joint must be planar; a first parent joint of another kind places the
    // body, and a later planar joint is a check only.
    [Fact]
    public async Task A_Later_Parent_Must_Be_Planar_And_Checks_A_Slider()
    {
        var shelf = await NewShelf();
        var fixedJoint = new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = shelf.Floor, ParentFeatureId = shelf.Floor, ParentElement = "+z", ChildBodyId = shelf.Board, ChildFeatureId = shelf.Board, ChildElement = "-z" };
        Assert.Equal(DiagnosticCodes.JointParentInUse, (await Refused(shelf.Session, fixedJoint)).Code);
        shelf.Session.Close();

        var session = NewSession();
        var left = await Box(session, 2, 40, 60, dx: -16, dz: 31);
        var right = await Box(session, 2, 40, 60, dx: 16, dz: 31);
        var board = await Box(session, 30, 20, 2, dz: 20);
        var slider = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = left, ParentFeatureId = left, ParentElement = "+x",
            ChildBodyId = board, ChildFeatureId = board, ChildElement = "-x", Distance = 0, LowerDistance = 0, UpperDistance = 5,
        }), "jointId");
        var check = Output(await Applied(session, Planar(right, "-x", board, "+x")), "jointId");
        var before = await PlacementOf(session, board);

        var motions = await MotionsOf(session, board);
        Assert.Equal([ConstraintStates.Places, ConstraintStates.Holds], motions.Constraints.Select(item => item.State));
        Assert.Equal((FreeMotion.Move, slider), (Assert.Single(motions.Motions).Motion, motions.Motions[0].JointId));
        // The slider moves the board, and the check fails; the move is not refused.
        await Applied(session, new SetJointValueCommand { JointId = slider, Distance = 3 });
        Assert.NotEqual(before, await PlacementOf(session, board));
        Assert.Equal(ConstraintStates.Fails, (await MotionsOf(session, board)).Constraints[1].State);
        // ADR-0240 item 5: the board went 3 into the right side, so the gap is -3.
        Assert.Equal(-3.0, Math.Round((await MotionsOf(session, board)).Constraints[1].Miss!.Gap, 9));

        // Items 5 and 6: a later parent takes no value, and a check that moves the tree refuses a body with several parents.
        Assert.Equal(DiagnosticCodes.JointLaterParent, (await Refused(session, new SetJointValueCommand { JointId = check, Distance = 1 })).Code);
        var travel = await session.Query<object>(new CheckTravelQuery { JointId = slider });
        Assert.Equal(DiagnosticCodes.JointParentsUnsupported, travel.Error?.Code);
        var envelope = await session.Query<object>(new CheckEnvelopeQuery { BodyId = left, FeatureId = left, Element = "+x", JointId = slider });
        Assert.Equal(DiagnosticCodes.JointParentsUnsupported, envelope.Error?.Code);
        var poses = await session.Query<object>(new CheckPosesQuery { Poses = $"{slider}:2" });
        Assert.Equal(DiagnosticCodes.JointParentsUnsupported, poses.Error?.Code);
        var (_, urdf) = await session.Read((document, _) => UrdfExport.Write(document));
        Assert.Equal(DiagnosticCodes.JointParentsUnsupported, urdf?.Code);
        session.Close();
    }

    // Items 5 and 2 (the answer Q2 A of 2026-12-13): the first joint takes a value, which the later faces project; a later joint takes
    // none; a PlaceBody of the board is refused; a loop through a later parent is refused; a loose joint places nothing.
    [Fact]
    public async Task The_First_Joint_Moves_The_Board_And_The_Others_Are_Refused()
    {
        var shelf = await NewShelf();
        var session = shelf.Session;
        var placed = await PlacementOf(session, shelf.Board);

        // A slide along the face of the left side goes along y or z: y is fixed by the back, and z stays free.
        await Applied(session, new SetJointValueCommand { JointId = shelf.OnLeft, U = 3, V = 4 });
        var moved = Placements.Apply(await PlacementOf(session, shelf.Board), 0, 0, 0);
        Assert.True(Math.Abs(moved.X) < Close && Math.Abs(moved.Y) < Close, $"The board left the side or the back: {moved}.");
        Assert.NotEqual(placed, await PlacementOf(session, shelf.Board));

        Assert.Equal(DiagnosticCodes.JointLaterParent, (await Refused(session, new SetJointValueCommand { JointId = shelf.OnBack, U = 1 })).Code);
        Assert.Equal(DiagnosticCodes.JointPlaced, (await Refused(session, new PlaceBodyCommand { BodyId = shelf.Board, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 0 })).Code);
        Assert.Equal(DiagnosticCodes.JointLoop, (await Refused(session, Planar(shelf.Board, "+z", shelf.Back, "-z"))).Code);

        // The joint on the back is loose: the board stays where it is, and a move of the back leaves it.
        var before = await PlacementOf(session, shelf.Board);
        await Applied(session, new SetJointStateCommand { JointId = shelf.OnBack, State = JointRecord.Loose });
        Assert.Equal(before, await PlacementOf(session, shelf.Board));
        await Place(session, shelf.Back, 0, 20, 31);
        Assert.Equal(before, await PlacementOf(session, shelf.Board));
        Assert.Equal([new ConstraintState(shelf.OnLeft, ConstraintStates.Places)], (await MotionsOf(session, shelf.Board)).Constraints);
        session.Close();
    }

    // Item 1 (the answer Q4 A of 2026-12-13): a group takes the one rule. A joint of a group is fixed, so it cannot be a later
    // parent joint.
    [Fact]
    public async Task A_Group_Takes_The_One_Rule()
    {
        var shelf = await NewShelf();
        var group = await Refused(shelf.Session, new AddGroupCommand { GroupName = "Shelf", MemberIds = $"{shelf.Floor},{shelf.Board}" });
        Assert.Equal(DiagnosticCodes.GroupMemberHeld, group.Code);
        Assert.Contains("must be planar", group.Message, StringComparison.Ordinal);
        shelf.Session.Close();
    }

    // Item 1: a boolean takes the one rule too. A union whose result gets a later planar parent joint applies (ADR-0236 item 1
    // refused it before).
    [NativeManifoldFact]
    public async Task A_Union_Whose_Result_Gets_A_Later_Planar_Parent_Applies()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend));
        var left = await Box(session, 2, 40, 60, dx: -16, dz: 31);
        var back = await Box(session, 34, 2, 60, dy: 11, dz: 31);
        var first = await Box(session, 30, 20, 2, dz: 20);
        var second = await Box(session, 30, 20, 2, dz: 20);
        var one = Output(await Applied(session, Planar(left, "+x", first, "-x")), "jointId");
        var two = Output(await Applied(session, Planar(back, "-y", second, "+y")), "jointId");
        var result = Output(await Applied(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second }));

        var parents = await session.Read((document, _) => document.Joints.Where(joint => joint.ChildBodyId == result).Select(joint => joint.Id).ToList());
        Assert.Equal([one, two], parents);
        Assert.Equal([ConstraintStates.Places, ConstraintStates.Places], (await MotionsOf(session, result)).Constraints.Select(item => item.State));
        session.Close();
    }

    // The pass uses + - * / and sqrt only, in the order of the log, so an open of the file gives the same placements, bit for bit.
    [Fact]
    public async Task An_Open_Gives_The_Same_Places()
    {
        var path = Path.Combine(_folder, "shelf" + DocumentFile.Extension);
        var live = NewSession();
        DocumentFile.Create(live, path);
        var floor = await Box(live, 100, 100, 2);
        var left = await Box(live, 2, 40, 60, dx: -16, dz: 31);
        var back = await Box(live, 34, 2, 60, dy: 11, dz: 31);
        var board = await Box(live, 30, 20, 2, dz: 20);
        await Applied(live, Planar(left, "+x", board, "-x"));
        await Applied(live, Planar(back, "-y", board, "+y"));
        await Applied(live, Planar(floor, "+z", board, "-z") with { Distance = 25 });
        await Applied(live, new PlaceBodyCommand { BodyId = back, Qw = 0.9, Qx = 0.3, Qy = -0.2, Qz = 0.25, Dx = 2.5, Dy = 13.25, Dz = 30.1 });
        var bodies = await live.Read((document, _) => document.Bodies.ToList());
        live.Close();

        var opened = NewSession();
        await DocumentFile.Open(opened, path);
        Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
        opened.Close();
    }
}
