using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// The stops, the spring, the rotor and the losses of a joint on the ground (row S7.20). The judge is the calculation in the air, which has its own laws.
public class GroundJointTests
{
    private const ValueState Known = ValueState.Standard;

    // An arm of two bars that turns up and down on a support that does not move. The second joint is free, or has the spring.
    private static readonly LinkedParts Arm = new([.. new[] { 1.0, 0.2, 0.1 }.Select((mass, i) => new LinkedPart(Solid(mass, new(0.2, 0.02, 0.02), new(i == 0 ? 0 : 0.1, 0, 0)), Known))],
        [.. new[] { 0, 1 }.Select(i => new LinkedJoint($"joint {i}", JointKind.Pivot, i, i + 1, new(new(0.2 * i, 0, 0), Up), new(default, Up)))], 0, new(default, NoTurn), Weight);

    // The axis of the joints is z, so the arm lies on its side.
    private static UnitQuaternion Up => new(Math.Sqrt(0.5), Math.Sqrt(0.5), 0, 0);

    private static readonly MotorAtJoint Losses = new(0.002, 0.02, 0.6, 0.4);

    public static TheoryData<string> Cases => ["stop", "stop and motor", "spring", "motor lifts and lowers", "rotor alone", "too weak and held", "too weak and driven back"];

    [Theory]
    [MemberData(nameof(Cases))]
    public void A_Joint_Moves_As_In_The_Air(string name)
    {
        var moves = JointOrder.Hold(0).GoTo(0.6, 0.15);
        if (!name.StartsWith("too weak"))
            moves = moves.GoTo(-0.3, 0.15);
        (JointMotor? Motor, JointRange Range, JointSpring Spring) At(MotorAtJoint? side, double stall = 5, double low = double.NegativeInfinity, double high = double.PositiveInfinity, double stiffness = 0) =>
            (side is { } own ? new(0, own, SpeedLine.Of(stall, 1e5), moves, Known) : null, new(0, low, high, Known), new(1, stiffness, -0.2, stiffness / 100, Known));
        var (motor, range, spring) = name switch
        {
            "stop" => At(null, low: -0.3),
            "stop and motor" => At(Losses, high: 0.4),
            "spring" => At(null, stiffness: 3),
            "motor lifts and lowers" => At(Losses),
            "rotor alone" => At(new(0.01, 0), 1e-9),
            "too weak and held" => At(Losses, 0.75),
            _ => At(Losses, 0.1),
        };
        var air = new MotionStep(Arm, [spring], [], null, null, [range], motor is null ? [] : [motor]);
        GroundJoint[] joints =
        [
            new(0, 0, motor?.Side.Friction ?? 0, motor is null ? null : new(motor.Line.Stall, 1e5, time => moves.Wanted(time, time)!.Value, 0, motor.Side.Forward, motor.Side.Back) { LargestAcceleration = moves.LargestAcceleration }, Known)
                { Low = range.Low, High = range.High, Rotor = motor?.Side.RotorInertia ?? 0 },
            new(0, 1, 0, null, Known) { Stiffness = spring.Stiffness, Rest = spring.Rest, Damping = spring.Damping },
        ];
        var ground = new GroundStep([new(Arm, false)], [], joints);
        var (there, here, kinetic, work) = (new MotionState(0, [0, 0], [0, 0], []), ground.Start([[0, 0]]), 0.0, 0.0);
        const int steps = 300;
        for (var i = 1; i <= steps; i++)
        {
            there = air.Next(there, 1e-3, out var fault)?[^1].End ?? throw new InvalidOperationException($"air {i}: {fault}");
            here = Run(ground, here, i * 1e-3 - here.Time, 1, piece =>
            {
                (kinetic, work) = (piece.Kinetic, work + piece.Work.Weight + piece.Work.Pushes + piece.Work.Landings);
                return true;
            });
            for (var joint = 0; joint < 2; joint++)
                Assert.True(Math.Abs(there.Values[joint] - here.Groups[0].Values[joint]) < 2e-3, $"{name} {i} {joint}: {there.Values[joint]} {here.Groups[0].Values[joint]}");
        }
        Assert.InRange(kinetic - work, -1e-4, 1e-4);
    }
}
