using System.Security.Cryptography;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Tests.Mechanics.Ground;
using static Design.Tests.Mechanics.MotionInTimeTests;

namespace Design.Tests.Mechanics;

// Case MOT-34: the motions of five cases give the same bits on Windows, Linux and macOS (docs/design/sheets/pieces-reliees.md, section 8.2). Each system
// runs this test in the continuous integration, with the same expected numbers. Android waits for the probe of S3.12.
// One run on the floor does the same (sol-chocs-marche.md, S14); the real phone and the probe wait for S7.17.
public sealed class SameBitsTests
{
    private const double Degree = Math.PI / 180;

    // The start, the duration and the count of the steps of each case. The steps are those of a middle run: a step that is cut is in the cases 21 and 25.
    private static (MotionStep Motion, MotionState Start, double Duration, int Steps) Of(string name) => name switch
    {
        "MOT-06" => (new(Pendulum(1), [], []), Start([Math.PI / 2]), 1, 1024),
        "MOT-12" => (MotorTests.With(Sliding(50 / Gravity, Gravity),
            MotorTests.Motor(Transmission.ScrewWithFriction(8e-3, 7e-3, 0.2), MotorTests.Constant(1), 1e-6, JointOrder.Hold(0).Release(1))), Start([0]), 1, 500),
        "MOT-19" => (new(Pendulum(2), [], []), Start([2, 0]), 2, 1000),
        "MOT-21" => (new(MotorTests.Leg, [], [], null, [new(0, 0.01, 0.01, Design.Values.ValueState.Typed), new(1, 0.01, 0.01, Design.Values.ValueState.Typed)]), Start([1 - Math.PI / 2, 0.5]), 1, 500),
        "MOT-25" => (MotorTests.With(MotorTests.Leg, MotorTests.LegMotors(2.4)), Start([-95 * Degree, -30 * Degree]), 2.4, 960),
        _ => throw new ArgumentException("This case has no motion here.", nameof(name)),
    };

    // For each part of each step: the time at its end, the place and the speed of each joint, the effort of each joint, what its friction or its motor
    // gives, and the effort of its motor when it has one. Each number has its eight bytes, the lowest one first.
    private static string Hash(string name)
    {
        var (motion, state, duration, steps) = Of(name);
        var numbers = new List<double>();
        for (var i = 0; i < steps; i++)
        {
            var parts = motion.Next(state with { Time = duration * i / steps }, duration / steps, out var fault);
            Assert.Null(fault);
            foreach (var part in parts!)
                numbers.AddRange([part.End.Time, .. part.End.Values, .. part.End.Speeds, .. part.Forces.Select(force => force.Effort), .. part.Pushes, .. part.Motors]);
            state = parts[^1].End;
        }
        return Short(numbers);
    }

    private static string Short(List<double> numbers)
    {
        var bytes = new byte[8 * numbers.Count];
        for (var i = 0; i < numbers.Count; i++)
            System.Buffers.Binary.BinaryPrimitives.WriteDoubleLittleEndian(bytes.AsSpan(8 * i), numbers[i]);
        return Convert.ToHexString(SHA256.HashData(bytes))[..32];
    }

    [Theory]
    [InlineData("MOT-06", "138B053A6047B91CB7B615C1FC905A3C")]
    [InlineData("MOT-12", "29DF2C2A405E310B0F12D0558F07F3C3")]
    [InlineData("MOT-19", "344004B6A1F9D4357F54C1B793ED5C12")]
    [InlineData("MOT-21", "67FC55B8932F87D29CE177C7A2F64239")]
    [InlineData("MOT-25", "A227FBA02C3EE8FA9317EA700FE10B03")]
    public void Five_motions_give_the_same_bits_on_each_system(string name, string expected)
    {
        var hash = Hash(name);
        Assert.True(hash == expected, $"{name}: the numbers changed: {hash}");
    }

    // The walk of the robot for 1 s: two half cycles, 18 motors with orders, 14 points on the floor.
    [Fact]
    public void A_walk_on_the_floor_gives_the_same_bits_on_each_system()
    {
        var numbers = new List<double>();
        new WalkRobot().Go(1, 50, piece =>
        {
            var end = piece.End;
            numbers.Add(end.Time);
            foreach (var group in end.Groups)
            {
                var (at, turn) = group.Base;
                numbers.AddRange([at.X, at.Y, at.Z, turn.W, turn.X, turn.Y, turn.Z, .. group.Values, .. group.Speeds]);
            }
            foreach (var contact in end.Contacts)
                numbers.AddRange([contact.Force.X, contact.Force.Y, contact.Force.Z, contact.Place.X, contact.Place.Y, contact.Place.Z]);
            numbers.AddRange(end.Efforts);
            return true;
        });
        var hash = Short(numbers);
        Assert.True(hash == "78B1B79FE3F3D235E4B21F8AE4A4FB63", $"the numbers changed: {hash}");
    }
}
