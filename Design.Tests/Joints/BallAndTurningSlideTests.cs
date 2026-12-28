using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Joints;

// ADR-0893 (row S11.2, TASK-1762): the ball and the turning slide. The numbers come from the reviewed cases JNT-01 to JNT-10 and JNT-24
// of the folder Cases, and the random turns are judged by the product of three matrices, a second way that has no quaternion.
public sealed class BallAndTurningSlideTests
{
    private const double Degree = Math.PI / 180;

    // The turn that leans by lean towards the direction towards and turns by own about its own axis (sheet step-couleur-liaisons, part 3).
    private static JointTurn Lean(double lean, double towards, double own = 0)
    {
        var (t, p, s) = (lean * Degree / 2, towards * Degree, own * Degree / 2);
        return new(Math.Cos(t) * Math.Cos(s), -Math.Sin(t) * Math.Sin(p - s), Math.Sin(t) * Math.Cos(p - s), Math.Cos(t) * Math.Sin(s));
    }

    private static JointValue Turned(JointTurn turn) => JointValue.None with { Turn = turn };

    private static JointValue Angle(double degrees, double distance = 0) => new(Math.Cos(degrees * Degree), Math.Sin(degrees * Degree), distance);

    private static (double X, double Y, double Z) At(BodyPlacement place, double x, double y, double z)
    {
        var (px, py, pz) = Placements.Apply(place, x, y, z);
        return (px, py, pz);
    }

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual, double tolerance = 1e-9)
        => Assert.True(Math.Max(Math.Abs(expected.X - actual.X), Math.Max(Math.Abs(expected.Y - actual.Y), Math.Abs(expected.Z - actual.Z))) <= tolerance, $"{expected} and {actual}");

    private static JointLimits LeanLimit(double degrees) => new(JointValue.None, JointValue.None) { TiltCos = Math.Cos(degrees * Degree), Free = JointLimits.FreeTurn };

    private static JointLimits OwnLimits(double lean, double lower, double upper) => new(Angle(lower), Angle(upper)) { TiltCos = Math.Cos(lean * Degree) };

    private static bool Inside(JointTurn turn, JointLimits limits) => JointTree.InLimits(JointRecord.Ball, Turned(turn), limits);

    [Fact]
    public void JNT_01_To_04_The_Motion_Is_The_Motion_Of_The_Cases()
    {
        Near((8.66025403784, 5, 12), At(JointTree.Motion(JointRecord.TurningSlide, Angle(30, 12)), 10, 0, 0));

        (JointTurn Turn, (double, double, double) Point, (double, double, double) Expected)[] rows =
        [
            (new(0.965925826289, 0, 0.258819045103, 0), (0, 0, 50), (25, 0, 43.3012701892)),
            (new(0.965925826289, -0.258819045103, 0, 0), (0, 0, 50), (0, 25, 43.3012701892)),
            (new(0.892399100833, -0.239117618394, 0.0990457605413, 0.369643810614), (0, 0, 50), (0, 25, 43.3012701892)),
            (new(0.892399100833, -0.239117618394, 0.0990457605413, 0.369643810614), (10, 0, 50), (7.07106781187, 31.123724357, 39.7657362833)),
            (new(1, 2, 3, 4), (0, 0, 50), (36.6666666667, 33.3333333333, 6.66666666667)),
        ];
        foreach (var (turn, point, expected) in rows)
            Near(expected, At(JointTree.Motion(JointRecord.Ball, Turned(turn)), point.Item1, point.Item2, point.Item3), 1e-8);

        // The lean and the own turn of (1, 2, 3, 4), whose length is not 1: a limit a little under is passed and a little over is not.
        var own = Math.Atan2(0.470588235294, -0.882352941176) / Degree;
        var lean = Math.Acos(0.133333333333) / Degree;
        Assert.True(Inside(new(1, 2, 3, 4), OwnLimits(lean + 1e-5, own - 1e-5, own + 1e-5)));
        Assert.False(Inside(new(1, 2, 3, 4), LeanLimit(lean - 1e-5)));
        Assert.False(Inside(new(1, 2, 3, 4), OwnLimits(lean + 1e-5, own + 1e-5, own + 1)));
        Assert.False(Inside(new(1, 2, 3, 4), OwnLimits(lean + 1e-5, own - 1, own - 1e-5)));
    }

    [Fact]
    public void JNT_05_The_Two_Centres_Of_A_Ball_Stay_Together()
    {
        static DatumFrame Frame(double x, double y, double z) => new(new DatumPoint(x, y, z), new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1));
        foreach (var turn in new[] { new JointTurn(1, 0, 0, 0), Lean(30, 0), Lean(30, 90, 45), new JointTurn(1, 2, 3, 4) })
        {
            var joint = new JointRecord(Guid.NewGuid(), JointRecord.Ball, Guid.NewGuid(), new JointConnector(null, null, Frame(2, 5, -4)), Guid.NewGuid(), new JointConnector(null, null, Frame(7, -3, 11)), Turned(turn), null) { Alignment = JointRecord.Same };
            Near((2, 5, -4), At(JointTree.Child(BodyPlacement.Identity, joint), 7, -3, 11), 1e-12);
        }
    }

    [Fact]
    public void JNT_06_The_Limit_Is_On_The_Lean_And_Not_On_The_Whole_Turn()
    {
        Assert.True(Inside(Lean(25, 0, 90), LeanLimit(30)));
        // A turn of a about x, then a turn of a about the fixed axis y.
        static JointTurn Two(double a)
        {
            var (c, s) = (Math.Cos(a * Degree / 2), Math.Sin(a * Degree / 2));
            return new(c * c, c * s, c * s, -s * s);
        }

        Assert.True(Inside(Two(20), LeanLimit(30)));
        Assert.True(Inside(Two(20), LeanLimit(27.9908907178 + 1e-6)));
        Assert.False(Inside(Two(20), LeanLimit(27.9908907178 - 1e-6)));
        Assert.False(Inside(Two(30), LeanLimit(30)));
        Assert.True(Inside(Two(30), OwnLimits(41.4096221093 + 1e-6, -8.21321070174 - 1e-6, -8.21321070174 + 1e-6)));
        Assert.False(Inside(Two(30), LeanLimit(41.4096221093 - 1e-6)));
    }

    [Fact]
    public void JNT_07_A_Value_On_Its_Limit_Is_Inside()
    {
        foreach (var towards in new double[] { 0, 37, 90, 213 })
            for (var lean = 1; lean < 180; lean++)
                Assert.True(Inside(Lean(lean, towards), LeanLimit(lean)), $"{lean} towards {towards}");
        Assert.False(Inside(Lean(30.01, 0), LeanLimit(30)));
        Assert.False(Inside(Lean(30.0001, 37), LeanLimit(30)));
        Assert.True(Inside(Lean(20, 37, 45), OwnLimits(30, -45, 45)));
        Assert.True(Inside(Lean(20, 37, -45), OwnLimits(30, -45, 45)));
        Assert.False(Inside(Lean(20, 37, 46), OwnLimits(30, -45, 45)));
        // The margin next to a lean of zero is 0.00256234512028°, and a turn upside down has no own turn.
        Assert.True(Inside(Lean(0.0025, 0), LeanLimit(0)));
        Assert.False(Inside(Lean(0.0026, 0), LeanLimit(0)));
        Assert.False(Inside(new(0, 1, 0, 0), OwnLimits(180, -179, 179)));
    }

    // The judge: M = Rz(towards) · Ry(lean) · Rz(−towards) · Rz(own), and the limits compared as angles.
    [Fact]
    public void A_Random_Turn_Agrees_With_The_Matrices_And_With_The_Angles()
    {
        var random = new Random(1762);
        var (inside, outside) = (0, 0);
        for (var i = 0; i < 2000; i++)
        {
            var (lean, towards, own, size) = (random.NextDouble() * 179, random.NextDouble() * 360, (random.NextDouble() * 358) - 179, 0.01 + (random.NextDouble() * 100));
            var unit = Lean(lean, towards, own);
            var turn = new JointTurn(unit.W * size, unit.X * size, unit.Y * size, unit.Z * size);
            var (x, y, z) = (random.NextDouble() * 50, random.NextDouble() * 50, random.NextDouble() * 50);
            static (double, double, double) AboutZ((double X, double Y, double Z) p, double a) => ((p.X * Math.Cos(a)) - (p.Y * Math.Sin(a)), (p.X * Math.Sin(a)) + (p.Y * Math.Cos(a)), p.Z);
            (double X, double Y, double Z) q = AboutZ(AboutZ((x, y, z), own * Degree), -towards * Degree);
            var (c, s) = (Math.Cos(lean * Degree), Math.Sin(lean * Degree));
            Near(AboutZ(((c * q.X) + (s * q.Z), q.Y, (c * q.Z) - (s * q.X)), towards * Degree), At(JointTree.Motion(JointRecord.Ball, Turned(turn)), x, y, z));

            var (limit, lower, width) = (random.NextDouble() * 180, (random.NextDouble() * 360) - 180, random.NextDouble() * 359);
            var after = (((own - lower) % 360) + 360) % 360;
            if (Math.Abs(lean - limit) < 1e-3 || Math.Abs(after - width) < 1e-3 || after < 1e-3 || after > 359.999)
                continue;
            var expected = lean < limit && after < width;
            Assert.Equal(expected, Inside(turn, OwnLimits(limit, lower, lower + width)));
            Assert.Equal(lean < limit, Inside(turn, LeanLimit(limit)));
            _ = expected ? inside++ : outside++;
        }

        Assert.True(inside > 200 && outside > 200, $"{inside} inside, {outside} outside");
    }

    private static async Task<CommandResult> Apply(DocumentSession session, Command command) => await session.Apply(command with { CommandId = Guid.NewGuid() });

    private static async Task<Guid> Applied(DocumentSession session, Command command, string output = "bodyId")
    {
        var result = await Apply(session, command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
    }

    private static async Task Refused(DocumentSession session, Command command, string code)
    {
        var result = await Apply(session, command);
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
    }

    private static async Task<JointRecord> Only(DocumentSession session)
        => Assert.Single((await session.Query<JointsInfo>(new GetJointsQuery())).Result!.Joints);

    private static async Task<(DocumentSession Session, Guid Joint)> Shaft(IGeometryBackend backend)
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var bush = await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 });
        var shaft = await Applied(session, new CreateCylinderCommand { Radius = 5, Height = 60 });
        var joint = await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.TurningSlide, ParentBodyId = bush, ParentFeatureId = bush, ParentElement = "+z", ChildBodyId = shaft, ChildFeatureId = shaft, ChildElement = "-z",
        }, "jointId");
        return (session, joint);
    }

    [NativeManifoldFact]
    public async Task JNT_08_One_Of_The_Two_Limits_Of_A_Turning_Slide_Can_Be_Free()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, joint) = await Shaft(backend);
        await Applied(session, new SetJointLimitsCommand { JointId = joint, LowerDistance = 0, UpperDistance = 20 });
        Assert.Equal(JointLimits.FreeTurn, (await Only(session)).Limits!.Free);
        SetJointValueCommand To(double degrees, double distance) => new() { JointId = joint, Cos = Math.Cos(degrees * Degree), Sin = Math.Sin(degrees * Degree), Distance = distance };
        await Applied(session, To(179, 20));
        await Refused(session, To(179, 20.001), "E-JOINT-LIMIT");
        await Applied(session, new SetJointLimitsCommand { JointId = joint, None = true });
        await Applied(session, To(0, 0));
        await Applied(session, new SetJointLimitsCommand { JointId = joint, LowerCos = 0, LowerSin = -1, UpperCos = 0, UpperSin = 1 });
        Assert.Equal(JointLimits.FreeTravel, (await Only(session)).Limits!.Free);
        await Applied(session, To(0, 1000));
        await Refused(session, To(91, 1000), "E-JOINT-LIMIT");
        session.Close();
    }

    [NativeManifoldFact]
    public async Task JNT_10_The_Direction_Of_A_Cup_And_Of_A_Neck_Comes_From_The_Part()
    {
        using var backend = new ManifoldGeometryBackend();
        foreach (var mouth in new[] { 1.5, 0, -1.5 })
        {
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            var block = await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 20 });
            block = await Applied(session, new TranslateCommand { BodyId = block, Dx = mouth - 10, Dy = 0, Dz = 0 });
            var hollow = await Applied(session, new CreateSphereCommand { Radius = 5.2 });
            var cup = await Applied(session, new SubtractCommand { MinuendBodyId = block, SubtrahendBodyId = hollow });
            async Task<IReadOnlyList<FaceConnector>> Faces(Guid body) => (await session.Query<ConnectorsInfo>(new GetConnectorsQuery { BodyId = body })).Result!.Faces;
            static FaceConnector Round(IReadOnlyList<FaceConnector> faces) => Assert.Single(faces, face => face.Kind == ConnectorKind.Sphere);
            var hole = Round(await Faces(cup));
            Near((1, 0, 0), (hole.Direction!.X, hole.Direction!.Y, hole.Direction!.Z));
            if (mouth != 0)
            {
                session.Close();
                continue;
            }

            var sphere = await Applied(session, new CreateSphereCommand { Radius = 5 });
            var neck = await Applied(session, new CreateCylinderCommand { Radius = 2, Height = 10 });
            neck = await Applied(session, new TranslateCommand { BodyId = neck, Dx = 0, Dy = 0, Dz = -8 });
            var ball = await Applied(session, new UnionCommand { FirstBodyId = sphere, SecondBodyId = neck });

            var faces = await Faces(ball);
            var head = Round(faces);
            Near((0, 0, -1), (head.Direction!.X, head.Direction!.Y, head.Direction!.Z));

            var add = new AddJointCommand
            {
                Kind = JointRecord.Ball,
                ParentBodyId = cup, ParentFeatureId = hole.Reference.FeatureId, ParentElement = hole.Reference.Element,
                ChildBodyId = ball, ChildFeatureId = head.Reference.FeatureId, ChildElement = head.Reference.Element,
            };
            await Refused(session, add with { Kind = JointRecord.Pivot }, "E-JOINT-CONNECTOR-INVALID");
            var id = await Applied(session, add, "jointId");
            await Refused(session, new SetJointLimitsCommand { JointId = id, LowerCos = 0, LowerSin = -1, UpperCos = 0, UpperSin = 1 }, "E-JOINT-INVALID");
            Assert.Equal(JointRecord.Same, (await Only(session)).Alignment);
            var place = await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == ball).Placement ?? BodyPlacement.Identity);
            Near((0, 0, 0), At(place, 0, 0, 0));
            Near((1, 0, 0), At(place, 0, 0, -1));

            // JNT-04 and JNT-09: the record keeps the four numbers, and a ball has three turns at its centre and no move.
            await Applied(session, new SetJointValueCommand { JointId = id, Qw = 1, Qx = 2, Qy = 3, Qz = 4 });
            Assert.Equal(new JointTurn(1, 2, 3, 4), (await Only(session)).Value.Turn);
            await Refused(session, new SetJointValueCommand { JointId = id, Qw = 0, Qx = 0, Qy = 0, Qz = 0 }, "E-JOINT-INVALID");
            var free = Assert.Single((await session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery())).Result!.Bodies, motions => motions.BodyId == ball).Motions;
            Assert.Equal(["turn", "turn", "turn"], free.Select(motion => motion.Motion));
            Assert.All(free, motion => Near((0, 0, 0), (motion.Point!.X, motion.Point.Y, motion.Point.Z)));
            var flat = faces.First(face => face.Kind == ConnectorKind.Plane).Reference;
            await RefusedElsewhere(session, id, ball, flat);
            session.Close();
        }
    }

    [NativeManifoldFact]
    public async Task JNT_09_And_24_A_Turning_Slide_Turns_And_Moves_On_One_Axis_And_Waits_In_The_Machine_Checks()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, joint) = await Shaft(backend);
        var child = (await Only(session)).ChildBodyId;
        var free = Assert.Single((await session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery())).Result!.Bodies, motions => motions.BodyId == child).Motions;
        Assert.Equal(["move", "turn"], free.Select(motion => motion.Motion).Order());
        Assert.All(free, motion => Near((0, 0, 1), (motion.Axis!.X, motion.Axis.Y, motion.Axis.Z)));
        await RefusedElsewhere(session, joint, child, new(child, "+z", null));
        session.Close();
    }

    private static async Task RefusedElsewhere(DocumentSession session, Guid joint, Guid child, DatumReference face)
    {
        var codes = new[]
        {
            (await session.Query<PosesInfo>(new CheckPosesQuery { Poses = $"{joint}:1:0" })).Error,
            (await session.Query<EnvelopeInfo>(new CheckEnvelopeQuery { BodyId = child, FeatureId = face.FeatureId, Element = face.Element, JointId = joint })).Error,
            (await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint })).Error,
            (await session.Read((document, _) => UrdfExport.Write(document))).Error,
        };
        Assert.All(codes, error => Assert.Equal("E-JOINT-KIND-UNSUPPORTED", error?.Code));
        Assert.All(codes, error => Assert.Contains(joint.ToString(), error!.Message, StringComparison.Ordinal));
    }

    // JNT-24: the new members are not written when a joint does not use them, so an old record keeps its bytes.
    [Fact]
    public void JNT_24_An_Old_Joint_Is_Written_With_No_New_Member()
        => Assert.Equal("""{"Lower":{"Cos":1,"Sin":0,"Distance":2},"Upper":{"Cos":1,"Sin":0,"Distance":9}}""", JsonSerializer.Serialize(new JointLimits(new(1, 0, 2), new(1, 0, 9))));
}
