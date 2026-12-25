using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics;

// The second calculation of a motion, with nothing of the step: the accelerations of MassPointJudge, and the rule of the fourth order. The law gives the
// effort of each joint and the pushes, from the time, the values, the speeds and the matrix of each part with its speed.
internal static class MotionJudge
{
    public delegate (double[] Efforts, List<MassPointJudge.Push> Pushes) Law(double time, double[] values, double[] speeds, MassPointJudge.Moving[] places);

    public static (double[] Values, double[] Speeds) Move(MassPointJudge judge, Law law, double[] values, double[] speeds, double duration, int steps)
    {
        var step = duration / steps;
        double[] Along(double[] from, double[] change, double time) => [.. from.Zip(change, (number, rate) => number + rate * time)];
        double[] Change(double time, double[] at, double[] speed)
        {
            var (efforts, pushes) = law(time, at, speed, judge.Places([.. at.Zip(speed, (value, rate) => new JointMotion(value, rate, 0))]));
            return judge.Accelerations(at, speed, efforts, pushes);
        }
        for (var i = 0; i < steps; i++)
        {
            var time = i * step;
            var (speed1, change1) = (speeds, Change(time, values, speeds));
            var speed2 = Along(speeds, change1, step / 2);
            var change2 = Change(time + step / 2, Along(values, speed1, step / 2), speed2);
            var speed3 = Along(speeds, change2, step / 2);
            var change3 = Change(time + step / 2, Along(values, speed2, step / 2), speed3);
            var speed4 = Along(speeds, change3, step);
            var change4 = Change(time + step, Along(values, speed3, step), speed4);
            double[] Mean(double[] a, double[] b, double[] c, double[] d) => [.. a.Select((number, j) => (number + 2 * b[j] + 2 * c[j] + d[j]) / 6)];
            (values, speeds) = (Along(values, Mean(speed1, speed2, speed3, speed4), step), Along(speeds, Mean(change1, change2, change3, change4), step));
        }
        return (values, speeds);
    }
}

// Two sources of the tests, with their force for the judge. The first one is a spring with a damper between a point of a part and a point of another part.
internal sealed class SpringBetweenPoints(int body, Vector3D point, int against, Vector3D other, double stiffness, double length, double damping) : IForceSource
{
    public int StateSize => 0;

    public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces)
    {
        var (first, second) = (bodies[body], bodies[against]);
        var (arm, otherArm) = (first.Turn * point, second.Turn * other);
        var line = first.Position + arm - second.Position - otherArm;
        var way = line.Unit();
        var speed = way.Dot(first.Velocity + first.TurnRate.Cross(arm) - second.Velocity - second.TurnRate.Cross(otherArm));
        var along = new SymmetricMatrix(way.X * way.X, way.Y * way.Y, way.Z * way.Z, way.X * way.Y, way.X * way.Z, way.Y * way.Z);
        forces.Add(new(body, against, point, way * Push(line.Length(), speed), default, along * stiffness, along * damping, null, "spring", ValueState.Typed));
    }

    public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
    {
    }

    public MassPointJudge.Push Push(MassPointJudge.Moving[] places)
    {
        var line = MassPointJudge.On(places[body].At, point) - MassPointJudge.On(places[against].At, other);
        var speed = line.Unit().Dot(MassPointJudge.On(places[body].Speed, point) - MassPointJudge.On(places[against].Speed, other));
        return new(body, against, point, line.Unit() * Push(line.Length(), speed));
    }

    private double Push(double now, double speed) => stiffness * (length - now) - damping * speed;
}

// A drag at a point of a part, and a push there that goes back and forth. Its rate is in rad/s.
internal sealed class DragAndPush(int body, Vector3D point, double size, Vector3D push, double rate) : IForceSource
{
    public int StateSize => 0;

    public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces)
    {
        var speed = bodies[body].Velocity + bodies[body].TurnRate.Cross(bodies[body].Turn * point);
        var factor = size * speed.Length();
        forces.Add(new(body, null, point, Push(time, speed), default, null, new SymmetricMatrix(factor, factor, factor, 0, 0, 0), null, "drag", ValueState.Typed));
    }

    public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
    {
    }

    public MassPointJudge.Push Push(double time, MassPointJudge.Moving[] places) => new(body, null, point, Push(time, MassPointJudge.On(places[body].Speed, point)));

    private Vector3D Push(double time, Vector3D speed) => speed * (-size * speed.Length()) + push * Math.Sin(rate * time);
}

// A push along x that comes late: what it remembers goes to its size with a delay. With a constant size, the closed form gives the motion.
internal sealed class LatePush(int body, double size, double delay) : IForceSource
{
    public int StateSize => 1;

    public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces) =>
        forces.Add(new(body, null, default, new(state[0], 0, 0), default, null, null, null, "late push", ValueState.Typed));

    public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
    {
        var part = step / (2 * delay);
        state[0] = (state[0] * (1 - part) + 2 * part * size) / (1 + part);
    }
}

// A propeller whose axis is the axis z of its part. The air pushes it along this axis and turns against it: T = CT rho n^2 D^4 and
// Q = CP rho n^2 D^5 / (2 pi), with n in turns a second.
internal sealed class Propeller(int body, double diameter, double thrust, double power) : IForceSource
{
    public int StateSize => 0;

    public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces)
    {
        var axis = bodies[body].Turn * new Vector3D(0, 0, 1);
        var turns = bodies[body].TurnRate.Dot(axis) / (2 * Math.PI);
        var size = medium.At(bodies[body].Position, time).Density * turns * turns * diameter * diameter * diameter * diameter;
        forces.Add(new(body, null, default, axis * (thrust * size), axis * (-power * size * diameter / (2 * Math.PI)), null, null, null, "propeller", ValueState.Published));
    }

    public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
    {
    }
}
