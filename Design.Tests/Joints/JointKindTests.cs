using System.Text.RegularExpressions;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Export;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Mechanics;
using Design.Core.Queries;
using Design.Core.Wiring;
using Design.Mechanics.Motion;
using Design.Tests.Governance;

namespace Design.Tests.Joints;

// Row S11.1 (TASK-0837), case JNT-09: a kind of a joint that nobody knows stops at each place that decides on a kind. A place that
// JointKinds.Of decides does not compile when a kind is added. The search below holds the form of the other places.
public sealed partial class JointKindTests
{
    private const string Nothing = "nothing";

    private static readonly JointValue Rest = new(1, 0, 0);

    // The limits are good for a pivot and for a slider.
    private static readonly JointLimits Limits = new(Rest, new JointValue(0, 1, 10));

    // The two bodies and one joint of the kind. No command makes a joint of an unknown kind, so the test writes the record.
    private static async Task<(DocumentSession Session, Document Document, JointRecord Joint)> Scene(string kind)
    {
        var kit = DesignHosting.CreateDefault(new InProcessMeshBackend());
        var session = new DocumentSession(kit);
        async Task<Guid> Added(Command command, string output)
            => (await session.Apply(command)).Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");
        var parent = await Added(new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }, "bodyId");
        var child = await Added(new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 6 }, "bodyId");
        var id = await Added(new AddJointCommand
        {
            Kind = JointRecord.Pivot, Cos = 1, Sin = 0, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x", ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z",
        }, "jointId");
        var joint = kit.Document.Joints.Single(one => one.Id == id) with { Kind = kind, Limits = Limits };
        kit.Document.AddRecord(joint);
        return (session, kit.Document, joint);
    }

    private static Func<string, Task> Direct(Action<string> place) => kind =>
    {
        place(kind);
        return Task.CompletedTask;
    };

    private static Func<string, Task> In(Func<DocumentSession, JointRecord, Task> place) => async kind =>
    {
        var (session, _, joint) = await Scene(kind);
        await place(session, joint);
    };

    private static Func<string, Task> Reads(Action<Document, JointRecord> place) => async kind =>
    {
        var (_, document, joint) = await Scene(kind);
        place(document, joint);
    };

    private static readonly Dictionary<string, Func<string, Task>> Places = new()
    {
        ["JointTree.InLimits"] = Direct(kind => JointTree.InLimits(kind, Rest, Limits)),
        ["JointTree.InLimits, no limits"] = Direct(kind => JointTree.InLimits(kind, Rest, null)),
        ["JointTree.Motion"] = Direct(kind => JointTree.Motion(kind, Rest)),
        ["JointResults.Value"] = Direct(kind => JointResults.Value(kind, "value", null, null, 1)),
        ["JointResults.Limits"] = Direct(kind => JointResults.Limits(kind, null, null, null, null, 0, 1, null)),
        ["JointResults.Limits, no limits"] = Direct(kind => JointResults.Limits(kind, null, null, null, null, null, null, null)),
        ["JointResults.OutsideLimits"] = Direct(kind => JointResults.OutsideLimits(kind, new JointValue(-1, 0, 20), Limits)),
        ["JointResults.TreeFault"] = Direct(kind => JointResults.TreeFault([], kind, Guid.NewGuid(), Guid.NewGuid())),
        ["TransmissionKinds"] = Direct(kind => TransmissionKinds.For(kind)),
        ["OrderText"] = Direct(kind => OrderText.Read($$"""[{"do":"turnAt","axis":"joint:{{Guid.NewGuid():D}}","speed":"60","speedUnit":"1/min"}]""", _ => kind, _ => true)),
        ["MachineTree"] = Reads((_, joint) => MachineTree.Values(joint)),
        ["SensorSettings"] = Reads((document, joint) => SensorSettings.Fault(document, SensorSettings.WatchJoint, $"joint:{joint.Id:D} from 9 mm")),
        ["ParentPass"] = Reads((_, joint) => ParentPass.Place([joint, joint], _ => BodyPlacement.Identity)),
        ["JointFollow"] = Reads((document, joint) =>
        {
            var later = joint with { Id = Guid.NewGuid() };
            document.AddRecord(later);
            JointFollow.Conflict(document, joint.ParentBodyId, joint.ChildBodyId);
            JointFollow.Conflict(document, joint.ChildBodyId, Guid.NewGuid());
        }),
        ["UrdfExport"] = Reads((document, _) => UrdfExport.Write(document)),
        ["WireSection"] = Reads((document, joint) => WireSection.Moving(document, new(Guid.NewGuid(), [], [new(joint.ParentBodyId, 0, 0, 0, true), new(joint.ChildBodyId, 1, 0, 0, true)], null, null), null)),
        ["Motor"] = Reads((document, joint) => MechanicsResults.Motor(document, Guid.NewGuid(), joint.Id, Guid.NewGuid(), false, null)),
        ["Spring"] = Reads((document, joint) => MechanicsResults.Spring(document, Guid.NewGuid(), Guid.NewGuid(), joint.Id, "0")),
        ["Transmission"] = Reads((document, joint) => MechanicsResults.Transmission(document, Guid.NewGuid(), Guid.NewGuid(), joint.Id, joint.Id, "1", "2", null)),
        ["SetJointValue"] = In((session, joint) => session.Apply(new SetJointValueCommand { JointId = joint.Id, Distance = 1 })),
        ["SetJointLimits"] = In((session, joint) => session.Apply(new SetJointLimitsCommand { JointId = joint.Id, None = true })),
        ["GetFreeMotions"] = In((session, _) => session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery())),
        ["CheckPoses"] = In((session, joint) => session.Query<PosesInfo>(new CheckPosesQuery { Poses = $"{joint.Id:D}:1:0" })),
        ["CheckTravel"] = In((session, joint) => session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint.Id })),
        ["CheckEnvelope"] = In((session, joint) => session.Query<EnvelopeInfo>(new CheckEnvelopeQuery { BodyId = joint.ParentBodyId, FeatureId = joint.ParentBodyId, Element = "-x", JointId = joint.Id })),
    };

    public static TheoryData<string> Names => [.. Places.Keys];

    [Theory]
    [MemberData(nameof(Names))]
    public async Task A_Kind_That_Nobody_Knows_Stops_And_Each_Other_Kind_Has_Its_Answer(string place)
    {
        var fault = await Assert.ThrowsAsync<ArgumentException>(() => Places[place](Nothing));
        Assert.Equal(JointKinds.Unknown(Nothing).Message, fault.Message);
        foreach (var kind in JointRecord.Kinds)
            await Places[place](kind);
    }

    [Fact]
    public void A_Kind_Of_A_Motion_That_Nobody_Knows_Stops()
        => Assert.Throws<ArgumentException>(() => JointKinds.Of((JointKind)3, @fixed: 0, pivot: 1, slider: 2));

    // The search of the day. CatchReading looks for sliders and says "several joints" for each other kind, so a new kind gives a doubt.
    private const string OnlyDoubt = "Design.Core/Queries/CatchReading.cs";

    [Fact]
    public void No_Place_Decides_On_A_Kind_In_Silence()
        => Assert.Equal([], WindowTextGateTests.Sources(["Design.Core", "Client.App"]).Where(file => file.Path != OnlyDoubt).SelectMany(file => Silent(file.Text).Select(line => $"{file.Path}: {line}")));

    [Theory]
    [InlineData("if (joint.Kind == JointRecord.Pivot) Turn();")]
    [InlineData("if (joint.Kind != Contracts.Joints.JointRecord.Pivot) Move();")]
    [InlineData("if (joint.Kind is not (JointRecord.Pivot or JointRecord.Slider)) Stop();")]
    [InlineData("if (joint is { State: JointRecord.Tight, Kind: JointRecord.Fixed }) Hold();")]
    [InlineData("var unit = link.Kind == JointKind.Pivot ? \"deg\" : \"mm\";")]
    [InlineData("if (joint is { Link.Kind: not JointKind.Fixed }) Move();")]
    [InlineData("if (add.Kind == \"slider\") Move();")]
    [InlineData("var turns = kind switch { JointRecord.Pivot => 1, _ => 0 };")]
    [InlineData("switch (kind) { case JointRecord.Pivot: Turn(); break; default: Move(); break; }")]
    public void The_Search_Finds_A_Silent_Place(string code) => Assert.NotEmpty(Silent(code));

    private static IEnumerable<string> Silent(string text)
        => Compared().Matches(text).Select(match => match.Value)
            .Concat(Arm().Matches(text).Where(arm => !(Default().Match(text, arm.Index) is { Success: true } rest && rest.Groups["throws"].Success)).Select(arm => arm.Value));

    [GeneratedRegex("""([!=]=\s*|\bis\s+(not\s+)?\(?|\bKind:\s*(not\s+)?|\bor\s+)((\w+\.)*Joint(Record|Kind)\.(Fixed|Pivot|Slider|Planar|Ball|TurningSlide)\b(?!( or [\w.]+)*(:|\s*=>))|"(pivot|slider|planar|ball|turning-slide)")""")]
    private static partial Regex Compared();

    [GeneratedRegex(@"\bJoint(Record|Kind)\.(Fixed|Pivot|Slider|Planar|Ball|TurningSlide)(\s*=>|:)")]
    private static partial Regex Arm();

    [GeneratedRegex(@"(\b_\s*=>|\bdefault:)\s*(?<throws>throw\b)?")]
    private static partial Regex Default();
}
