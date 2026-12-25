using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Commands;

// ADR-0236 (phase P0.220, TASK-0549, finding E271 of the codebase review of 2026-12-13, the answer Q1 A): a boolean whose follow
// of the joints (ADR-0227 item 1) would give the result two parent joints or close a loop is refused with
// E-JOINT-FOLLOW-CONFLICT, and the refusal names the joint to remove first. The scene is the probe of the review: a side of
// 200 x 200 x 18, and two boards of 10 x 10 x 10 that overlap, each on a slider as placed from the face "+z" of the side.
public sealed class BooleanJointTests
{
    private static DocumentSession NewSession(IGeometryBackend backend) => new(DesignHosting.CreateDefault(backend));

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
        Assert.True(result.Status == CommandStatus.Rejected, $"{command.Name}: {result.Status}");
        Assert.Equal(DiagnosticCodes.JointFollowConflict, result.Error!.Code);
        return result.Error.Message;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static AddJointCommand Joint(string kind, Guid parent, Guid child) => new()
    {
        Kind = kind,
        ParentBodyId = parent,
        ParentFeatureId = parent,
        ParentElement = "+z",
        ChildBodyId = child,
        AsPlaced = true,
    };

    private static async Task<(DocumentSession Session, Guid Side, Guid First, Guid Second)> Scene(IGeometryBackend backend)
    {
        var session = NewSession(backend);
        var side = Output(await Applied(session, new CreateBoxCommand { SizeX = 200, SizeY = 200, SizeZ = 18 }));
        var first = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var second = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        await Applied(session, new PlaceBodyCommand { BodyId = second, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 5, Dy = 0, Dz = 0 });
        return (session, side, first, second);
    }

    private static Task<(long Version, int Bodies, int Joints)> Counts(DocumentSession session)
        => session.Read((document, _) => (document.Version, document.Bodies.Count, document.Joints.Count));

    private static Task<IReadOnlyList<JointRecord>> ParentsOf(DocumentSession session, Guid body)
        => session.Read((document, _) => (IReadOnlyList<JointRecord>)document.Joints.Where(joint => joint.ChildBodyId == body).ToList());

    [NativeManifoldFact]
    public async Task A_Union_Of_Two_Children_Of_Joints_Is_Refused_And_Names_The_Joint_To_Remove()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, side, first, second) = await Scene(backend);
        var one = Output(await Applied(session, Joint(JointRecord.Slider, side, first)), "jointId");
        var two = Output(await Applied(session, Joint(JointRecord.Slider, side, second)), "jointId");
        var before = await Counts(session);

        // The union and the intersection make one body of the two children, which would get two parent joints. The later joint
        // is the one to remove, and the message names both.
        var message = await Refused(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second });
        Assert.Contains($"Remove the joint '{two}' first", message, StringComparison.Ordinal);
        Assert.Contains($"'{one}'", message, StringComparison.Ordinal);
        await Refused(session, new IntersectCommand { FirstBodyId = first, SecondBodyId = second });
        await Refused(session, new SubtractCommand { MinuendBodyId = first, SubtrahendBodyId = second });
        Assert.Equal(before, await Counts(session));

        // With the named joint removed, the union applies, and its result has one parent joint, which places it.
        await Applied(session, new RemoveJointCommand { JointId = two });
        var result = Output(await Applied(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second }));
        Assert.Equal(one, Assert.Single(await ParentsOf(session, result)).Id);
        // A box is centred on its origin, so the result starts at z = -5, and a slide of 30 moves it to 25.
        await Applied(session, new SetJointValueCommand { JointId = one, Distance = 30 });
        var box = await session.Query<object>(new GetBoundingBoxQuery { BodyId = result });
        Assert.True(Math.Abs(((Aabb)box.Result!).MinZ - 25) < 1e-9, $"The result starts at z = {((Aabb)box.Result!).MinZ}, not 25.");
    }

    [NativeManifoldFact]
    public async Task A_Union_Of_Two_Members_Of_A_Rigid_Group_Is_Refused_And_Names_The_Group()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, side, first, second) = await Scene(backend);
        var group = Output(await Applied(session, new AddGroupCommand { GroupName = "Shelf", MemberIds = $"{side},{first},{second}" }), "groupId");

        var message = await Refused(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second });
        Assert.Contains("(a joint of the group 'Shelf')", message, StringComparison.Ordinal);

        await Applied(session, new RemoveGroupCommand { BodyGroupId = group });
        var result = Output(await Applied(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second }));
        Assert.Empty(await ParentsOf(session, result));
    }

    [NativeManifoldFact]
    public async Task A_Subtract_Of_A_Pin_Under_The_Body_Is_Refused_Because_It_Closes_A_Loop()
    {
        // A base, a bracket on a slider from the base, and a pin fixed to the bracket. To cut the pin from the base makes one body
        // of the base and the pin: the bracket would be its child and its parent.
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var bottom = Output(await Applied(session, new CreateBoxCommand { SizeX = 200, SizeY = 200, SizeZ = 18 }));
        var bracket = Output(await Applied(session, new CreateBoxCommand { SizeX = 50, SizeY = 50, SizeZ = 10 }));
        await Applied(session, new PlaceBodyCommand { BodyId = bracket, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 14 });
        var pin = Output(await Applied(session, new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 30 }));
        var slider = Output(await Applied(session, Joint(JointRecord.Slider, bottom, bracket)), "jointId");
        var fixedPin = Output(await Applied(session, Joint(JointRecord.Fixed, bracket, pin)), "jointId");
        var before = await Counts(session);

        var message = await Refused(session, new SubtractCommand { MinuendBodyId = bottom, SubtrahendBodyId = pin });
        Assert.Contains($"would make the joint '{fixedPin}' close a loop of joints", message, StringComparison.Ordinal);
        Assert.Equal(before, await Counts(session));

        // With the joint of the pin removed, the cut applies, and the slider follows to the result, a root that stays in place.
        await Applied(session, new RemoveJointCommand { JointId = fixedPin });
        var result = Output(await Applied(session, new SubtractCommand { MinuendBodyId = bottom, SubtrahendBodyId = pin }));
        Assert.Equal(result, Assert.Single(await ParentsOf(session, bracket)).ParentBodyId);
        Assert.Empty(await ParentsOf(session, result));
        await Applied(session, new SetJointValueCommand { JointId = slider, Distance = 20 });
        var placement = await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == result).Placement);
        Assert.True(placement is null || placement.Value.IsIdentity, $"The root moved to {placement}.");
    }

    [NativeManifoldFact]
    public async Task Each_Boolean_That_Keeps_One_Parent_And_No_Loop_Applies()
    {
        using var backend = new ManifoldGeometryBackend();

        // A union of the child with a free body: the result takes the one joint of the child.
        var (session, side, first, second) = await Scene(backend);
        var joint = Output(await Applied(session, Joint(JointRecord.Slider, side, first)), "jointId");
        var result = Output(await Applied(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second }));
        Assert.Equal(joint, Assert.Single(await ParentsOf(session, result)).Id);

        // A union of the parent and its child: the joint ends at one body, keeps its record and places nothing (ADR-0227 item 1).
        var (again, top, child, _) = await Scene(backend);
        await Applied(again, Joint(JointRecord.Slider, top, child));
        await Applied(again, new UnionCommand { FirstBodyId = top, SecondBodyId = child });
        Assert.Single(await again.Read((document, _) => document.Joints.ToList()));
    }

    [Fact]
    public async Task AddJoint_With_The_Identifier_Of_A_Joint_Of_A_Group_Is_Refused()
    {
        // Finding E272: the joints of a group take identifiers that the log does not hold. Until TASK-0549 the bus threw.
        var session = NewSession(new InProcessMeshBackend());
        var bodies = new Guid[3];
        for (var i = 0; i < 3; i++)
            bodies[i] = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        await Applied(session, new AddGroupCommand { GroupName = "Pair", MemberIds = $"{bodies[0]},{bodies[1]}" });
        var groupJoint = await session.Read((document, _) => document.Joints.Single().Id);

        var result = await session.Apply(Joint(JointRecord.Fixed, bodies[0], bodies[2]) with { CommandId = groupJoint });
        Assert.Equal(CommandStatus.Rejected, result.Status);
        Assert.Equal(DiagnosticCodes.JointIdInUse, result.Error!.Code);
    }
}
