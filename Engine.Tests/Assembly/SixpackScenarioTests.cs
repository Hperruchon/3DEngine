using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;
using Engine.Core.Export;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Engine.Tests.Assembly;

// Row R37 (ADR-0216, TASK-0525): the SIXpack from start to end. The arrangement comes from the holes and the pockets of the
// STEP files of the owner, and the owner confirmed its picture on 2026-12-06 (ADR-0216 item 1). Each number is in millimetres,
// in the frame of the STL file of each part; the y axis of Body.stl is up, and its x axis points to the front.
//
// - The body plate is from y -7.5 to y -1.5. Each hip servo stands upside down in a notch of 23.0 x 12.5 mm at the edge of the
//   plate, with its tabs on the top of the plate and its shaft down. The shaft is 5.15 mm from the middle of the two tab holes,
//   toward the second hole of the pair. The horn is at y -11.
// - The base of the U bracket (LegUPart) is on the hip horn: the face x 34 of the bracket, about its point (34, 15.25, 0). The
//   x axis of the bracket is up, its y axis is the knee axis, and its z axis points out of the body.
// - The U bracket holds the knee servo of LegOuterPart between its two arms: the pin of LegOuterPart is in the hole of the
//   first arm, and the horn is on the inner face of the second arm, at y 31 of the bracket. So y of LegOuterPart is y of the
//   bracket less 17.5. At the zero of the knee, the blade (the -x axis of LegOuterPart) points out and 60 degrees down.
// - The servos are boxes of 23.0 x 22.7 x 12.5 mm (ADR-0216 item 2): the pocket in plan, and an estimated height.
internal static class Sixpack
{
    public const double ServoLength = 23.0;
    public const double ServoHeight = 22.7;
    public const double ServoWidth = 12.5;
    public const double Shaft = 5.15;
    public const double HornY = -11;
    public const double KneeDown = 60;

    // The two tab holes (x, z) of each hip on the plate, in the order of the legs of the firmware (ADR-0216 item 3): leg k has
    // the step channel 2k and the lift channel 2k + 1. The firmware adds its correction korr to the hips 0, 1, 4 and 5 and not to
    // 2 and 3, so legs 2 and 3 are the middle legs. It mirrors the step channels 2, 6 and 10, so legs 1, 3 and 5 are on one side
    // (here -z) and legs 0, 2 and 4 on the other. Each tripod of the walk has the two end legs of one side and the middle leg of
    // the other side: legs 0, 3 and 4, then legs 1, 2 and 5.
    public static readonly ((double X, double Z) A, (double X, double Z) B, string Name)[] Hips =
    [
        ((35.283, 37.851), (61.406, 28.343), "front +z"),
        ((35.283, -37.851), (61.406, -28.343), "front -z"),
        ((-8.834, 38.836), (18.966, 38.836), "middle +z"),
        ((-8.834, -38.836), (18.966, -38.836), "middle -z"),
        ((-34.783, 36.266), (-61.636, 29.071), "rear +z"),
        ((-34.783, -36.266), (-61.636, -29.071), "rear -z"),
    ];

    public sealed record Leg(int Index, string Name, (double X, double Z) Middle, (double X, double Z) Along, (double X, double Z) Out, (double X, double Z) Shaft);

    public static Leg Of(int index)
    {
        var (a, b, name) = Hips[index];
        var middle = ((a.X + b.X) / 2, (a.Z + b.Z) / 2);
        var length = Math.Sqrt(((b.X - a.X) * (b.X - a.X)) + ((b.Z - a.Z) * (b.Z - a.Z)));
        var along = ((b.X - a.X) / length, (b.Z - a.Z) / length);
        // The normal of the edge of the plate that points away from the centre of the body.
        var normal = (-along.Item2, along.Item1);
        if ((normal.Item1 * middle.Item1) + (normal.Item2 * middle.Item2) < 0)
            normal = (-normal.Item1, -normal.Item2);
        return new Leg(index, name, middle, along, normal, (middle.Item1 + (Shaft * along.Item1), middle.Item2 + (Shaft * along.Item2)));
    }

    // The nine numbers of a connector in the mode "frame": the origin, the direction of the normal and a point for U.
    public static double[] Frame((double X, double Y, double Z) origin, (double X, double Y, double Z) normal, (double X, double Y, double Z) u)
        => [origin.X, origin.Y, origin.Z, normal.X, normal.Y, normal.Z, origin.X + u.X, origin.Y + u.Y, origin.Z + u.Z];

    // The hip pivot: on Body at the horn, with the normal down and U out of the body; on LegUPart at the boss, with the normal up
    // the bracket (+x) and U = +z. The flip of ADR-0193 item 3 keeps U and makes the two normals opposite.
    public static double[] HipOnBody(Leg leg) => Frame((leg.Shaft.X, HornY, leg.Shaft.Z), (0, -1, 0), (leg.Out.X, 0, leg.Out.Z));

    public static readonly double[] HipOnBracket = Frame((34, 15.25, 0), (1, 0, 0), (0, 0, 1));

    // The knee pivot: on LegUPart at the inner face of the second arm, with the normal -y and U along the stub of LegOuterPart
    // (+x of LegOuterPart), which is up and in at the zero of the knee; on LegOuterPart at the top of the horn, with the normal +y.
    public static double[] KneeOnBracket()
    {
        var down = KneeDown * Math.PI / 180;
        return Frame((0, 31, 0), (0, -1, 0), (Math.Sin(down), 0, -Math.Cos(down)));
    }

    public static readonly double[] KneeOnLeg = Frame((0, 13.5, 0), (0, 1, 0), (1, 0, 0));

    // A servo box is the child of a fixed joint on its face -y. The box is centred at its origin (ADR-0057), so the face -y has
    // the centre (0, -ServoHeight / 2, 0), the normal -y and U = +x (ADR-0193 item 2). The parent frame puts the box with its x
    // along the length of the pocket and its y up from the bottom of the servo.
    public static double[] HipServoOnBody(Leg leg)
        => Frame((leg.Middle.X, -5.8, leg.Middle.Z), (0, 1, 0), (leg.Along.X, 0, leg.Along.Z));

    public static readonly double[] KneeServoOnLeg = Frame((-5.15, -16, 0.25), (0, 1, 0), (1, 0, 0));

    // The tip of the blade of LegOuterPart, in the frame of its file.
    public static readonly (double X, double Y, double Z) Foot = (-59, -2.65, 0);

    // The Body is turned by +90 degrees about x, so that its y axis is the z axis of the Document (the z axis is up in the
    // window). The quaternion (1, 1, 0, 0) is that turn times a number, and the engine divides by the sum of the squares. The
    // caps have their y and z axes as the z and -y axes of the body, so they are turned by 180 degrees about x.
    public static readonly BodyPlacement Upright = new(1, 1, 0, 0, 0, 0, 0);
    public static readonly BodyPlacement CapTurn = new(0, 1, 0, 0, 0, 0, 0);

    // The walk forward of SIXpackAccesPoint.ino (ADR-0216 item 3): four steps, a step of 40 degrees and a lift of 40 degrees.
    // Each pose gives the step angle and the lift angle of each leg in degrees, as the firmware sets them. Pose 0 is the middle
    // height with no step.
    public const double StepLength = 40;
    // A positive turn of the knee turns the blade down and in, so the lift that raises the foot is a turn of -40 degrees.
    public const double Lift = -40;

    // A positive step of the firmware moves the foot to the front. The hip axis points down, so a positive turn moves the foot of
    // a leg on the side +z to the back; that leg takes the opposite turn.
    public static double HipAngle(int leg, double step) => Of(leg).Shaft.Z > 0 ? -step : step;

    public static readonly int[] FirstTripod = [0, 3, 4];
    public static readonly int[] SecondTripod = [1, 2, 5];

    public static IReadOnlyList<(string Name, double[] Step, double[] Lift)> Walk()
    {
        double[] Values(int[] legs, double value, double other)
            => [.. Enumerable.Range(0, 6).Select(leg => legs.Contains(leg) ? value : other)];
        return
        [
            ("pose 0: the middle height", Values(FirstTripod, 0, 0), Values(FirstTripod, 0, 0)),
            ("step 1: legs 0, 3 and 4 lift and step forward", Values(FirstTripod, StepLength, 0), Values(FirstTripod, Lift, 0)),
            ("step 2: legs 0, 3 and 4 down, legs 1, 2 and 5 back", Values(SecondTripod, -StepLength, 0), Values(FirstTripod, 0, 0)),
            ("step 3: legs 1, 2 and 5 lift and step forward", Values(SecondTripod, StepLength, 0), Values(SecondTripod, Lift, 0)),
            ("step 4: legs 1, 2 and 5 down, legs 0, 3 and 4 back", Values(FirstTripod, -StepLength, 0), Values(SecondTripod, 0, 0)),
        ];
    }
}

// The tests of the arrangement with no file: they run each time, in continuous integration too.
public sealed class SixpackArrangementTests
{
    private static JointRecord Pivot(double[] parent, double[] child, double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return new JointRecord(Guid.Empty, JointRecord.Pivot, Guid.Empty, Connector(parent), Guid.Empty, Connector(child), new JointValue(Math.Cos(radians), Math.Sin(radians), 0), null);
    }

    private static JointRecord Fixed(double[] parent, DatumFrame child)
        => new(Guid.Empty, JointRecord.Fixed, Guid.Empty, Connector(parent), Guid.Empty, new JointConnector(null, null, child), new JointValue(1, 0, 0), null);

    private static JointConnector Connector(double[] p)
        => new(null, null, JointTree.MeshFrame((p[0], p[1], p[2]), (p[3], p[4], p[5]), (p[6], p[7], p[8]))!);

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual, double close = 1e-9)
        => Assert.True(
            Math.Abs(actual.X - expected.X) < close && Math.Abs(actual.Y - expected.Y) < close && Math.Abs(actual.Z - expected.Z) < close,
            $"Expected {expected}, got {actual}.");

    private static (BodyPlacement Bracket, BodyPlacement Leg) Chain(Sixpack.Leg leg, double hip, double knee)
    {
        var bracket = JointTree.Child(BodyPlacement.Identity, Pivot(Sixpack.HipOnBody(leg), Sixpack.HipOnBracket, hip));
        return (bracket, JointTree.Child(bracket, Pivot(Sixpack.KneeOnBracket(), Sixpack.KneeOnLeg, knee)));
    }

    // ADR-0216 item 1: the joints at zero put each part where the confirmed picture has it. The shafts of the front legs are on
    // the pins of the caps, the boss of the bracket is on the horn, the knee axis is 34 mm below the horn, and the blade points
    // out and 60 degrees down.
    [Fact]
    public void The_Joints_At_Zero_Give_The_Confirmed_Arrangement()
    {
        Assert.True(Math.Abs(Sixpack.Of(0).Shaft.X - 53.184) < 0.01 && Math.Abs(Sixpack.Of(0).Shaft.Z - 31.336) < 0.01, $"{Sixpack.Of(0).Shaft}");
        for (var index = 0; index < 6; index++)
        {
            var leg = Sixpack.Of(index);
            var (bracket, part) = Chain(leg, 0, 0);
            Near((leg.Shaft.X, Sixpack.HornY, leg.Shaft.Z), Placements.Apply(bracket, 34, 15.25, 0));
            Near((0, 1, 0), Placements.Direction(bracket, 1, 0, 0));
            Near((leg.Out.X, 0, leg.Out.Z), Placements.Direction(bracket, 0, 0, 1));
            var knee = (leg.Shaft.X, Sixpack.HornY - 34, leg.Shaft.Z);
            Near(knee, Placements.Apply(bracket, 0, 15.25, 0));
            Near(Placements.Apply(bracket, 0, 31, 0), Placements.Apply(part, 0, 13.5, 0));
            Near(Placements.Direction(bracket, 0, 1, 0), Placements.Direction(part, 0, 1, 0));
            var blade = Placements.Direction(part, -1, 0, 0);
            Near((leg.Out.X * 0.5, -Math.Sqrt(3) / 2, leg.Out.Z * 0.5), blade);
        }
    }

    // ADR-0216 item 3: a lift raises the foot of each leg, and a positive step of the firmware moves the foot of each leg to the
    // front (+x) with no change of its height. The foot of a front leg is about 30 mm from its shaft on a diagonal, so a step of
    // 40 degrees moves it about 15 mm along x.
    [Fact]
    public void A_Lift_Raises_The_Foot_And_A_Step_Moves_It_To_The_Front()
    {
        for (var index = 0; index < 6; index++)
        {
            var leg = Sixpack.Of(index);
            var (x, y, z) = Sixpack.Foot;
            var rest = Placements.Apply(Chain(leg, 0, 0).Leg, x, y, z);
            var lifted = Placements.Apply(Chain(leg, 0, Sixpack.Lift).Leg, x, y, z);
            var stepped = Placements.Apply(Chain(leg, Sixpack.HipAngle(index, Sixpack.StepLength), 0).Leg, x, y, z);
            Assert.True(lifted.Y > rest.Y + 20, $"leg {index}: {rest} -> {lifted}");
            Assert.True(Math.Abs(stepped.Y - rest.Y) < 1e-9, $"leg {index}: {rest} -> {stepped}");
            Assert.True(stepped.X > rest.X + 10, $"leg {index}: {rest} -> {stepped}");
        }
    }

    // ADR-0216 item 2: the fixed joint of each servo box puts the box in its pocket: the hip box has its bottom on the hip notch at
    // y -5.8 and its middle on the middle of the tab holes; the knee box fills the pocket of LegOuterPart from y -16.
    [Fact]
    public void Each_Servo_Box_Is_In_Its_Pocket()
    {
        var face = JointTree.FaceFrame(new DatumPoint(0, -Sixpack.ServoHeight / 2, 0), new DatumAxis(0, -1, 0));
        var leg = Sixpack.Of(5);
        var hip = JointTree.Child(BodyPlacement.Identity, Fixed(Sixpack.HipServoOnBody(leg), face));
        Near((leg.Middle.X, -5.8 + (Sixpack.ServoHeight / 2), leg.Middle.Z), Placements.Apply(hip, 0, 0, 0));
        Near((leg.Along.X, 0, leg.Along.Z), Placements.Direction(hip, 1, 0, 0));
        Near((0, 1, 0), Placements.Direction(hip, 0, 1, 0));

        var knee = JointTree.Child(BodyPlacement.Identity, Fixed(Sixpack.KneeServoOnLeg, face));
        Near((-5.15, -16 + (Sixpack.ServoHeight / 2), 0.25), Placements.Apply(knee, 0, 0, 0));
        Near((1, 0, 0), Placements.Direction(knee, 1, 0, 0));
        Near((0, 0, 1), Placements.Direction(knee, 0, 0, 1));
    }

    // ADR-0216 item 3: the walk has five poses; in each step one tripod moves, a tripod has the two end legs of one side and the
    // middle leg of the other side, and legs 2 and 3 are the middle legs.
    [Fact]
    public void The_Walk_Is_The_Tripod_Walk_Of_The_Firmware()
    {
        var walk = Sixpack.Walk();
        Assert.Equal(5, walk.Count);
        Assert.All(walk[0].Step.Concat(walk[0].Lift), value => Assert.Equal(0, value));
        Assert.Equal([40, 0, 0, 40, 40, 0], walk[1].Step);
        Assert.Equal([-40, 0, 0, -40, -40, 0], walk[1].Lift);
        Assert.Equal([0, -40, -40, 0, 0, -40], walk[2].Step);
        Assert.Equal([0, 0, 0, 0, 0, 0], walk[2].Lift);
        Assert.Equal([0, 40, 40, 0, 0, 40], walk[3].Step);
        Assert.Equal([0, -40, -40, 0, 0, -40], walk[3].Lift);
        Assert.Equal([-40, 0, 0, -40, -40, 0], walk[4].Step);
        Assert.Equal(["middle +z", "middle -z"], new[] { 2, 3 }.Select(leg => Sixpack.Hips[leg].Name));
        Assert.Equal([true, false, true, false, true, false], Enumerable.Range(0, 6).Select(leg => Sixpack.Of(leg).Shaft.Z > 0));
        foreach (var tripod in new[] { Sixpack.FirstTripod, Sixpack.SecondTripod })
        {
            var sides = tripod.Select(leg => Sixpack.Of(leg).Shaft.Z > 0).ToList();
            var middle = tripod.Single(leg => Sixpack.Hips[leg].Name.StartsWith("middle", StringComparison.Ordinal));
            Assert.Equal(2, sides.Count(side => side != (Sixpack.Of(middle).Shaft.Z > 0)));
        }
    }
}

// The scenario with the files of the owner (ADR-0207 item 2): it skips when the setting ENGINE_ROBOT_FILES names no folder with
// the folder SIXpack. The build uses commands only; the check, the proposal and the export use the routes of the surface; the
// test accepts each proposal as the person does in the window. When the setting ENGINE_ROBOT_EXPORT names a folder, the test
// writes the URDF file and its meshes there, for a run of MuJoCo by the owner (ADR-0216 item 6).
public sealed class SixpackScenarioTests(ITestOutputHelper output)
{
    public const string ExportSetting = "ENGINE_ROBOT_EXPORT";

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static AddJointCommand MeshJoint(string kind, Guid parent, double[] p, Guid child, double[] c) => new()
    {
        Kind = kind,
        ParentBodyId = parent,
        ParentMesh = "frame",
        ParentX1 = p[0], ParentY1 = p[1], ParentZ1 = p[2], ParentX2 = p[3], ParentY2 = p[4], ParentZ2 = p[5], ParentX3 = p[6], ParentY3 = p[7], ParentZ3 = p[8],
        ChildBodyId = child,
        ChildMesh = "frame",
        ChildX1 = c[0], ChildY1 = c[1], ChildZ1 = c[2], ChildX2 = c[3], ChildY2 = c[4], ChildZ2 = c[5], ChildX3 = c[6], ChildY3 = c[7], ChildZ3 = c[8],
    };

    private static AddJointCommand ServoJoint(Guid parent, double[] p, Guid servo) => new()
    {
        Kind = JointRecord.Fixed,
        ParentBodyId = parent,
        ParentMesh = "frame",
        ParentX1 = p[0], ParentY1 = p[1], ParentZ1 = p[2], ParentX2 = p[3], ParentY2 = p[4], ParentZ2 = p[5], ParentX3 = p[6], ParentY3 = p[7], ParentZ3 = p[8],
        ChildBodyId = servo,
        ChildFeatureId = servo,
        ChildElement = "-y",
    };

    internal sealed record Robot(Guid Body, Guid[] Others, Guid[] Brackets, Guid[] Legs, Guid[] HipServos, Guid[] KneeServos)
    {
        public IEnumerable<Guid> All => [Body, .. Others, .. Brackets, .. Legs, .. HipServos, .. KneeServos];
    }

    internal static async Task<Robot> Build(DocumentSession session, AssetBytes assets, string folder)
    {
        async Task<Guid> Import(string name)
        {
            var bytes = await File.ReadAllBytesAsync(Path.Combine(folder, name + ".stl"));
            return Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(bytes), BodyName = name }), "bodyId");
        }

        async Task<Guid> Servo()
        {
            var id = Output(await Applied(session, new CreateBoxCommand { SizeX = Sixpack.ServoLength, SizeY = Sixpack.ServoHeight, SizeZ = Sixpack.ServoWidth }), "bodyId");
            await Applied(session, new SetBodyRoleCommand { BodyId = id, Role = BodyRecord.Context });
            return id;
        }

        async Task Place(Guid id, BodyPlacement p)
            => await Applied(session, new PlaceBodyCommand { BodyId = id, Qw = p.Qw, Qx = p.Qx, Qy = p.Qy, Qz = p.Qz, Dx = p.Dx, Dy = p.Dy, Dz = p.Dz });

        var body = await Import("Body");
        await Place(body, Sixpack.Upright);
        var lid = await Import("Lid");
        await Place(lid, Sixpack.Upright);
        var capLeft = await Import("CapLeft");
        await Place(capLeft, Sixpack.CapTurn);
        var capRight = await Import("CapRight");
        await Place(capRight, Sixpack.CapTurn);

        var (brackets, legs, hipServos, kneeServos) = (new Guid[6], new Guid[6], new Guid[6], new Guid[6]);
        for (var index = 0; index < 6; index++)
        {
            var leg = Sixpack.Of(index);
            brackets[index] = await Import("LegUPart");
            legs[index] = await Import("LegOuterPart");
            await Applied(session, MeshJoint(JointRecord.Pivot, body, Sixpack.HipOnBody(leg), brackets[index], Sixpack.HipOnBracket) with { Cos = 1, Sin = 0 });
            await Applied(session, MeshJoint(JointRecord.Pivot, brackets[index], Sixpack.KneeOnBracket(), legs[index], Sixpack.KneeOnLeg) with { Cos = 1, Sin = 0 });
            hipServos[index] = await Servo();
            await Applied(session, ServoJoint(body, Sixpack.HipServoOnBody(leg), hipServos[index]));
            kneeServos[index] = await Servo();
            await Applied(session, ServoJoint(legs[index], Sixpack.KneeServoOnLeg, kneeServos[index]));
        }

        return new Robot(body, [lid, capLeft, capRight], brackets, legs, hipServos, kneeServos);
    }

    // The joint that holds a body, from the Document.
    private static async Task<JointRecord> Holder(DocumentSession session, Guid child)
        => await session.Read((document, _) => document.Joints.Single(joint => joint.ChildBodyId == child));

    private static (double Cos, double Sin) Unit(double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return (Math.Cos(radians), Math.Sin(radians));
    }

    private static string Value(Guid joint, double degrees)
    {
        var (cos, sin) = Unit(degrees);
        return $"{joint}:{Number(cos)}:{Number(sin)}";
    }

    // ADR-0216 item 3: the text of the poses of the walk for CheckPoses. The hip of leg k takes the angle of the step channel of
    // the firmware with the sign of its side, and the knee the angle of the lift channel.
    private static async Task<string> Poses(DocumentSession session, Robot robot)
        => await Poses(session, robot, Sixpack.Walk().Select(pose => (pose.Step, pose.Lift)));

    private static async Task<string> Poses(DocumentSession session, Robot robot, IEnumerable<(double[] Step, double[] Lift)> poses)
    {
        var (hips, knees) = (new Guid[6], new Guid[6]);
        for (var leg = 0; leg < 6; leg++)
            (hips[leg], knees[leg]) = ((await Holder(session, robot.Brackets[leg])).Id, (await Holder(session, robot.Legs[leg])).Id);
        return string.Join("|", poses.Select(pose => string.Join(",", Enumerable.Range(0, 6).SelectMany(leg =>
            new[] { Value(hips[leg], Sixpack.HipAngle(leg, pose.Step[leg])), Value(knees[leg], pose.Lift[leg]) }))));
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response, string what)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{what} gave {response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    private static async Task<JsonElement> Post(HttpClient http, string route, string json, string what)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(route, content);
        return await Json(response, what);
    }

    // ADR-0216 item 5: one command of the proposal: the joint again with the same connectors and value, and the limits of the
    // walk. The envelope is the one of POST /commands.
    private static string Envelope(string name, string parameters)
        => $"{{\"name\":\"{name}\",\"schemaVersion\":1,\"commandId\":\"{Guid.NewGuid()}\",\"parameters\":{{{parameters}}}}}";

    private static string WithLimits(JointRecord joint, double lower, double upper)
    {
        static string Side(string prefix, DatumFrame frame)
        {
            var (o, n, u) = (frame.Origin, frame.Normal, frame.U);
            return $"\"{prefix}Mesh\":\"frame\",\"{prefix}X1\":{Number(o.X)},\"{prefix}Y1\":{Number(o.Y)},\"{prefix}Z1\":{Number(o.Z)},"
                + $"\"{prefix}X2\":{Number(n.X)},\"{prefix}Y2\":{Number(n.Y)},\"{prefix}Z2\":{Number(n.Z)},"
                + $"\"{prefix}X3\":{Number(o.X + u.X)},\"{prefix}Y3\":{Number(o.Y + u.Y)},\"{prefix}Z3\":{Number(o.Z + u.Z)}";
        }

        var (low, high) = (Unit(lower), Unit(upper));
        return Envelope("AddJoint", $"\"kind\":\"pivot\",\"parentBodyId\":\"{joint.ParentBodyId}\",{Side("parent", joint.Parent.Frame)},"
            + $"\"childBodyId\":\"{joint.ChildBodyId}\",{Side("child", joint.Child.Frame)},"
            + $"\"cos\":{Number(joint.Value.Cos)},\"sin\":{Number(joint.Value.Sin)},"
            + $"\"lowerCos\":{Number(low.Cos)},\"lowerSin\":{Number(low.Sin)},\"upperCos\":{Number(high.Cos)},\"upperSin\":{Number(high.Sin)}");
    }

    // ADR-0216 item 5: the agent proposes the limits of the walk for six joints, the person reads the preview and accepts it, as
    // the window does with the version of the preview that it showed.
    private async Task Propose(HttpClient http, EngineHost host, string summary, IReadOnlyList<JointRecord> joints, double lower, double upper)
    {
        var commands = joints.SelectMany(joint => new[] { Envelope("RemoveJoint", $"\"jointId\":\"{joint.Id}\""), WithLimits(joint, lower, upper) });
        var posted = await Post(http, "/proposals", $"{{\"summary\":\"{summary}\",\"commands\":[{string.Join(",", commands)}]}}", $"The post of '{summary}'");
        var id = posted.GetProperty("id").GetGuid();
        using var response = await http.GetAsync($"/proposals/{id}/preview");
        var preview = await Json(response, $"The preview of '{summary}'");
        var faults = preview.GetProperty("checks").EnumerateArray().Count(pair => pair.GetProperty("after") is { ValueKind: JsonValueKind.Object } after
            && after.GetProperty("check") is { ValueKind: JsonValueKind.Object } check && check.GetProperty("fault").GetBoolean());
        output.WriteLine($"{summary}: preview {preview.GetProperty("checks").GetArrayLength()} changed pairs, {faults} faults");
        Assert.Equal(0, faults);
        var accepted = await host.Proposals.Accept(id, preview.GetProperty("documentVersion").GetInt64());
        Assert.True(accepted?.State == ProposalStates.Accepted, $"The accept of '{summary}' gave {accepted?.State}.");
    }

    [RobotFilesFact]
    public async Task The_Sixpack_From_Start_To_End()
    {
        var folder = Path.Combine(Environment.GetEnvironmentVariable(RobotFilesFactAttribute.Setting)!, "SIXpack");
        Assert.True(Directory.Exists(folder), $"No folder {folder}.");
        var assets = new AssetBytes();
        using var host = new EngineHost(new ManifoldGeometryBackend(), assets: assets, forks: () => new ManifoldGeometryBackend());
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-sixpack-" + Guid.NewGuid().ToString("N"))));
        builder.AddEngineSurface(host);
        await using var app = builder.Build();
        app.MapEngineSurface();
        await app.StartAsync();
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromMinutes(20) };

        // Items 1 and 2: the build, with commands only.
        var clock = Stopwatch.StartNew();
        var robot = await Build(host.Session, assets, folder);
        output.WriteLine($"build: {clock.ElapsedMilliseconds} ms, {await host.Session.Read((document, _) => document.Version)} entries in the log");
        var names = robot.All.Zip(
            new[] { "Body", "Lid", "CapLeft", "CapRight" }
                .Concat(Enumerable.Range(0, 6).Select(i => $"U{i}"))
                .Concat(Enumerable.Range(0, 6).Select(i => $"Leg{i}"))
                .Concat(Enumerable.Range(0, 6).Select(i => $"HipServo{i}"))
                .Concat(Enumerable.Range(0, 6).Select(i => $"KneeServo{i}")))
            .ToDictionary(pair => pair.First, pair => pair.Second);
        string Pair(JsonElement pair) => $"{names[pair.GetProperty("bodyIdA").GetGuid()]} x {names[pair.GetProperty("bodyIdB").GetGuid()]}";

        // Items 3 and 4: the walk with CheckPoses. The lid sits in the body, and each cap wraps its front hip servo, whose box is an
        // estimate: these contacts are intended.
        var poses = await Poses(host.Session, robot);
        var intended = $"{robot.Body}:{robot.Others[0]},{robot.Others[1]}:{robot.HipServos[0]},{robot.Others[2]}:{robot.HipServos[1]}";
        clock.Restart();
        var answer = await Post(http, "/queries",
            $"{{\"name\":\"CheckPoses\",\"schemaVersion\":1,\"parameters\":{{\"poses\":\"{poses}\",\"intendedPairs\":\"{intended}\",\"margin\":5}}}}", "CheckPoses");
        output.WriteLine($"CheckPoses of {Sixpack.Walk().Count} poses, margin 5 mm: {clock.ElapsedMilliseconds} ms");
        var walk = answer.GetProperty("result").GetProperty("poses").EnumerateArray().ToList();
        Assert.Equal(Sixpack.Walk().Count, walk.Count);
        foreach (var pose in walk)
        {
            var closest = pose.GetProperty("closest");
            output.WriteLine($"   {Sixpack.Walk()[pose.GetProperty("index").GetInt32()].Name}: {pose.GetProperty("state").GetString()}, work {pose.GetProperty("work").GetInt64()}, "
                + $"clear {pose.GetProperty("clear").GetInt32()}, intended {pose.GetProperty("intended").GetInt32()}, checked {pose.GetProperty("checked").GetInt32()}, "
                + $"faults [{string.Join(", ", pose.GetProperty("faults").EnumerateArray().Select(Pair))}], "
                + $"closest {Pair(closest)} {closest.GetProperty("gap").GetDouble():0.00} mm");
            foreach (var near in pose.GetProperty("near").EnumerateArray())
                output.WriteLine($"      near {Pair(near)} {near.GetProperty("gap").GetDouble():0.00} mm");
        }

        Assert.All(walk, pose => Assert.Equal("checked", pose.GetProperty("state").GetString()));
        Assert.All(walk, pose => Assert.Equal(0, pose.GetProperty("faults").GetArrayLength()));

        // Item 4: a pose is not the path. The closest pair of the walk is the bracket of leg 0 and the leg of leg 2 at step 3, where
        // leg 2 swings to the front. The swing of leg 2, lifted, from -40 to 40 degrees in steps of 5 degrees, with the other joints
        // as at step 3, checks that pair along the path, with bodyIds for the two bodies only.
        var closestOfWalk = walk.Select(pose => pose.GetProperty("closest")).MinBy(pair => pair.GetProperty("gap").GetDouble());
        Assert.Equal("U0 x Leg2", Pair(closestOfWalk));
        var swing = Enumerable.Range(0, 17).Select(k => -Sixpack.StepLength + (5.0 * k)).ToList();
        var step3 = Sixpack.Walk()[3];
        var swingPoses = await Poses(host.Session, robot, swing.Select(angle => ((double[])[.. step3.Step.Select((value, leg) => leg == 2 ? angle : value)], step3.Lift)));
        clock.Restart();
        var path = await Post(http, "/queries",
            $"{{\"name\":\"CheckPoses\",\"schemaVersion\":1,\"parameters\":{{\"poses\":\"{swingPoses}\",\"bodyIds\":\"{robot.Brackets[0]},{robot.Legs[2]}\",\"margin\":5}}}}", "CheckPoses of the swing");
        var gaps = path.GetProperty("result").GetProperty("poses").EnumerateArray()
            .Select(pose => pose.GetProperty("faults").GetArrayLength() > 0 ? 0 : pose.GetProperty("closest") is { ValueKind: JsonValueKind.Object } pair ? pair.GetProperty("gap").GetDouble() : double.PositiveInfinity).ToList();
        output.WriteLine($"swing of leg 2 ({clock.ElapsedMilliseconds} ms): {string.Join(", ", swing.Zip(gaps, (angle, gap) => $"{angle:0} deg {(double.IsPositiveInfinity(gap) ? "clear" : $"{gap:0.00} mm")}"))}");
        Assert.All(path.GetProperty("result").GetProperty("poses").EnumerateArray(), pose => Assert.Equal(0, pose.GetProperty("faults").GetArrayLength()));

        // Item 5: the change. The walk is free at each pose, so the agent records the travel that the check covered as the limits
        // of the twelve joints: each hip from -40 to 40 degrees, each knee from -40 to 0 degrees. A proposal holds at most 16
        // commands, so the hips and the knees are two proposals.
        var hipJoints = new List<JointRecord>();
        var kneeJoints = new List<JointRecord>();
        for (var leg = 0; leg < 6; leg++)
        {
            hipJoints.Add(await Holder(host.Session, robot.Brackets[leg]));
            kneeJoints.Add(await Holder(host.Session, robot.Legs[leg]));
        }

        await Propose(http, host, "The limits of the walk for the six hips", hipJoints, -Sixpack.StepLength, Sixpack.StepLength);
        await Propose(http, host, "The limits of the walk for the six knees", kneeJoints, Sixpack.Lift, 0);
        for (var leg = 0; leg < 6; leg++)
        {
            Assert.NotNull((await Holder(host.Session, robot.Brackets[leg])).Limits);
            Assert.NotNull((await Holder(host.Session, robot.Legs[leg])).Limits);
        }

        // The poses of the walk are inside the new limits: CheckPoses reads each value against the limits of its joint before it
        // checks a pair, so a query of two bodies of the body only reads the values.
        var inside = await Post(http, "/queries",
            $"{{\"name\":\"CheckPoses\",\"schemaVersion\":1,\"parameters\":{{\"poses\":\"{await Poses(host.Session, robot)}\",\"bodyIds\":\"{robot.Body},{robot.Others[0]}\",\"intendedPairs\":\"{robot.Body}:{robot.Others[0]}\"}}}}", "CheckPoses in the limits");
        Assert.Equal(Sixpack.Walk().Count, inside.GetProperty("result").GetProperty("poses").GetArrayLength());

        // Item 6: the URDF file, with the twelve joints as revolute joints with their limits, and the mesh of each link.
        using var urdf = await http.GetAsync("/export/urdf");
        var text = await urdf.Content.ReadAsStringAsync();
        Assert.True(urdf.IsSuccessStatusCode, $"GET /export/urdf gave {urdf.StatusCode}: {text}");
        Assert.Equal(12, text.Split("type=\"revolute\"").Length - 1);
        Assert.Equal(0, text.Split("type=\"continuous\"").Length - 1);
        Assert.Equal(12, text.Split("<limit lower=\"-0.6981").Length - 1);
        var meshes = text.Split("filename=\"").Skip(1).Select(part => part[..part.IndexOf('"', StringComparison.Ordinal)]).Distinct().ToList();
        output.WriteLine($"URDF: {text.Length} characters, {meshes.Count} meshes");
        var target = Environment.GetEnvironmentVariable(ExportSetting);
        if (!string.IsNullOrEmpty(target))
        {
            Directory.CreateDirectory(Path.Combine(target, UrdfExport.MeshFolder));
            await File.WriteAllTextAsync(Path.Combine(target, UrdfExport.FileName), text);
        }

        foreach (var mesh in meshes)
        {
            var id = Guid.Parse(Path.GetFileNameWithoutExtension(mesh));
            using var stl = await http.GetAsync($"/export/stl?bodyId={id}");
            var bytes = await stl.Content.ReadAsByteArrayAsync();
            Assert.True(stl.IsSuccessStatusCode, $"GET /export/stl?bodyId={id} gave {stl.StatusCode}.");
            if (!string.IsNullOrEmpty(target))
                await File.WriteAllBytesAsync(Path.Combine(target, UrdfExport.MeshFolder, Path.GetFileName(mesh)), bytes);
        }

        output.WriteLine($"total: {clock.ElapsedMilliseconds} ms{(string.IsNullOrEmpty(target) ? "" : $", written to {target}")}");
    }
}
