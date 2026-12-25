using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Tests.Geometry;

namespace Design.Tests.Mechanics;

// ADR-0807 items 5 and 6 (row S3.2, TASK-1626): the joint that waits. The scene is a connecting rod. A crank turns on the face "+x" of a base,
// from 0 to about 16 degrees. The rod turns on the crank. The piston slides on the base. The joint of the rod and the piston closes the loop: the rod
// would have a second parent, so this joint waits.
public sealed class WaitingJointTests
{
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<Guid> Added(DocumentSession session, Command command, string output)
        => (await Applied(session, command)).Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");

    private static async Task<string> Refused(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.Equal(CommandStatus.Rejected, result.Status);
        return result.Error!.Code;
    }

    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double x = 0, double y = 0, double z = 0)
    {
        var box = await Added(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }, "bodyId");
        if (x != 0 || y != 0 || z != 0)
            await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = y, Dz = z });
        return box;
    }

    private static AddJointCommand Joint(string kind, Guid parent, string parentFace, Guid child, string childFace) => new()
    {
        Kind = kind, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = parentFace, ChildBodyId = child, ChildFeatureId = child, ChildElement = childFace,
    };

    // The rod is not at its place yet, so the joint takes the places as they are.
    private static AddJointCommand Waiting(string kind, Guid parent, string parentFace, Guid child) => new()
    {
        Kind = kind, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = parentFace, ChildBodyId = child, AsPlaced = true, State = JointRecord.Waiting,
    };

    private sealed record Scene(DocumentSession Session, Guid Base, Guid Rod, Guid Piston, Guid Crank, Guid RodJoint, AddJointCommand Closing);

    private static async Task<Scene> Build()
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend()));
        var ground = await Box(session, 40, 30, 10);
        var crank = await Box(session, 20, 10, 6);
        var turn = await Added(session, Joint(JointRecord.Pivot, ground, "+x", crank, "-z") with { Cos = 1, Sin = 0, LowerCos = 1, LowerSin = 0, UpperCos = 0.96, UpperSin = 0.28 }, "jointId");
        var rod = await Box(session, 4, 4, 12);
        var rodJoint = await Added(session, Joint(JointRecord.Pivot, crank, "+z", rod, "-z") with { Cos = 1, Sin = 0 }, "jointId");
        var piston = await Box(session, 6, 6, 6, 0, 0, 200);
        await Applied(session, Joint(JointRecord.Slider, ground, "+z", piston, "-z") with { Distance = 180 });
        return new Scene(session, ground, rod, piston, turn, rodJoint,
            Waiting(JointRecord.Pivot, piston, "-z", rod));
    }

    private static Task<List<(Guid, BodyPlacement)>> Places(DocumentSession session)
        => session.Read((document, _) => document.Bodies.Select(body => (body.Handle.Id, Placements.Of(body))).ToList());

    // Item 5: a joint that closes the loop is refused, and the same joint that waits stays. It moves nothing. It comes back only when the rod is free.
    [Fact]
    public async Task A_Connecting_Rod_Stays_As_A_Waiting_Joint()
    {
        var scene = await Build();
        var session = scene.Session;
        Assert.Equal("E-JOINT-PARENT-IN-USE", await Refused(session, scene.Closing with { State = null }));
        var before = await Places(session);

        var waiting = await Added(session, scene.Closing, "jointId");
        Task<string> State() => session.Read((document, _) => document.Joints.Single(joint => joint.Id == waiting).State);
        Assert.Equal(JointRecord.Waiting, await State());
        Assert.Equal(before, await Places(session));
        await Applied(session, new SetJointValueCommand { JointId = scene.Crank, Cos = 0.96, Sin = 0.28 });
        Assert.Equal(before.Single(place => place.Item1 == scene.Piston), (await Places(session)).Single(place => place.Item1 == scene.Piston));

        foreach (var state in new[] { JointRecord.Tight, JointRecord.Loose })
            Assert.Equal("E-JOINT-PARENT-IN-USE", await Refused(session, new SetJointStateCommand { JointId = waiting, State = state }));
        Assert.Equal(JointRecord.Waiting, await State());

        await Applied(session, new RemoveJointCommand { JointId = scene.RodJoint });
        await Applied(session, new SetJointStateCommand { JointId = waiting, State = JointRecord.Loose });
        Assert.Equal(JointRecord.Loose, await State());
    }

    // Item 5: the base under the rod is a loop, so this joint waits too, and it never comes back while the crank holds the rod.
    [Fact]
    public async Task A_Waiting_Joint_That_Would_Make_A_Loop_Does_Not_Come_Back()
    {
        var scene = await Build();
        var command = Waiting(JointRecord.Fixed, scene.Rod, "+x", scene.Base);
        Assert.Equal("E-JOINT-LOOP", await Refused(scene.Session, command with { State = null }));
        var waiting = await Added(scene.Session, command, "jointId");
        Assert.Equal("E-JOINT-LOOP", await Refused(scene.Session, new SetJointStateCommand { JointId = waiting, State = JointRecord.Tight }));
    }

    // Item 6: a check of the motion leaves the waiting joint out, says so, and says no "free".
    [Fact]
    public async Task Each_Check_Of_A_Motion_Says_That_It_Left_The_Waiting_Joint_Out()
    {
        var scene = await Build();
        var session = scene.Session;
        async Task<TravelInfo> Travel() => (await session.Query<TravelInfo>(new CheckTravelQuery { JointId = scene.Crank })).Result!;
        async Task<PoseCheck> Pose() => Assert.Single((await session.Query<PosesInfo>(new CheckPosesQuery { Poses = $"{scene.Crank}:0.96:0.28" })).Result!.Poses);
        async Task<EnvelopeInfo> Envelope() => (await session.Query<EnvelopeInfo>(new CheckEnvelopeQuery { BodyId = scene.Base, FeatureId = scene.Base, Element = "+z", JointId = scene.Crank })).Result!;
        var (travel, pose, envelope) = (await Travel(), await Pose(), await Envelope());
        Assert.Equal((true, null), (travel.Free, travel.WaitingJoints));
        Assert.Equal(("checked", null), (pose.State, pose.WaitingJoints));
        Assert.Null(envelope.WaitingJoints);

        var waiting = await Added(session, scene.Closing, "jointId");
        (travel, pose, envelope) = (await Travel(), await Pose(), await Envelope());
        Assert.Null(travel.Free);
        Assert.Equal("not-verified", pose.State);
        Assert.All([travel.WaitingJoints, pose.WaitingJoints, envelope.WaitingJoints], joints => Assert.Equal([waiting], joints));

        // A contact that the check found is sure, so it stays.
        await Box(session, 6, 60, 4, 23, 0, 9);
        Assert.False((await Travel()).Free);

        // The check of the waiting joint itself has no answer.
        Assert.Equal("E-CHECK-TRAVEL-INVALID", (await session.Query<TravelInfo>(new CheckTravelQuery { JointId = waiting })).Error!.Code);
        Assert.Equal("E-CHECK-POSE-INVALID", (await session.Query<PosesInfo>(new CheckPosesQuery { Poses = $"{waiting}:0:1" })).Error!.Code);
        Assert.Equal("E-CHECK-ENVELOPE-INVALID", (await session.Query<EnvelopeInfo>(new CheckEnvelopeQuery { BodyId = scene.Base, FeatureId = scene.Base, Element = "+z", JointId = waiting })).Error!.Code);
    }
}
