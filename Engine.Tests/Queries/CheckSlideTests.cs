using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Queries;

namespace Engine.Tests.Queries;

// ADR-0196 (phase K12b, TASK-0491): the exact sweep of a slider in CheckTravel. ADR-0196 names this file in enforced-by. The
// scene: a parent box of 40 x 30 x 10 and a child box of 20 x 10 x 6, each with its centre at the origin, and a slider from the
// face "+x" of the parent to the face "-z" of the child. At the distance d the child is from x = 20 + d to x = 26 + d, from
// y = -10 to 10 and from z = -5 to 5, so a body whose face is at x = 35 meets it at d = 9.
public sealed class CheckSlideTests
{
    private static DocumentSession NewSession() => new(EngineHosting.CreateDefault(new InProcessMeshBackend()));

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    // A box with its centre at (x, y, z), turned by the quaternion (qw, 0, 0, qz) about z.
    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double x, double y, double z, double qw = 1, double qz = 0)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }), "bodyId");
        await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = qw, Qx = 0, Qy = 0, Qz = qz, Dx = x, Dy = y, Dz = z });
        return box;
    }

    private static async Task<(DocumentSession Session, Guid Child, Guid Joint)> Scene(double lower = 0, double upper = 20)
    {
        var session = NewSession();
        var parent = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }), "bodyId");
        var child = Output(await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 6 }), "bodyId");
        var joint = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
            ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z", Distance = lower, LowerDistance = lower, UpperDistance = upper,
        }), "jointId");
        return (session, child, joint);
    }

    private static async Task<TravelInfo> Travel(DocumentSession session, Guid joint)
    {
        var result = await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    // Item 2: a plate smaller than the face of the child: its vertices meet the face of the child at d = 9, exactly. ADR-0239 item 2
    // (phase P11e, TASK-0552): the joint pair has a sample at each millimetre before the contact, at d = 0 to 8.
    [Fact]
    public async Task The_Vertices_Of_A_Small_Plate_Meet_The_Face_Of_The_Child()
    {
        var (session, child, joint) = await Scene();
        var plate = await Box(session, 5, 10, 6, 37.5, 0, 0);

        var travel = await Travel(session, joint);

        Assert.False(travel.Free);
        Assert.Equal(new JointValue(1, 0, 9), travel.Contact);
        Assert.Equal(child, travel.MovingBodyId);
        Assert.Equal(plate, travel.FixedBodyId);
        Assert.Equal(0, travel.Gap);
        Assert.Equal(9, travel.Samples);
    }

    // ADR-0239 item 2 (phase P11e, TASK-0552): the joint pair is no longer exempt. From the lower limit -8 the child is 6 mm inside the
    // parent, an overlap that stops the travel there. From -0.005 the layer of 0.005 mm is a contact (ADR-0225 item 3), so the travel
    // is free, with a sample at each millimetre to the upper limit 10: twelve samples. A slide of 5,000 mm needs 5,001 samples, above
    // the limit of 4,096, so it is refused.
    [Fact]
    public async Task An_Overlap_Of_The_Joint_Pair_Stops_The_Slide_And_Its_Contact_Does_Not()
    {
        var (session, child, joint) = await Scene(lower: -8, upper: 10);
        var parent = await session.Read((document, _) => document.Joints.Single().ParentBodyId);
        var inside = await Travel(session, joint);
        Assert.False(inside.Free);
        Assert.Equal((new JointValue(1, 0, -8), child, parent, 0.0, 1), (inside.Contact, inside.MovingBodyId!.Value, inside.FixedBodyId!.Value, inside.Gap!.Value, inside.Samples));

        var (layer, _, thin) = await Scene(lower: -0.005, upper: 10);
        var touching = await Travel(layer, thin);
        Assert.True(touching.Free);
        Assert.Equal(12, touching.Samples);

        var (far, _, long5000) = await Scene(lower: 0, upper: 5000);
        var refused = await far.Query<TravelInfo>(new CheckTravelQuery { JointId = long5000 });
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, refused.Error?.Code);
    }

    // ADR-0195 item 5: a travel has at most 4,096 samples. A slide of 4,095 mm needs 4,096 samples and is not refused; a plate 1 mm in
    // front of the child stops it after the first one. A slide of 4,096 mm needs one sample more, so it is refused.
    [Fact]
    public async Task A_Slide_Has_At_Most_4096_Samples()
    {
        var (session, _, joint) = await Scene(upper: 4095);
        await Box(session, 5, 10, 6, 29.5, 0, 0);
        Assert.Equal(1, (await Travel(session, joint)).Contact!.Distance);

        await Applied(session, new SetJointLimitsCommand { JointId = joint, LowerDistance = 0, UpperDistance = 4096 });
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, (await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint })).Error?.Code);
    }

    // Finding T210 of the codebase review of 2026-12-06 (TASK-0552), ADR-0206 item 6: the test of a contact at the lower limit of a
    // slider runs under one count of tests. With a limit of one test the travel is refused with E-CHECK-WORK-LIMIT; with the limit
    // of one check the same travel has its contact.
    [Fact]
    public async Task The_Test_Of_A_Contact_At_The_Lower_Limit_Of_A_Slider_Counts_Its_Tests()
    {
        var (session, _, joint) = await Scene();
        await Box(session, 5, 10, 6, 37.5, 0, 0);

        var refused = await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint, WorkLimit = 1 });
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, refused.Error?.Code);
        Assert.Contains("lower limit of the slider", refused.Error!.Message, StringComparison.Ordinal);
        Assert.Equal(9, (await Travel(session, joint)).Contact!.Distance);
    }

    // Item 2: a wall larger than the face of the child: the vertices of the child meet the face of the wall at d = 9, also from a
    // lower limit of 2.
    [Fact]
    public async Task The_Vertices_Of_The_Child_Meet_The_Face_Of_A_Wall()
    {
        var (session, _, joint) = await Scene();
        await Box(session, 5, 60, 20, 37.5, 0, 0);
        Assert.Equal(9, (await Travel(session, joint)).Contact!.Distance);

        var (later, _, from2) = await Scene(lower: 2);
        await Box(later, 5, 60, 20, 37.5, 0, 0);
        Assert.Equal(9, (await Travel(later, from2)).Contact!.Distance);
    }

    // Item 2: a tall square bar turned by 45 degrees about z, with its centre at x = 40: its leading edge is at x = 40 - 2√2, and
    // it crosses the face of the child, so the first touch is an edge of the bar on the upper and the lower edges of the face.
    [Fact]
    public async Task An_Edge_Of_A_Turned_Bar_Meets_The_Edges_Of_The_Child()
    {
        var (session, _, joint) = await Scene();
        var half = Math.Sqrt(2) / 2;
        await Box(session, 4, 4, 40, 40, 0, 0, qw: 1 + half, qz: half);

        var travel = await Travel(session, joint);

        Assert.InRange(travel.Contact!.Distance, 14 - (2 * Math.Sqrt(2)) - 1e-9, 14 - (2 * Math.Sqrt(2)) + 1e-9);
    }

    // Items 2 and 3: a body beside the path, and a body beyond the upper limit, give a free travel; a body that overlaps the child
    // at the lower limit is a contact there.
    [Fact]
    public async Task A_Body_Off_The_Path_Is_Free_And_An_Overlap_Is_A_Contact_At_The_Lower_Limit()
    {
        var (session, _, joint) = await Scene();
        await Box(session, 5, 5, 5, 37.5, 20, 0);
        await Box(session, 5, 60, 20, 52.5, 0, 0);
        Assert.True((await Travel(session, joint)).Free);

        await Box(session, 2, 2, 2, 23, 0, 0);
        var travel = await Travel(session, joint);
        Assert.Equal(new JointValue(1, 0, 0), travel.Contact);
    }

    // Finding E257 of the third codebase review of 2026-11-28 (TASK-0498): a box from x = 22 to 34, y = 10 to 15 and z = -5 to 5
    // touches the face y = 10 of the child at d = 0 and does not overlap it, so the contact is at the lower limit. Before TASK-0498
    // the sweep gave d = 2, where a vertex of the box crosses the border of that face.
    [Fact]
    public async Task A_Body_That_Touches_The_Child_At_The_Lower_Limit_Is_A_Contact_There()
    {
        var (session, child, joint) = await Scene();
        var rail = await Box(session, 12, 5, 10, 28, 12.5, 0);

        var travel = await Travel(session, joint);

        Assert.False(travel.Free);
        Assert.Equal(new JointValue(1, 0, 0), travel.Contact);
        Assert.Equal(child, travel.MovingBodyId);
        Assert.Equal(rail, travel.FixedBodyId);
    }

    // Item 1: a slider needs limits.
    [Fact]
    public async Task A_Slider_With_No_Limits_Has_No_Travel()
    {
        var session = NewSession();
        var parent = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }), "bodyId");
        var child = Output(await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 6 }), "bodyId");
        var joint = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
            ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z", Distance = 0,
        }), "jointId");

        var result = await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint });

        Assert.Equal(DiagnosticCodes.CheckTravelInvalid, result.Error!.Code);
    }
}
