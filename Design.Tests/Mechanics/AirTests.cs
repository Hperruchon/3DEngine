using System.Text.Json;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Air;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Tests.Governance;
using Design.Values;
using Xunit;

namespace Design.Tests.Mechanics;

// The high estimate of the air (row S3.11, TASK-1697): the cases AIR-01 and AIR-13, and the effort that it gives to a joint.
public sealed class AirTests
{
    private static AirShape Box(double x, double y, double z, double? surface = null) => new(surface ?? 2 * (x * y + x * z + y * z),
        [.. Enumerable.Range(0, 8).Select(corner => new Vector3D((corner & 1) * x, (corner >> 1 & 1) * y, (corner >> 2) * z))]);

    [Fact]
    public void Each_Number_Of_The_Cases_AIR_01_And_AIR_13_Is_The_One_Of_The_Program()
    {
        var leg = Box(0.15, 0.03, 0.02);
        double Of(AirShape shape, double density, double speed, double viscosity = 1.81e-5) => shape.HighForce(new(density, viscosity, default), speed, 0);

        // A ball of 1 m in an air of 1 kg/m3 and of the viscosity 1, so its speed is its Reynolds number. The carried air is not in the ratio.
        // At 0.01 the ball has the force of Stokes, 3 pi mu u d: the case is on this number.
        var ball = new AirShape(Math.PI, [default, new(1, 1, 1)]);
        var ratioToBall = (Of(ball, 1, 0.01, 1) - Of(ball, 1, 0, 1)) / (3 * Math.PI * 0.01);
        var given = new Dictionary<string, double>
        {
            ["101,325 Pa, 15 C"] = new StillAir(101_325, 15).At(default, 0).Density, ["101,325 Pa, 20 C"] = new StillAir(101_325, 20).At(default, 0).Density, ["89,875 Pa, 35 C"] = new StillAir(89_875, 35).At(default, 0).Density,
            ["103,000 Pa, 0 C"] = StillAir.Heaviest.At(default, 0).Density,
            ["surface"] = leg.Surface, ["length"] = leg.Length, ["1 m/s"] = Of(leg, 1.225, 1), ["10 m/s"] = Of(leg, 1.225, 10),
            ["1 m/s: part of the weight"] = Of(leg, 1.225, 1) / 0.01962, ["10 m/s: part of the weight"] = Of(leg, 1.225, 10) / 0.01962,
            ["density 1.3137, 1 m/s"] = Of(leg, 1.3137, 1), ["density 1.3137, 10 m/s"] = Of(leg, 1.3137, 10),
            ["smallest ratio to a ball, Re 0.01 to 1e6"] = ratioToBall,
        };
        foreach (var file in new[] { "AIR-01", "AIR-13" })
        {
            using var text = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", file + ".json"));
            foreach (var answer in text.RootElement.GetProperty("answers").EnumerateArray().Where(answer => given.ContainsKey(answer.GetProperty("name").GetString()!)))
            {
                given.Remove(answer.GetProperty("name").GetString()!, out var number);
                Assert.Equal(answer.GetProperty("value").GetDouble(), number, answer.GetProperty("tolerance").GetDouble());
            }
        }

        Assert.Empty(given);
    }

    // The judge knows only the places of the parts: it finds each speed, each acceleration and each lever from small moves of the joints.
    [Fact]
    public void The_Effort_On_Each_Joint_Is_The_Largest_One_That_A_Force_On_A_Corner_Can_Give()
    {
        var random = new Random(1697);
        double Some(double size) => LinkedPartsTests.Number(random, size);
        for (var tree = 0; tree < 60; tree++)
        {
            var parts = Enumerable.Range(0, random.Next(2, 5)).Select(_ => LinkedPartsTests.PartOf(random, 1).Part).ToArray();
            LinkedJoint[] joints = [.. Enumerable.Range(1, parts.Length - 1).Select(part =>
            {
                var (other, turned) = (random.Next(part), random.Next(2) == 0);
                return new LinkedJoint($"joint {part}", (JointKind)random.Next(1, 3), turned ? part : other, turned ? other : part, LinkedPartsTests.FrameOf(random).Frame, LinkedPartsTests.FrameOf(random).Frame);
            })];
            var linked = new LinkedParts(parts, joints, 0, LinkedPartsTests.FrameOf(random).Frame, LinkedPartsTests.VectorOf(random, 10));
            AirShape?[] shapes = [null, .. parts.Skip(1).Select(_ => Box(random.NextDouble(), random.NextDouble(), random.NextDouble()))];
            var starts = joints.Select(_ => Some(1)).ToArray();
            JointOrder[] orders = [.. starts.Select(start => JointOrder.Hold(start).GoTo(start + Some(1), 0.5))];
            JointMotion[] now = [.. orders.Select(order => order.Wanted(0.1, 0.1)!.Value)];

            Vector3D Place(int part, Vector3D corner, Func<int, double> move)
            {
                var body = linked.Bodies([.. now.Select((motion, joint) => new JointMotion(motion.Value + move(joint), 0, 0))])[part];
                return body.Position + body.Turn * corner;
            }

            const double step = 1e-4;
            var wanted = new double[joints.Length];
            foreach (var (part, shape) in shapes.Index().Where(item => item.Item is not null))
            {
                double[][] levers = [.. shape!.Corners.Select(corner => joints.Select((_, joint) =>
                    ((Place(part, corner, other => other == joint ? step : 0) - Place(part, corner, other => other == joint ? -step : 0)) * (0.5 / step)).Length()).ToArray())];
                var way = shape.Corners.Select(corner => (Past: Place(part, corner, joint => -step * now[joint].Speed), Now: Place(part, corner, _ => 0), Next: Place(part, corner, joint => step * now[joint].Speed))).ToArray();
                var speed = way.Max(at => (at.Next - at.Past).Length() / (2 * step));
                var acceleration = way.Index().Max(item => (item.Item.Next + item.Item.Past - item.Item.Now * 2).Length() / (step * step) + levers[item.Index].Select((lever, joint) => lever * orders[joint].LargestAcceleration).Sum());
                var force = shape.HighForce(StillAir.Heaviest.At(default, 0), speed, acceleration);
                foreach (var joint in Enumerable.Range(0, joints.Length))
                    wanted[joint] += force * levers.Max(lever => lever[joint]);
            }

            double[] With(IReadOnlyList<ForceRecord> forces) => [.. linked.Forces(now, forces).Select(force => force.Effort)];
            var none = With([]);
            foreach (var push in Enum.GetValues<AirPush>())
            {
                List<ForceRecord> forces = [];
                new AirOnJoints(linked, shapes, orders, push).Evaluate(0.1, linked.Bodies(now), StillAir.Heaviest, default, forces);
                foreach (var (joint, effort) in With(forces).Index())
                {
                    // The motor needs less when the air pushes to its plus side. At rest it needs an effort against the weight, so the weight pulls to the other side.
                    var side = push switch { AirPush.Up => -1, AirPush.Down => 1, AirPush.Against => Math.Sign(now[joint].Speed), _ => Math.Sign(AtRest()[joint]) };
                    Assert.Equal(side * wanted[joint], effort - none[joint], 1e-4 * (1 + wanted[joint]));
                }
            }

            double[] AtRest() => [.. linked.Forces([.. now.Select(motion => motion with { Speed = 0, Acceleration = 0 })], []).Select(force => force.Effort)];
        }
    }

    // A carriage of 1 g on a screw: the weakest motor of the first row has 3 % more than the motion asks, and the air can ask 8 %.
    [Theory]
    [InlineData("0.000018", Verdict.Depends, MotionCheck.AirDecides, MotionCheck.NoAir)]
    [InlineData("0.00003", Verdict.Good, "", MotionCheck.AirIsSmall)]
    public async Task The_Word_Is_Good_Only_When_The_Air_Does_Not_Change_The_Answer(string stall, Verdict word, string reason, string notCounted)
    {
        const string friction = "0.000000000001";
        var sheet = CheckMotionTests.Without(CheckMotionTests.Motor(stall, "75000", "1/min", "0.2", "0.000000000000001"), "holdFriction", "slideFriction");
        var carriage = await CheckMotionTests.Build(mass: "1", sheet:
            [.. sheet, MotorRecordTests.Value("holdFriction", friction, "N.m", null), MotorRecordTests.Value("slideFriction", friction, "N.m", null)]);
        var answer = (await carriage.Project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = carriage.Motion })).Result!;
        Assert.All(answer.Lines, line => Assert.Equal(word, line.Verdict));
        Assert.Equal(reason, answer.Lines[0].Reason ?? "");
        Assert.Contains(notCounted, answer.NotCounted);
    }

    // The estimate has the speed and the acceleration of the order. A late motor runs after its order, faster than it (0.91 m/s for 0.75 m/s), and brakes harder (13.7 m/s² for 11.25 m/s²).
    [Theory]
    [InlineData(5, true)]
    [InlineData(0.035, false)]
    public void The_Run_Of_A_Late_Motor_Is_Not_Within_The_Numbers_Of_Its_Order(double effort, bool isWithin)
    {
        var order = JointOrder.Hold(0).GoTo(0.1, 0.2);
        var step = MotorTests.With(MotionInTimeTests.Sliding(2), MotorTests.Motor(Transmission.Screw(8e-3, 0.9, 1), SpeedLine.Of(effort, 1000), 0, order));
        var run = FollowedOrder.Of(step, OutsideTimes.None, MotionInTimeTests.Start([0]), 0.3, 1e-4).Motors![0]!;
        Assert.True(isWithin == run.IsWithin(0.75, order.LargestAcceleration));
    }
}
