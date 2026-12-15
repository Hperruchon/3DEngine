using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;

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

// ADR-0244 item 4 (phase P28, TASK-0557): the builder of the SIXpack, apart from its tests, so the scenario harness and the
// program eng/scenario-run compile it. It reads the STL files of the owner from a folder.
internal static class SixpackCase
{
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

    // ADR-0244 item 4 (phase P28, TASK-0557): the name of each body of the robot in the scenario: Body, Lid, CapLeft and CapRight,
    // then U0 to U5 (the brackets), Leg0 to Leg5, HipServo0 to HipServo5 and KneeServo0 to KneeServo5, in the order of Robot.All.
    internal static IReadOnlyDictionary<string, Guid> Named(Robot robot)
    {
        ArgumentNullException.ThrowIfNull(robot);
        var names = new[] { "Body", "Lid", "CapLeft", "CapRight" }
            .Concat(Enumerable.Range(0, 6).Select(i => $"U{i}"))
            .Concat(Enumerable.Range(0, 6).Select(i => $"Leg{i}"))
            .Concat(Enumerable.Range(0, 6).Select(i => $"HipServo{i}"))
            .Concat(Enumerable.Range(0, 6).Select(i => $"KneeServo{i}"));
        return names.Zip(robot.All).ToDictionary(pair => pair.First, pair => pair.Second, StringComparer.Ordinal);
    }
}
