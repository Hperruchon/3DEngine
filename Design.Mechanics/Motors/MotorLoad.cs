using Design.Mechanics.Motion;

namespace Design.Mechanics.Motors;

// What the wanted motion asks from one motor (docs/design/sheets/pieces-reliees.md, sections 3.5 and 3.11). It does not say what the motor does: a motor that is
// asked for more than its limit comes late.
//
// Share    how much of the motor it takes at the worst instant: 1 is the limit. Null: the line does not say what the motor gives at a speed of the motion.
// Highest  the highest effort at the joint.
// Efforts  the efforts one after the other, with the time of each one.
public sealed record MotorLoad(double? Share, double Highest, IReadOnlyList<(double Effort, double Seconds)> Efforts)
{
    // The points in each part of the motion, and in each closer look at a highest point. A look keeps the two sides of its best point, so it becomes 8 times
    // shorter, and the error of a smooth top 64 times smaller.
    private const int Points = 16;
    private const int Looks = 3;

    // A part whose highest point is below this part of the highest one of the motion gets no closer look.
    private const double Close = 0.9;

    // How exact a share is, after the closer looks.
    internal const double ShareError = 1e-5;

    // The load of each joint for the orders of the motors, from 0 s to the end. A joint with no motor has null. Null with the reason: see MotionStep.Needed.
    public static MotorLoad?[]? Of(MotionStep motion, double end, out MotionFault? fault)
    {
        fault = null;
        MotionFault? reason = null;
        var motors = motion.Motors;
        double[] limits = Limits(motors, end);
        (double Effort, double? Share)[]? At(double time, double inside)
        {
            if (motion.Needed(time, inside, out var here) is not { } needed)
            {
                reason = here;
                return null;
            }
            return [.. needed.Select((joint, i) => (joint.Effort, motors[i]?.Share(joint.Effort, joint.Motion.Speed)))];
        }

        var parts = new List<(double From, double To, (double Effort, double? Share)[][] Points)>();
        for (var i = 1; i < limits.Length; i++)
        {
            var (from, to) = (limits[i - 1], limits[i]);
            var points = new (double, double?)[Points + 1][];
            for (var k = 0; k <= Points; k++)
            {
                if (At(from + (to - from) * k / Points, (from + to) / 2) is not { } point)
                {
                    fault = reason;
                    return null;
                }
                points[k] = point;
            }
            parts.Add((from, to, points));
        }

        double Largest(int joint, Func<(double Effort, double? Share), double> number)
        {
            var most = parts.Max(part => part.Points.Max(point => number(point[joint])));
            var largest = most;
            foreach (var (from, to, points) in parts.Where(part => part.Points.Max(point => number(point[joint])) >= Close * most))
            {
                var (low, high, inside) = (from, to, (from + to) / 2);
                double[] numbers = [.. points.Select(point => number(point[joint]))];
                for (var look = 0; look < Looks; look++)
                {
                    var best = Array.IndexOf(numbers, numbers.Max());
                    var size = (high - low) / Points;
                    (low, high) = (low + size * Math.Max(best - 1, 0), low + size * Math.Min(best + 1, Points));
                    numbers = [.. Enumerable.Range(0, Points + 1).Select(k => number(At(low + (high - low) * k / Points, inside)![joint]))];
                    largest = Math.Max(largest, numbers.Max());
                }
            }
            return largest;
        }

        return [.. motors.Select((motor, joint) => motor is null ? null : new MotorLoad(
            parts.Any(part => part.Points.Any(point => point[joint].Share is null)) ? null : Largest(joint, point => point.Share ?? double.PositiveInfinity),
            Largest(joint, point => Math.Abs(point.Effort)),
            [.. parts.SelectMany(part => part.Points.Zip(part.Points.Skip(1), (one, two) => (Math.Abs(one[joint].Effort) > Math.Abs(two[joint].Effort) ? one[joint].Effort : two[joint].Effort, (part.To - part.From) / Points)))]))];
    }

    // The instants from 0 s to the end when an order changes at once.
    internal static double[] Limits(IEnumerable<JointMotor?> motors, double end)
    {
        var limits = new List<double> { 0 };
        foreach (var time in motors.OfType<JointMotor>().SelectMany(motor => motor.Order.Instants).Append(end).Order())
        {
            // Two motors that change at the same time can have two numbers for it, a rounding apart.
            if (time > limits[^1] + SameTime * end && time <= end)
                limits.Add(time);
        }
        if (limits.Count > 1)
            limits[^1] = Math.Max(limits[^1], end);
        return [.. limits];
    }

    private const double SameTime = 1e-9;
}
