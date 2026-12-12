using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Groups;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0235 (phase P18, TASK-0547): the groups of bodies of the Document. ADR-0235 names this file in enforced-by. The scene is
// a side of 18 x 300 x 400 at the origin, a board of 400 x 300 x 18 that a PlaceBody turned a little and moved against the side,
// a second board 200 higher, and a box of 50 x 50 x 50 away from them.
public sealed class GroupTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-group-" + Guid.NewGuid().ToString("N"));

    public GroupTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private const double Close = 1e-9;

    // A small turn about z (cos and sin of about 3 degrees, as a quaternion of the half angle) and an offset.
    private static readonly BodyPlacement ByHand = new(0.99965732497555726, 0, 0, 0.026176948307873149, 209, 2.5, 150);
    private static readonly BodyPlacement Higher = ByHand with { Dz = 350 };
    private static readonly BodyPlacement Away = new(1, 0, 0, 0, 900, 0, 0);

    private static (DocumentSession Session, InMemoryEventSink Events) NewSession(IGeometryBackend? backend = null)
    {
        var kit = EngineHosting.CreateDefault(backend ?? new InProcessMeshBackend());
        return (new DocumentSession(kit), kit.Events);
    }

    // Each command gets a new identifier, because a copy with "with" keeps the identifier (ADR-0006 §7).
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Task<string> Refused(DocumentSession session, Command command)
        => RefusedAsGiven(session, command with { CommandId = Guid.NewGuid() });

    private static async Task<string> RefusedAsGiven(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.Equal(CommandStatus.Rejected, result.Status);
        return result.Error!.Code;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static PlaceBodyCommand Place(Guid body, BodyPlacement p) => new() { BodyId = body, Qw = p.Qw, Qx = p.Qx, Qy = p.Qy, Qz = p.Qz, Dx = p.Dx, Dy = p.Dy, Dz = p.Dz };

    private static AddGroupCommand Group(string name, params Guid[] members) => new() { GroupName = name, MemberIds = string.Join(",", members) };

    private static async Task<Guid> Grouped(DocumentSession session, AddGroupCommand command) => Output(await Applied(session, command), "groupId");

    private static Task<Dictionary<Guid, BodyPlacement>> Placed(DocumentSession session)
        => session.Read((document, _) => document.Bodies.ToDictionary(body => body.Handle.Id, Placements.Of));

    private static async Task<IReadOnlyList<GroupEntry>> Groups(DocumentSession session)
    {
        var result = await session.Query<GroupsInfo>(new GetGroupsQuery());
        Assert.True(result.Error is null, result.Error?.Message);
        return result.Result!.Groups;
    }

    private static async Task<IReadOnlyList<JointRecord>> Joints(DocumentSession session)
    {
        var result = await session.Query<JointsInfo>(new GetJointsQuery());
        Assert.True(result.Error is null, result.Error?.Message);
        return result.Result!.Joints;
    }

    // Two placements are the same when they take three points to the same places.
    private static void Same(BodyPlacement expected, BodyPlacement actual, string what)
    {
        foreach (var (x, y, z) in new[] { (0.0, 0.0, 0.0), (100.0, -40.0, 7.0), (-3.0, 250.0, -90.0) })
        {
            var (a, b) = (Placements.Apply(expected, x, y, z), Placements.Apply(actual, x, y, z));
            Assert.True(Math.Abs(a.X - b.X) < Close && Math.Abs(a.Y - b.Y) < Close && Math.Abs(a.Z - b.Z) < Close, $"{what}: expected {a}, got {b}.");
        }
    }

    // A record holds lists, so two records compare by this text.
    private static string Text(GroupRecord group) => $"{group.Id}|{group.Name}|{group.Rigid}|{string.Join(",", group.Members)}|{string.Join(",", group.Joints)}";

    private static async Task<(DocumentSession Session, InMemoryEventSink Events, Guid Side, Guid Board, Guid Upper, Guid Box)> Bookcase(string? path = null, IGeometryBackend? backend = null)
    {
        var (session, events) = NewSession(backend);
        if (path is not null)
            DocumentFile.Create(session, path);
        var side = Output(await Applied(session, new CreateBoxCommand { SizeX = 18, SizeY = 300, SizeZ = 400 }));
        var board = Output(await Applied(session, new CreateBoxCommand { SizeX = 400, SizeY = 300, SizeZ = 18 }));
        var upper = Output(await Applied(session, new CreateBoxCommand { SizeX = 400, SizeY = 300, SizeZ = 18 }));
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 50, SizeY = 50, SizeZ = 50 }));
        await Applied(session, Place(board, ByHand));
        await Applied(session, Place(upper, Higher));
        await Applied(session, Place(box, Away));
        return (session, events, side, board, upper, box);
    }

    // Items 1 to 5 and 8, the answer Q1 A of 2026-12-12: a rigid group fixes the first body of each other member to its first
    // body with a fixed joint as placed, so nothing moves and the group moves as one body. GetGroups and group.created give the
    // record, and GetJoints gives the joints of the group at the place of the group in the log.
    [Fact]
    public async Task A_Rigid_Group_Fixes_Each_Member_To_Its_First_Body_And_Moves_Nothing()
    {
        var path = Path.Combine(_folder, "bookcase" + DocumentFile.Extension);
        var (session, events, side, board, upper, box) = await Bookcase(path);
        var before = await Placed(session);
        var group = await Grouped(session, Group("Bookcase", side, board, upper));
        Assert.Equal(before, await Placed(session));

        var joints = await Joints(session);
        Assert.Equal(2, joints.Count);
        Assert.All(joints, joint => Assert.Equal((JointRecord.Fixed, side, true, (JointLimits?)null), (joint.Kind, joint.ParentBodyId, joint.AsPlaced, joint.Limits)));
        Assert.Equal([board, upper], joints.Select(joint => joint.ChildBodyId));
        var entry = Assert.Single(await Groups(session));
        Assert.Equal((group, "Bookcase", true), (entry.Id, entry.Name, entry.Rigid));
        Assert.Equal([side, board, upper], entry.Members);
        Assert.Equal([side, board, upper], entry.Bodies.Select(body => body!.Value));
        Assert.Equal(joints.Select(joint => joint.Id), entry.Joints);

        var created = (IReadOnlyDictionary<string, object?>)events.Snapshot().Single(record => record.Kind == "group.created").Payload!;
        Assert.Equal((group, "Bookcase", true), ((Guid)created["groupId"]!, (string)created["name"]!, (bool)created["rigid"]!));
        Assert.Equal(entry.Members, (IReadOnlyList<Guid>)created["members"]!);
        Assert.Equal(entry.Joints, (IReadOnlyList<Guid>)created["joints"]!);

        // The group moves as one body: a move of the first body carries the two boards, and a move of a board is refused.
        Assert.Equal(DiagnosticCodes.JointPlaced, await Refused(session, Place(board, BodyPlacement.Identity)));
        var moved = new BodyPlacement(1, 0, 0, 0, 0, 0, 25);
        await Applied(session, Place(side, moved));
        var after = await Placed(session);
        Same(Placements.Compose(moved, ByHand), after[board], "the board after a move of the side");
        Same(Placements.Compose(moved, Higher), after[upper], "the upper board after a move of the side");
        Same(Away, after[box], "the box, which is not a member");

        // A joint added after the group comes after the joints of the group, which have the place of the group in the log.
        var last = Output(await Applied(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = side, ParentFeatureId = side, ParentElement = "+x", ChildBodyId = box, AsPlaced = true }), "jointId");
        Assert.Equal([.. entry.Joints, last], (await Joints(session)).Select(joint => joint.Id));

        var records = await session.Read((document, _) => (Text(document.Groups.Single()), document.Joints.OrderBy(joint => joint.Id).ToList(), document.Bodies.OrderBy(body => body.Handle.Id).ToList()));
        session.Close();
        var (opened, _) = NewSession();
        await DocumentFile.Open(opened, path);
        var again = await opened.Read((document, _) => (Text(document.Groups.Single()), document.Joints.OrderBy(joint => joint.Id).ToList(), document.Bodies.OrderBy(body => body.Handle.Id).ToList()));
        Assert.Equal(records.Item1, again.Item1);
        Assert.Equal(records.Item2, again.Item2);
        Assert.Equal(records.Item3, again.Item3);
        opened.Close();
    }

    // Item 1: a group with rigid false makes no joint, so each member keeps its own motion.
    [Fact]
    public async Task A_Group_That_Is_Not_Rigid_Makes_No_Joint()
    {
        var (session, _, side, board, _, _) = await Bookcase();
        await Grouped(session, Group("Loose", side, board) with { Rigid = false });
        Assert.Empty(await Joints(session));
        var entry = Assert.Single(await Groups(session));
        Assert.False(entry.Rigid);
        Assert.Empty(entry.Joints);
        await Applied(session, Place(board, BodyPlacement.Identity));
    }

    // Items 1 to 3, 6 and 7, the answer Q2 A of 2026-12-12: each refusal, and the Document does not change.
    [Fact]
    public async Task Each_Wrong_Group_Is_Refused()
    {
        var (session, _, side, board, upper, box) = await Bookcase();
        Assert.Equal(DiagnosticCodes.GroupInvalid, await Refused(session, Group("", side, board)));
        Assert.Equal(DiagnosticCodes.GroupInvalid, await Refused(session, Group("A\nB", side, board)));
        Assert.Equal(DiagnosticCodes.GroupInvalid, await Refused(session, Group("One", side)));
        Assert.Equal(DiagnosticCodes.GroupInvalid, await Refused(session, new AddGroupCommand { GroupName = "Text", MemberIds = $"{side},shelf" }));
        Assert.Equal(DiagnosticCodes.GroupInvalid, await Refused(session, Group("Unknown", side, Guid.NewGuid())));
        Assert.Equal(DiagnosticCodes.GroupInvalid, await Refused(session, Group("Twice", side, board, board) with { Rigid = false }));
        for (var i = 0; i < 1024; i++)
            await session.Apply(new RedoCommand()); // as for a requirement: refused Redo commands fill the cache of the results
        Assert.Equal(DiagnosticCodes.GroupIdInUse, await RefusedAsGiven(session, Group("Id", side, board) with { CommandId = side }));
        Assert.Equal(DiagnosticCodes.GroupNotFound, await Refused(session, new RemoveGroupCommand { BodyGroupId = Guid.NewGuid() }));

        // A member that a joint holds, and a member above the first body in the tree of the joints (Q2 A, until P11d2).
        await Applied(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = side, ParentFeatureId = side, ParentElement = "+x", ChildBodyId = board, AsPlaced = true });
        Assert.Equal(DiagnosticCodes.GroupMemberHeld, await Refused(session, Group("Held", side, board)));
        Assert.Equal(DiagnosticCodes.GroupMemberHeld, await Refused(session, Group("Loop", board, side)));

        // A body or a group is in one group: the second group and the removal of an inner group are refused.
        var first = await Grouped(session, Group("First", upper, box));
        Assert.Equal(DiagnosticCodes.GroupInvalid, await Refused(session, Group("Second", side, box) with { Rigid = false }));
        var outer = await Grouped(session, Group("Outer", side, first) with { Rigid = false });
        Assert.Equal(DiagnosticCodes.GroupInvalid, await Refused(session, new RemoveGroupCommand { BodyGroupId = first }));
        Assert.Equal([first, outer], (await Groups(session)).Select(group => group.Id));
    }

    // Item 3, the answer Q3 A of 2026-12-12: a group of groups joins the first body of each inner group to its first body.
    [Fact]
    public async Task A_Group_Of_Groups_Joins_The_First_Bodies()
    {
        var (session, _, side, board, upper, box) = await Bookcase();
        var inner = await Grouped(session, Group("Shelves", board, upper));
        var before = await Placed(session);
        var outer = await Grouped(session, Group("Bookcase", side, inner, box));
        Assert.Equal(before, await Placed(session));
        var joints = await Joints(session);
        Assert.Equal([(board, upper), (side, board), (side, box)], joints.Select(joint => (joint.ParentBodyId, joint.ChildBodyId)));
        var entry = (await Groups(session))[1];
        Assert.Equal([side, inner, box], entry.Members);
        Assert.Equal([side, null, box], entry.Bodies);

        // The inner group first: its first body holds the first body of each other member.
        await Applied(session, new RemoveGroupCommand { BodyGroupId = outer });
        await Grouped(session, Group("Turned round", inner, side));
        Assert.Equal((board, side), (await Joints(session)).Select(joint => (joint.ParentBodyId, joint.ChildBodyId)).Last());
    }

    // Item 6, the answer Q4 A of 2026-12-12: RemoveGroup removes the group and its joints, and no body moves. Undo gives both back,
    // and Redo removes both again.
    [Fact]
    public async Task RemoveGroup_Removes_The_Group_And_Its_Joints_And_Undo_Gives_Them_Back()
    {
        var (session, events, side, board, upper, _) = await Bookcase();
        var group = await Grouped(session, Group("Bookcase", side, board, upper));
        var joints = (await Joints(session)).Select(joint => joint.Id).ToList();
        var before = await Placed(session);

        await Applied(session, new RemoveGroupCommand { BodyGroupId = group });
        Assert.Empty(await Groups(session));
        Assert.Empty(await Joints(session));
        Assert.Equal(before, await Placed(session));
        var removed = (IReadOnlyDictionary<string, object?>)events.Snapshot().Single(record => record.Kind == "group.removed").Payload!;
        Assert.Equal(group, removed["groupId"]);

        await Applied(session, new UndoCommand());
        Assert.Equal(group, Assert.Single(await Groups(session)).Id);
        Assert.Equal(joints, (await Joints(session)).Select(joint => joint.Id));
        await Applied(session, new RedoCommand());
        Assert.Empty(await Groups(session));
        Assert.Empty(await Joints(session));

        // Two Undo steps: the group comes back, then the Undo of AddGroup removes it and its joints again.
        await Applied(session, new UndoCommand());
        Assert.Single(await Groups(session));
        await Applied(session, new UndoCommand());
        Assert.Empty(await Groups(session));
        Assert.Empty(await Joints(session));
        Assert.Equal(before, await Placed(session));
    }

    // Item 1: a member names the first body of its chain of consumers, so the member stays when a later command consumes its body,
    // and GetGroups gives the live body at the end of the chain.
    [Fact]
    public async Task A_Member_Stays_When_A_Later_Command_Consumes_Its_Body()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _, side, board, upper, box) = await Bookcase(backend: backend);
        await Grouped(session, Group("Bookcase", side, board));
        var moved = Output(await Applied(session, new TranslateCommand { BodyId = side, Dx = 0, Dy = 0, Dz = 10 }));
        var entry = Assert.Single(await Groups(session));
        Assert.Equal([side, board], entry.Members);
        Assert.Equal([moved, board], entry.Bodies.Select(body => body!.Value));
        Assert.Equal(moved, Assert.Single(await Joints(session)).ParentBodyId);

        // A body that a command made from another body is a member by the first body of its chain.
        var later = Output(await Applied(session, new TranslateCommand { BodyId = box, Dx = 10, Dy = 0, Dz = 0 }));
        await Grouped(session, Group("Later", later, upper) with { Rigid = false });
        Assert.Equal([box, upper], (await Groups(session))[1].Members);
        Assert.Equal([later, upper], (await Groups(session))[1].Bodies.Select(body => body!.Value));
    }
}
