using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Preview;
using Design.Core.Queries;

namespace Design.Tests.Commands;

// ADR-0249 (phase K31, TASK-0564): the command SetJointLimits. ADR-0249 names this file in enforced-by. Each test holds one rule
// of the ADR: the joint keeps its identifier and its value and no body moves (item 1), the kinds and the refusals (items 1 and 2),
// a value outside the new limits (item 3), and the preview of a change of limits (item 4). The scene is the scene of JointTests:
// a parent box of 40 x 30 x 10 and a child box of 20 x 10 x 6.
public sealed class JointLimitsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-joint-limits-" + Guid.NewGuid().ToString("N"));

    public JointLimitsTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static (DocumentSession Session, InMemoryEventSink Events) NewSession()
    {
        var kit = DesignHosting.CreateDefault(new InProcessMeshBackend());
        return (new DocumentSession(kit), kit.Events);
    }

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

    private static AddJointCommand Joint(string kind, Guid parent, string parentFace, Guid child, string childFace) => new()
    {
        Kind = kind,
        ParentBodyId = parent,
        ParentFeatureId = parent,
        ParentElement = parentFace,
        ChildBodyId = child,
        ChildFeatureId = child,
        ChildElement = childFace,
    };

    private static Task<IReadOnlyList<BodyRecord>> Bodies(DocumentSession session)
        => session.Read<IReadOnlyList<BodyRecord>>((document, _) => document.Bodies.OrderBy(body => body.Handle.Id).ToList());

    private static async Task<IReadOnlyList<JointRecord>> Joints(DocumentSession session)
    {
        var result = await session.Query<JointsInfo>(new GetJointsQuery());
        Assert.True(result.Error is null, result.Error?.Message);
        return result.Result!.Joints;
    }

    // A quarter turn each way, -90 to 90 degrees, as the hips of the SIXpack take -40 to 40 degrees.
    private static SetJointLimitsCommand Quarter(Guid joint)
        => new() { JointId = joint, LowerCos = 0, LowerSin = -1, UpperCos = 0, UpperSin = 1 };

    private static readonly JointLimits QuarterLimits = new(new JointValue(0, -1, 0), new JointValue(0, 1, 0));

    // Item 1 (Q1 A): the command sets, changes and removes the limits of a pivot and of a slider. The joint keeps its identifier,
    // its connectors, its state and its value, no body moves, and the step emits joint.changed only. Undo and Redo give the limits
    // before and after, and an open of the file gives the same joints.
    [Fact]
    public async Task SetJointLimits_Keeps_The_Joint_Its_Identifier_And_Its_Value()
    {
        var path = Path.Combine(_folder, "limits" + DocumentFile.Extension);
        var (session, events) = NewSession();
        DocumentFile.Create(session, path);
        var (parent, child) = (await Box(session, 40, 30, 10), await Box(session, 20, 10, 6));
        var third = await Box(session, 8, 8, 8);
        var pivot = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "+x", child, "-z") with { Cos = 0.6, Sin = 0.8 }), "jointId");
        var slider = Output(await Applied(session, Joint(JointRecord.Slider, child, "+y", third, "-z") with { Distance = 1.5 }), "jointId");
        var before = await Joints(session);
        var bodies = await Bodies(session);

        var mark = events.Snapshot().Count;
        await Applied(session, Quarter(pivot));
        Assert.Equal(["command.applied", "joint.changed"], events.Snapshot().Skip(mark).Select(record => record.Kind));
        var changed = (IReadOnlyDictionary<string, object?>)events.Snapshot().Last().Payload!;
        Assert.Equal(pivot, changed["jointId"]);
        Assert.Equal(QuarterLimits, changed["limits"]);
        Assert.Equal(bodies, await Bodies(session));
        Assert.Equal([before[0] with { Limits = QuarterLimits }, before[1]], await Joints(session));

        await Applied(session, new SetJointLimitsCommand { JointId = slider, LowerDistance = -2, UpperDistance = 4 });
        await Applied(session, new SetJointLimitsCommand { JointId = slider, LowerDistance = 0, UpperDistance = 2 });
        Assert.Equal(new JointLimits(new JointValue(1, 0, 0), new JointValue(1, 0, 2)), (await Joints(session))[1].Limits);
        await Applied(session, new SetJointLimitsCommand { JointId = pivot, None = true });
        Assert.Null((await Joints(session))[0].Limits);
        Assert.Equal(bodies, await Bodies(session));
        var last = await Joints(session);

        await Applied(session, new UndoCommand());
        Assert.Equal(QuarterLimits, (await Joints(session))[0].Limits);
        await Applied(session, new UndoCommand());
        Assert.Equal(new JointLimits(new JointValue(1, 0, -2), new JointValue(1, 0, 4)), (await Joints(session))[1].Limits);
        await Applied(session, new RedoCommand());
        await Applied(session, new RedoCommand());
        Assert.Equal(last, await Joints(session));
        session.Close();

        var (opened, _) = NewSession();
        await DocumentFile.Open(opened, path);
        Assert.Equal(last, await Joints(opened));
        Assert.Equal(bodies, await Bodies(opened));
        opened.Close();
    }

    // Items 1 and 2 (Q1 A and Q3 A): the refusals, each with its code, and the Document does not change.
    [Fact]
    public async Task A_Fixed_Or_Planar_Joint_Missing_Fields_And_The_Same_Limits_Are_Refused()
    {
        var (session, _) = NewSession();
        var (parent, child) = (await Box(session, 40, 30, 10), await Box(session, 20, 10, 6));
        var third = await Box(session, 8, 8, 8);
        var fourth = await Box(session, 8, 8, 8);
        var pivot = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "+x", child, "-z") with { Cos = 1, Sin = 0 }), "jointId");
        var fixedJoint = Output(await Applied(session, Joint(JointRecord.Fixed, child, "+y", third, "-z")), "jointId");
        var planar = Output(await Applied(session, Joint(JointRecord.Planar, parent, "-x", fourth, "-z")), "jointId");
        var joints = await Joints(session);

        Assert.Equal(DiagnosticCodes.JointNotFound, await Refused(session, Quarter(Guid.NewGuid())));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, Quarter(fixedJoint)));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointLimitsCommand { JointId = fixedJoint, None = true }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointLimitsCommand { JointId = planar, LowerDistance = 0, UpperDistance = 1 }));
        // No limits and no none, none and limits, a part of the four numbers, the numbers of a slider, a turn of length zero.
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointLimitsCommand { JointId = pivot }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, Quarter(pivot) with { None = true }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, Quarter(pivot) with { UpperSin = null }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointLimitsCommand { JointId = pivot, LowerDistance = 0, UpperDistance = 1 }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, Quarter(pivot) with { LowerCos = 0, LowerSin = 0 }));
        // None for a joint with no limits, and the limits that the joint has, change nothing.
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointLimitsCommand { JointId = pivot, None = true }));
        Assert.Equal(joints, await Joints(session));
        await Applied(session, Quarter(pivot));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, Quarter(pivot)));
        // With limits on the joint, a command with no fields, or with none and fields, does not remove them.
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, new SetJointLimitsCommand { JointId = pivot }));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(session, Quarter(pivot) with { None = true, UpperSin = 2 }));
        Assert.Equal(QuarterLimits, (await Joints(session))[0].Limits);
        // The records compare the numbers, so the same turns with other lengths are other limits.
        await Applied(session, Quarter(pivot) with { LowerSin = -2, UpperSin = 2 });
    }

    // Item 3 (Q2 A): a value of the joint outside the new limits is refused with E-JOINT-LIMIT, and nothing changes. The value of a
    // loose joint counts, and a joint as placed has the zero of its kind as its value.
    [Fact]
    public async Task A_Value_Outside_The_New_Limits_Is_Refused_And_Nothing_Moves()
    {
        var (session, _) = NewSession();
        var (parent, child) = (await Box(session, 40, 30, 10), await Box(session, 20, 10, 6));
        var pivot = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "+x", child, "-z") with { Cos = -1, Sin = 0 }), "jointId");
        var joints = await Joints(session);
        var bodies = await Bodies(session);
        Assert.Equal(DiagnosticCodes.JointLimit, await Refused(session, Quarter(pivot)));
        Assert.Equal(joints, await Joints(session));
        Assert.Equal(bodies, await Bodies(session));

        // The agent first sets a value inside, then the limits.
        await Applied(session, new SetJointValueCommand { JointId = pivot, Cos = 1, Sin = 0 });
        await Applied(session, Quarter(pivot));

        var third = await Box(session, 8, 8, 8);
        var slider = Output(await Applied(session, Joint(JointRecord.Slider, child, "+y", third, "-z") with { Distance = 5 }), "jointId");
        await Applied(session, new SetJointStateCommand { JointId = slider, State = JointRecord.Loose });
        Assert.Equal(DiagnosticCodes.JointLimit, await Refused(session, new SetJointLimitsCommand { JointId = slider, LowerDistance = 0, UpperDistance = 4.999999 }));
        await Applied(session, new SetJointLimitsCommand { JointId = slider, LowerDistance = 5, UpperDistance = 5 });

        var fourth = await Box(session, 8, 8, 8);
        var placed = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "-x", ChildBodyId = fourth, AsPlaced = true,
        }), "jointId");
        Assert.Equal(DiagnosticCodes.JointLimit, await Refused(session, new SetJointLimitsCommand { JointId = placed, LowerDistance = 1, UpperDistance = 2 }));
        await Applied(session, new SetJointLimitsCommand { JointId = placed, LowerDistance = -1, UpperDistance = 2 });
        Assert.True((await Joints(session)).Single(joint => joint.Id == placed).AsPlaced);
    }

    // Item 4 (Q4 A): the preview of a proposal gives each joint whose limits change, with the limits before and after, and no
    // body change. Twelve commands fit in one proposal of at most 16 (ADR-0214 item 5), where ADR-0216 item 5 needed 24 in two.
    [Fact]
    public async Task The_Preview_Gives_Each_Joint_Whose_Limits_Change()
    {
        var (session, _) = NewSession();
        var root = await Box(session, 40, 30, 10);
        var joints = new List<Guid>();
        for (var i = 0; i < 12; i++)
        {
            var leg = await Box(session, 4, 4, 4);
            joints.Add(Output(await Applied(session, Joint(JointRecord.Pivot, root, "+z", leg, "-z") with { Cos = 1, Sin = 0 }), "jointId"));
            root = leg;
        }

        var source = await session.Read((document, _) => ForkSource.Of(document));
        var fork = await DocumentFork.Run(source, [.. joints.Select(joint => (Command)(Quarter(joint) with { CommandId = Guid.NewGuid() }))], () => new InProcessMeshBackend());

        Assert.Null(fork.FailedIndex);
        Assert.Equal(12, fork.Results.Count);
        Assert.Empty(fork.Bodies.Changed);
        Assert.Empty(fork.Measures);
        Assert.Equal(joints.Order(), fork.Limits.Select(change => change.JointId));
        Assert.All(fork.Limits, change => Assert.Equal((JointRecord.Pivot, (JointLimits?)null, (JointLimits?)QuarterLimits), (change.Kind, change.Before, change.After)));
        var all = await Joints(session);
        Assert.All(fork.Limits, change => Assert.Equal(all.Single(joint => joint.Id == change.JointId).ChildBodyId, change.ChildBodyId));
        Assert.All(all, joint => Assert.Null(joint.Limits));
        session.Close();
    }
}
