using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Queries;

// ADR-0195 (phase K12a, TASK-0490): the travel of a pivot. ADR-0195 names this file in enforced-by. The scene: a parent box of
// 40 x 30 x 10 and a child box of 20 x 10 x 6, each with its centre at the origin, and a pivot from the face "+x" of the parent to
// the face "-z" of the child, from (1, 0) to (0, 1). The child turns about the axis x through (20, 0, 0); at the turn (c, s) its
// highest corner is at z = 10 s + 5 c, so a plate whose lower face is at z = 8 meets it where 10 s + 5 c = 8. No angle is needed.
public sealed class CheckTravelTests
{
    private static DocumentSession NewSession() => new(DesignHosting.CreateDefault(new InProcessMeshBackend()));

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    // A box with its centre at (x, y, z).
    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double x = 0, double y = 0, double z = 0)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }), "bodyId");
        if (x != 0 || y != 0 || z != 0)
            await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = y, Dz = z });
        return box;
    }

    private static AddJointCommand Joint(string kind, Guid parent, string parentFace, Guid child, string childFace) => new()
    {
        Kind = kind, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = parentFace,
        ChildBodyId = child, ChildFeatureId = child, ChildElement = childFace,
    };

    private static async Task<(DocumentSession Session, Guid Parent, Guid Child, Guid Joint)> Scene()
    {
        var session = NewSession();
        var parent = await Box(session, 40, 30, 10);
        var child = await Box(session, 20, 10, 6);
        var joint = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "+x", child, "-z") with
        {
            Cos = 1, Sin = 0, LowerCos = 1, LowerSin = 0, UpperCos = 0, UpperSin = 1,
        }), "jointId");
        return (session, parent, child, joint);
    }

    private static async Task<TravelInfo> Travel(DocumentSession session, Guid joint, double? tolerance = null)
    {
        var result = await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint, Tolerance = tolerance });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    private static async Task<string> Refused(DocumentSession session, Guid joint, double? tolerance = null)
    {
        var result = await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint, Tolerance = tolerance });
        Assert.NotNull(result.Error);
        return result.Error!.Code;
    }

    // Items 3 and 4: the travel stops at the first place found whose gap is at most the tolerance, and that place is on the side of
    // the plate before the contact: 10 s + 5 c is at most 8, and within the tolerance of 8. The radius is the distance of the far
    // corner from the axis, the square root of 125.
    [Fact]
    public async Task A_Travel_Stops_At_The_First_Contact_Within_The_Tolerance()
    {
        var (session, _, child, joint) = await Scene();
        var plate = await Box(session, 6, 60, 4, 23, 0, 10);

        var travel = await Travel(session, joint);

        Assert.False(travel.Free);
        Assert.Equal(child, travel.MovingBodyId);
        Assert.Equal(plate, travel.FixedBodyId);
        var (c, s) = (travel.Contact!.Cos, travel.Contact.Sin);
        Assert.InRange((c * c) + (s * s), 1 - 1e-12, 1 + 1e-12);
        var top = (10 * s) + (5 * c);
        Assert.InRange(top, 8 - CheckTravelQueryHandler.DefaultTolerance - 1e-9, 8 + 1e-9);
        Assert.InRange(travel.Gap!.Value, 8 - top - 1e-9, 8 - top + 1e-9);
        Assert.InRange(travel.Radius, Math.Sqrt(125) - 1e-9, Math.Sqrt(125) + 1e-9);
        Assert.Equal(CheckTravelQueryHandler.DefaultTolerance, travel.Tolerance);
        Assert.InRange(travel.Samples, 2, 200);

        // A smaller tolerance gives a contact nearer to the plate.
        var fine = await Travel(session, joint, 1e-4);
        Assert.InRange((10 * fine.Contact!.Sin) + (5 * fine.Contact.Cos), 8 - 1e-4 - 1e-9, 8 + 1e-9);
    }

    // ADR-0239 item 2 (phase P11e, TASK-0552): the plate of the test above is now the child of a loose fixed joint on the child, as
    // placed, so the pair of the child and the plate is a joint pair. Its contact at 10 s + 5 c = 8 does not stop the travel; the
    // first place where the edge of the child is inside the plate does (ADR-0616 item 7).
    [Fact]
    public async Task A_Joint_Pair_Stops_The_Travel_At_Its_First_Overlap_And_Not_At_Its_Contact()
    {
        var (session, _, child, joint) = await Scene();
        var plate = await Box(session, 6, 60, 4, 23, 0, 10);
        var loose = Output(await Applied(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = child, ParentFeatureId = child, ParentElement = "+z", ChildBodyId = plate, AsPlaced = true }), "jointId");
        await Applied(session, new SetJointStateCommand { JointId = loose, State = JointRecord.Loose });

        var travel = await Travel(session, joint);

        Assert.False(travel.Free);
        Assert.Equal((child, plate, 0.0), (travel.MovingBodyId!.Value, travel.FixedBodyId!.Value, travel.Gap!.Value));
        var top = (10 * travel.Contact!.Sin) + (5 * travel.Contact.Cos);
        Assert.InRange(top, 8 - 1e-9, 8 + CheckTravelQueryHandler.DefaultTolerance);
    }

    // ADR-0206 item 6 (phase K24, TASK-0493): each sample counts its tests as they run. With a limit of one test, the first sample
    // passes the limit and the travel is refused with E-CHECK-WORK-LIMIT; with the limit of one check, the same travel has its
    // contact.
    [Fact]
    public async Task A_Sample_Whose_Tests_Pass_The_Limit_Refuses_The_Travel()
    {
        var (session, _, _, joint) = await Scene();
        await Box(session, 6, 60, 4, 23, 0, 10);

        var refused = await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint, WorkLimit = 1 });
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, refused.Error?.Code);
        Assert.Contains("limit of 1 tests", refused.Error!.Message, StringComparison.Ordinal);
        Assert.False((await Travel(session, joint)).Free);
    }

    // Item 2: the child touches its parent at each turn. ADR-0239 item 2 (phase P11e, TASK-0552): the contact of a joint pair does not
    // stop the travel, so a travel with no other body near is free, from the lower to the upper limit. ADR-0619 item 5: the
    // two bodies of the joint touch, so their exact overlap is tested at each millimetre of the way.
    [Fact]
    public async Task The_Contact_Of_The_Joint_Pair_Does_Not_Stop_The_Travel_And_A_Travel_With_No_Obstacle_Is_Free()
    {
        var (session, _, _, joint) = await Scene();
        await Box(session, 6, 60, 4, 23, 0, 100);

        var travel = await Travel(session, joint);

        Assert.True(travel.Free);
        Assert.Null(travel.Contact);
        Assert.InRange(travel.Samples, 19, 100);
        Assert.Null(travel.VerifiedTo);
        Assert.Equal(new JointValue(1, 0, 0), travel.Lower);
        Assert.Equal(new JointValue(0, 1, 0), travel.Upper);
    }

    // A pivot on the scene of small boxes: a parent of 2 x 2 x 2 and a child of 2 x 1 x 1, whose far corner turns at a radius of √1.25.
    // The value of the pivot is its lower limit.
    private static async Task<TravelInfo> SmallTravel(double lowerCos, double lowerSin, double upperCos, double upperSin, bool obstacle = false)
    {
        var session = NewSession();
        var parent = await Box(session, 2, 2, 2);
        var child = await Box(session, 2, 1, 1);
        var joint = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "+x", child, "-z") with
        {
            Cos = lowerCos, Sin = lowerSin, LowerCos = lowerCos, LowerSin = lowerSin, UpperCos = upperCos, UpperSin = upperSin,
        }), "jointId");
        if (obstacle)
            await Box(session, 0.1, 0.1, 0.1, 1.5, 0.76, 0.76);
        return await Travel(session, joint);
    }

    // Finding E259 of the third codebase review of 2026-11-28 (TASK-0498): the limits (-1, 3) and (-7, 21) are one direction with two
    // lengths, so the travel is the lower limit only: one sample. Before TASK-0498 the doubles of the rest rounded to a turn just below
    // a whole turn, and the travel turned near 360 degrees.
    [Fact]
    public async Task Limits_Of_One_Direction_Have_One_Sample()
    {
        var travel = await SmallTravel(-1, 3, -7, 21);
        Assert.Equal((true, 1), (travel.Free, travel.Samples));
    }

    // A travel from (1, 0) to (0, -1) turns three quarters of a turn, and not one quarter back. A small box at 45 degrees is in the way of the
    // corners in the first quarter. The one quarter back does not meet it.
    [Fact]
    public async Task A_Travel_Crosses_A_Half_Turn()
    {
        var travel = await SmallTravel(1, 0, 0, -1);
        Assert.True(travel.Free);

        var stopped = await SmallTravel(1, 0, 0, -1, obstacle: true);
        Assert.False(stopped.Free);
        Assert.True(stopped.Contact is { Cos: > 0.5, Sin: > 0.1 });
        Assert.True((await SmallTravel(0, -1, 1, 0, obstacle: true)).Free);
    }

    // Finding E264 of the codebase review of 2026-11-29 (TASK-0502): the upper limit (1.9999999999999998, -5) is a very small turn
    // clockwise of the lower limit (2, -5), so in exact numbers the travel is a turn just below a whole turn. A corner of the child is
    // at y = 10 c - 5 s, which is 8.36 at the lower limit, and it turns to a block whose face is at y = 9. Before TASK-0502 the
    // doubles of the rest rounded to no turn, and the travel was free after one sample.
    [Fact]
    public async Task A_Travel_Just_Below_A_Whole_Turn_Meets_A_Body()
    {
        var session = NewSession();
        var parent = await Box(session, 40, 30, 10);
        var child = await Box(session, 20, 10, 6);
        var joint = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "+x", child, "-z") with
        {
            Cos = 2, Sin = -5, LowerCos = 2, LowerSin = -5, UpperCos = 1.9999999999999998, UpperSin = -5,
        }), "jointId");
        await Box(session, 6, 2, 6, 23, 10, -7);

        var travel = await Travel(session, joint, 0.1);

        Assert.False(travel.Free);
        Assert.InRange((10 * travel.Contact!.Cos) - (5 * travel.Contact.Sin), 8.9 - 1e-9, 9 + 1e-9);
    }

    // Item 3: a body that overlaps a turning body at the lower limit is a contact at the lower limit, with the gap 0.
    [Fact]
    public async Task An_Overlap_At_The_Lower_Limit_Is_A_Contact_There()
    {
        var (session, _, _, joint) = await Scene();
        await Box(session, 2, 2, 2, 23, 0, 0);

        var travel = await Travel(session, joint);

        Assert.False(travel.Free);
        Assert.Equal(new JointValue(1, 0, 0), travel.Contact);
        Assert.Equal(0, travel.Gap);
        Assert.Equal(1, travel.Samples);
    }

    // ADR-0619 item 1 (row B5.11, TASK-1637): a pin of 8 mm completely inside a knuckle with no hole. No face of the one meets a face of the other at any
    // turn, so the cells alone would say free. The exact overlap at the lower limit says that the start is not free.
    [NativeManifoldFact]
    public async Task A_Pin_Inside_A_Knuckle_With_No_Hole_Is_A_Contact_At_The_Start()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var pin = Output(await Applied(session, new CreateCylinderCommand { Radius = 4, Height = 10 }), "bodyId");
        var knuckle = await Box(session, 20, 20, 20);
        var joint = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Pivot, ParentBodyId = pin, ParentFeatureId = pin, ParentElement = "+z", ChildBodyId = knuckle, AsPlaced = true,
            LowerCos = 1, LowerSin = 0, UpperCos = 0, UpperSin = 1,
        }), "jointId");

        var travel = await Travel(session, joint);

        Assert.Equal((false, new JointValue(1, 0, 0), knuckle, pin), (travel.Free, travel.Contact!, travel.MovingBodyId!.Value, travel.FixedBodyId!.Value));
    }

    // ADR-0619 item 7: a limit of the cells or of the distances gives no word on the travel. The answer says up to which value the travel is proved, and with
    // more cells that value is further. The block is between the start and the end of the corners of the child, 0.05 mm from it at each limit.
    [Theory]
    [InlineData(10, 1_000_000)]
    [InlineData(100_000, 500)]
    public async Task A_Travel_Above_A_Limit_Is_Not_Verified(int cells, int distances)
    {
        var (session, _, _, joint) = await Scene();
        await Box(session, 6, 4.65, 4.65, 23, -7.375, 7.375);
        Assert.True((await Travel(session, joint)).Free);

        var travel = (await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint, CellLimit = cells, DistanceLimit = distances })).Result!;

        Assert.Null(travel.Free);
        Assert.Null(travel.Contact);
        Assert.InRange(travel.VerifiedTo!.Sin, 0.001, 0.999);
        var less = (await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint, CellLimit = 1 })).Result!;
        Assert.InRange(less.VerifiedTo!.Sin, 0, travel.VerifiedTo.Sin);
    }

    // ADR-0619 item 5: a child that lies on a plate at a limit of the joint, as a closed lid on its box, may touch it there. It goes away from the plate at
    // once, so the travel is free. The same plate 0.01 mm higher overlaps the child there.
    [Theory]
    [InlineData(-7, true)]
    [InlineData(-6.99, false)]
    public async Task A_Child_That_Lies_On_A_Plate_At_The_Start_Is_Free_When_It_Goes_Up(double z, bool free)
    {
        var (session, _, _, joint) = await Scene();
        await Box(session, 6, 4, 4, 23, 8, z);

        var travel = await Travel(session, joint);

        Assert.Equal((free, free ? null : new JointValue(1, 0, 0)), (travel.Free!.Value, travel.Contact));
    }

    // ADR-0619 item 5: the touch at a limit is permitted only until the bodies go apart. The block starts 0.0056 mm beside a corner of the child, and that corner
    // goes away. The next corner of the child, at the same radius √125, comes to the same place after a turn whose cosine is -0.6. That is a contact.
    [Fact]
    public async Task A_Second_Touch_After_A_Rest_At_The_Start_Is_A_Contact()
    {
        var session = NewSession();
        var parent = await Box(session, 40, 30, 10);
        var child = await Box(session, 20, 10, 6);
        var joint = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "+x", child, "-z") with
        {
            Cos = 1, Sin = 0, LowerCos = 1, LowerSin = 0, UpperCos = -4, UpperSin = 3,
        }), "jointId");
        await Box(session, 6, 4, 4, 23, 12.0056, -7);

        var travel = await Travel(session, joint);

        Assert.False(travel.Free);
        Assert.InRange(travel.Contact!.Cos, -0.602, -0.598);
        Assert.InRange(travel.Gap!.Value, 0.004, 0.01);
    }

    // Item 2: each body under the child through a tight joint turns too, and the contact names it. A box of 4 on the face "+x" of the
    // child has its far corner at a radius of √200 and at z = 14 s + 2 c. The lower face of a bar is at z = 2.5, and the bar starts at
    // y = 12, beyond the radius of the child, √125: only the box can meet it.
    [Fact]
    public async Task A_Body_Under_The_Child_Turns_With_It_And_Is_Named()
    {
        var (session, _, child, joint) = await Scene();
        var end = await Box(session, 4, 4, 4);
        await Applied(session, Joint(JointRecord.Fixed, child, "+x", end, "-z"));
        var bar = await Box(session, 6, 2, 2, 23, 13, 3.5);

        var travel = await Travel(session, joint, 0.1);

        Assert.Equal((false, end, bar), (travel.Free, travel.MovingBodyId!.Value, travel.FixedBodyId!.Value));
        Assert.InRange((14 * travel.Contact!.Sin) + (2 * travel.Contact.Cos), 2.4 - 1e-9, 2.5 + 1e-9);
        Assert.InRange(travel.Radius, Math.Sqrt(200) - 1e-9, Math.Sqrt(200) + 1e-9);
    }

    // Items 1, 3 and 5: a travel needs a pivot with limits and a finite tolerance above zero.
    [Fact]
    public async Task A_Travel_Needs_A_Pivot_With_Limits_And_A_Tolerance_Above_Zero()
    {
        var (session, parent, _, joint) = await Scene();
        var other = await Box(session, 8, 8, 8);
        var fixedJoint = Output(await Applied(session, Joint(JointRecord.Fixed, parent, "+y", other, "-z")), "jointId");
        var third = await Box(session, 8, 8, 8);
        var free = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "-y", third, "-z") with { Cos = 1, Sin = 0 }), "jointId");

        Assert.Equal(DiagnosticCodes.CheckTravelInvalid, await Refused(session, fixedJoint));
        Assert.Equal(DiagnosticCodes.CheckTravelInvalid, await Refused(session, free));
        Assert.Equal(DiagnosticCodes.CheckTravelInvalid, await Refused(session, joint, 0));
        Assert.Equal(DiagnosticCodes.CheckTravelInvalid, await Refused(session, joint, -1));
        Assert.Equal(DiagnosticCodes.CheckTravelInvalid, await Refused(session, joint, double.NaN));
        Assert.Equal(DiagnosticCodes.JointNotFound, await Refused(session, Guid.NewGuid()));
    }

    // Item 1: the query changes nothing: the log and the bodies are the same after a travel.
    [Fact]
    public async Task A_Travel_Changes_Nothing()
    {
        var (session, _, _, joint) = await Scene();
        await Box(session, 6, 60, 4, 23, 0, 10);
        var before = await session.Read((document, _) => (document.Version, document.Bodies.OrderBy(body => body.Handle.Id).ToList()));

        await Travel(session, joint);

        var after = await session.Read((document, _) => (document.Version, document.Bodies.OrderBy(body => body.Handle.Id).ToList()));
        Assert.Equal(before.Version, after.Version);
        Assert.Equal(before.Item2, after.Item2);
    }

    // ADR-0619 item 5: two bodies with faces in the same planes overlap with no faces that cross deep, so the exact overlap finds the contact. The bodies are
    // boxes as least and most along x, y and z, and the pivot turns the first about +y through the origin. In the order: a lid that turns 0.7 mm into its box,
    // of a joint and of no joint; a block that turns from outside into a box and ends inside it; and a plate that rubs on another one for a part of the way.
    [Theory]
    [InlineData(new double[] { 0, 100, -20, 20, 0, 3 }, new double[] { 0, 100, -20, 20, -20, 0 }, true, 0.4, 0, 0.001)]
    [InlineData(new double[] { 0, 100, -20, 20, 0, 3 }, new double[] { 0, 100, -20, 20, -20, 0 }, false, 0.4, 0, 0)]
    [InlineData(new double[] { 30, 40, -10, 10, -5, 5 }, new double[] { 10, 60, -10, 10, -60, -20 }, false, 60, 22.603, 22.609)]
    [InlineData(new double[] { 5, 20, 3, 6, -4, 4 }, new double[] { 3, 20, 0, 3, -4, 4 }, false, 170, 0, 0)]
    public async Task Two_Bodies_With_Faces_In_One_Plane_Have_Their_Contact(double[] turning, double[] fixedBody, bool joint, double upper, double least, double most)
    {
        var session = NewSession();
        Task<Guid> Made(double[] b) => Box(session, b[1] - b[0], b[3] - b[2], b[5] - b[4], (b[0] + b[1]) / 2, (b[2] + b[3]) / 2, (b[4] + b[5]) / 2);

        var (child, still) = (await Made(turning), await Made(fixedBody));

        // The axis in the frame of the parent, which has its zero at the centre of its box.
        var parent = joint ? still : await Made([-1, 1, 60, 62, -1, 1]);
        var (x, y, z) = joint ? ((fixedBody[0] + fixedBody[1]) / 2, (fixedBody[2] + fixedBody[3]) / 2, (fixedBody[4] + fixedBody[5]) / 2) : (0, 61, 0);
        var (sine, cosine) = Math.SinCos(upper * Math.PI / 180);
        var id = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Pivot, ParentBodyId = parent, ParentMesh = "frame", ParentX1 = -x, ParentY1 = -y, ParentZ1 = -z, ParentX2 = 0, ParentY2 = 1,
            ParentZ2 = 0, ParentX3 = 1, ParentY3 = 0, ParentZ3 = 0, ChildBodyId = child, AsPlaced = true, LowerCos = 1, LowerSin = 0, UpperCos = cosine, UpperSin = sine,
        }), "jointId");

        var travel = await Travel(session, id);

        Assert.Equal((false, still), (travel.Free, travel.FixedBodyId!.Value));
        Assert.InRange(Math.Atan2(travel.Contact!.Sin, travel.Contact.Cos) * 180 / Math.PI, least, most);
        Assert.Null(travel.VerifiedTo);
    }
}
