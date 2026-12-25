using System.Text.Json;
using Design.Mechanics;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Mechanics;

// The place of the air in the form of a force (ADR-0801 item 7). The wind and its source are here and not in the module: a new kind of
// force changes nothing in it. MotionInTimeTests gives this source to the step.
public class ForceSourceTests
{
    // The number C and the surface of the disc of the case, in m2.
    internal const double DiscSize = 1.17 * Math.PI * 0.1 * 0.1 / 4;

    internal sealed class Wind(double speed) : IMedium
    {
        public MediumAtPoint At(Vector3D point, double time) => new(1.225, 1.81e-5, new(speed, 0, 0));
    }

    // A flat disc whose face looks along x, on a body. It gets no turn here, so the speed of its centre is the speed of its frame.
    internal sealed class DiscInTheWind(int body, double size) : IForceSource
    {
        public int StateSize => 0;

        public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces)
        {
            var disc = bodies[body];
            var air = medium.At(disc.Position, time);
            // The one sign: the wind minus the body.
            var speed = air.Velocity.X - disc.Velocity.X;
            var factor = air.Density / 2 * size * Math.Abs(speed);
            forces.Add(new(body, null, default, new(factor * speed, 0, 0), default, null, new SymmetricMatrix(2 * factor, 0, 0, 0, 0, 0), null, "wind", ValueState.Published));
        }

        public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
        {
        }
    }

    [Theory]
    [InlineData("disc still", 0)]
    [InlineData("disc at the speed of the wind", 10)]
    [InlineData("disc at 5 m/s against the wind", -5)]
    [InlineData("disc at 5 m/s with the wind", 5)]
    public void The_Wind_On_A_Disc_Gives_The_Force_Of_Case_AIR_09(string name, double speed)
    {
        var answer = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "AIR-09.json")).RootElement
            .GetProperty("answers").EnumerateArray().Single(item => item.GetProperty("name").GetString() == name);
        Assert.Equal(answer.GetProperty("value").GetDouble(), ForceAt(speed).Force.X, answer.GetProperty("tolerance").GetDouble());
        // The damping is minus the change of the force with the speed of the disc, so it is never negative.
        var change = (ForceAt(speed + 1e-4).Force.X - ForceAt(speed - 1e-4).Force.X) / 2e-4;
        Assert.Equal(-change, ForceAt(speed).Damping!.Value.XX, 1e-5);
    }

    private static ForceRecord ForceAt(double speed)
    {
        var forces = new List<ForceRecord>();
        new DiscInTheWind(0, DiscSize).Evaluate(0, [new(default, new(1, 0, 0, 0), new(speed, 0, 0), default)], new Wind(10), [], forces);
        return Assert.Single(forces);
    }
}
