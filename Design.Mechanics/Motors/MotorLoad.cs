using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Motors;

// When a motor has its worst moments, in seconds from the start. A motion that repeats a move gives the first one.
//
// Share    the instant of the largest share. Null: nobody knows the share.
// Highest  the instant of the highest effort.
// Over     the first instant at which the motion asks more than the motor gives. Null: never, or nobody knows the share.
public readonly record struct MotorInstants(double? Share, double Highest, double? Over);

// What the wanted motion asks from one motor (docs/design/sheets/pieces-reliees.md, sections 3.5 and 3.11). It does not say what the motor does: a motor that is
// asked for more than its limit comes late. The motor also holds the first place before the motion, and the last place after it.
//
// Share    how much of the motor it takes at the worst instant: 1 is the limit. Null: the line does not say what the motor gives at a speed of the motion.
// Highest  the highest effort at the joint.
// Efforts  the efforts one after the other, with the time of each one. An effort is never too low, and at most 1/100 of the highest one too high. The hold of the
//          first place and of the last one have no known time: they are here with 0 s.
// Status   the weakest state of the numbers of the motion: the masses, the forces, the motor.
// Instants see MotorInstants.
public sealed record MotorLoad(double? Share, double Highest, IReadOnlyList<(double Effort, double Seconds)> Efforts, ValueState Status, MotorInstants Instants)
{
    // The smallest number of parts between two instants, and in each closer look at a highest point. A look keeps the two sides of its best point, so it becomes
    // 8 times shorter, and the error of a smooth top 64 times smaller.
    private const int Points = 16;
    private const int Looks = 3;

    // The effort goes up and down at most 2 times in a turn of one joint. So each top has 16 points.
    private const double PointsForEachTurn = 32;

    // For an outside force that changes little by little.
    private const double PointsForEachChange = 8;

    private const double MostPoints = 1 << 20;

    // A top below this part of the highest one of the motion gets no closer look.
    private const double Close = 0.9;

    // How exact a share is, after the closer looks.
    internal const double ShareError = 1e-5;

    // Two points one after the other have efforts that differ at most by this part of the highest one.
    private const double EffortStep = 1.0 / 100;

    // How many times the search of an instant halves the time between two points.
    private const int Halves = 30;

    // Below this part of the blocked effort, an effort is a rounding.
    private const double NoEffort = 1e-6;

    private const double SameTime = 1e-9;

    // At a limit, an outside force has the value of one of its two sides. The first and the last point are this part of the time inside the limits.
    private const double Inside = 1e-12;

    private sealed record Point(double Time, (double Effort, double? Share)[] Joints);

    // The load of each joint for the orders of the motors, from 0 s to the end. A joint with no motor has null. Null with the reason: see MotionStep.Needed.
    // Stop ends the calculation from outside. Only is the one joint that the caller reads, or null for each of them: the closer looks at the other ones take most of the time of a
    // machine with many motors, and each other joint then has null.
    public static MotorLoad?[]? Of(MotionStep motion, OutsideTimes outside, double end, out MotionFault? fault, CancellationToken stop = default, int? only = null)
    {
        MotionFault? reason = null;
        var status = ValueState.Standard;
        var motors = motion.Motors;
        List<Point> At(double inside, params IEnumerable<double> times)
        {
            var points = new List<Point>();
            foreach (var time in times)
            {
                if (stop.IsCancellationRequested)
                {
                    reason = MotionFault.Stopped;
                    break;
                }
                if (motion.Needed(time, inside, out var weakest, out var here) is not { } needed)
                {
                    reason = here;
                    break;
                }
                status = weakest < status ? weakest : status;
                points.Add(new(time, [.. needed.Select((joint, i) => (joint.Effort, motors[i]?.Share(joint.Effort, joint.Motion.Speed)))]));
            }
            return points;
        }

        var parts = new List<(double Inside, List<Point> Points)>();
        foreach (var part in Parts(motors, outside, end))
        {
            if (reason is not null)
                break;
            if (part.Count <= MostPoints)
                parts.Add((part.Inside, At(part.Inside, part.Times)));
            else
                reason = MotionFault.TooFast;
        }

        // A closer look at each top of the effort and of the share. All its points stay.
        bool IsRead(int joint) => motors[joint] is not null && (only is null || only == joint);
        int[] driven = [.. Enumerable.Range(0, motors.Count).Where(IsRead)];
        var tops = driven.SelectMany(joint => new Func<Point, double>[] { point => Math.Abs(point.Joints[joint].Effort), point => point.Joints[joint].Share ?? double.PositiveInfinity });
        var looked = parts.Select(part => new List<Point>(part.Points)).ToList();
        foreach (var number in reason is null ? tops : [])
        {
            var least = Close * parts.Max(part => part.Points.Max(number));
            foreach (var ((inside, points), all) in parts.Zip(looked))
            {
                double[] numbers = [.. points.Select(number)];
                for (var k = 0; k < numbers.Length && numbers.Length > 1; k++)
                {
                    if (numbers[k] < least || k > 0 && numbers[k] <= numbers[k - 1] || k < numbers.Length - 1 && numbers[k] < numbers[k + 1])
                        continue;
                    var (near, best) = (points, k);
                    for (var look = 0; look < Looks && reason is null; look++)
                    {
                        near = At(inside, Between(near[Math.Max(best - 1, 0)].Time, near[Math.Min(best + 1, near.Count - 1)].Time, Points));
                        all.AddRange(near);
                        best = near.Count == 0 ? 0 : near.IndexOf(near.MaxBy(number)!);
                    }
                }
            }
        }

        // More points where an effort changes much from one point to the next one.
        double[] steps = [.. motors.Select((motor, joint) => motor is null || !IsRead(joint) || reason is not null ? double.PositiveInfinity
            : EffortStep * Math.Max(looked.Max(points => points.Max(point => Math.Abs(point.Joints[joint].Effort))), NoEffort * motor.Line.Stall))];
        var efforts = new List<Point[]>();
        foreach (var ((inside, _), points) in parts.Zip(looked))
        {
            Point[] now = [.. points.DistinctBy(point => point.Time).OrderBy(point => point.Time)];
            while (reason is null)
            {
                double[] middles = [.. now.Zip(now.Skip(1)).Where(pair => pair.Second.Time - pair.First.Time > SameTime * end
                    && driven.Any(joint => Math.Abs(Math.Abs(pair.First.Joints[joint].Effort) - Math.Abs(pair.Second.Joints[joint].Effort)) > steps[joint]))
                    .Select(pair => (pair.First.Time + pair.Second.Time) / 2)];
                if (middles.Length == 0)
                    break;
                now = [.. now.Concat(At(inside, middles)).OrderBy(point => point.Time)];
            }
            efforts.Add(now);
        }

        // The first instant above the limit of the motor. A start above it is at the change of the order: between two points, the share changes little by little.
        bool IsOver(Point point, int joint) => point.Joints[joint].Share > 1 + ShareError;
        double? Over(int joint)
        {
            foreach (var ((inside, _), points) in parts.Zip(efforts))
            {
                var first = Array.FindIndex(points, point => IsOver(point, joint));
                if (first < 0)
                    continue;
                var (under, over) = (points[Math.Max(first - 1, 0)].Time, points[first].Time);
                for (var half = 0; half < Halves && over > under && reason is null; half++)
                {
                    var middle = (under + over) / 2;
                    if (At(inside, middle) is [var point] && IsOver(point, joint))
                        over = middle;
                    else
                        under = middle;
                }
                return Math.Min(over, end);
            }
            return null;
        }
        double?[] overs = [.. motors.Select((_, joint) => !IsRead(joint) || reason is not null ? null : Over(joint))];

        fault = reason;
        if (reason is not null)
            return null;
        var every = efforts.SelectMany(points => points).ToList();
        double First(double most, Func<Point, double> number) => Math.Min(every.Where(point => number(point) >= most * (1 - ShareError)).Min(point => point.Time), end);
        IEnumerable<(double, double)> InTime(Point[] points, int joint) => points.Length == 1
            ? [(points[0].Joints[joint].Effort, 0)]
            : points.Zip(points.Skip(1), (one, two) => (Math.Abs(one.Joints[joint].Effort) > Math.Abs(two.Joints[joint].Effort) ? one.Joints[joint].Effort : two.Joints[joint].Effort, two.Time - one.Time));
        return [.. motors.Select((motor, joint) =>
        {
            if (motor is null || !IsRead(joint))
                return null;
            var share = every.Any(point => point.Joints[joint].Share is null) ? null : every.Max(point => point.Joints[joint].Share);
            var highest = every.Max(point => Math.Abs(point.Joints[joint].Effort));
            return new MotorLoad(share, highest, [.. efforts.SelectMany(points => InTime(points, joint))], motor.Status < status ? motor.Status : status,
                new(share is { } most ? First(most, point => point.Joints[joint].Share!.Value) : null, First(highest, point => Math.Abs(point.Joints[joint].Effort)), share is null ? null : overs[joint]));
        })];
    }

    // A part of the motion in which each order and each force changes little by little. Inside is an instant that says which side of a limit counts.
    internal readonly record struct Part(double Inside, double From, double To, double Count)
    {
        public IEnumerable<double> Times => Count == 0 ? [From] : Between(From, To, (int)Count);
    }

    // The parts from the hold of the first place to the hold of the last one.
    internal static IEnumerable<Part> Parts(IReadOnlyList<JointMotor?> motors, OutsideTimes outside, double end)
    {
        double Turns(double from, double to, double inside) =>
            motors.Sum(motor => motor?.Order is { } order && order.Wanted(from, inside) is { } one && order.Wanted(to, inside) is { } two ? Math.Abs(two.Value - one.Value) : 0) / (2 * Math.PI);

        yield return new(-end, 0, 0, 0);
        var limits = Limits(motors, outside, end);
        for (var i = 1; i < limits.Length; i++)
        {
            var (from, to) = (limits[i - 1], limits[i]);
            var (inside, little) = ((from + to) / 2, Inside * (to - from));
            (from, to) = (from + little, to - little);
            yield return new(inside, from, to, Math.Ceiling(Math.Max(Points, Math.Max(PointsForEachTurn * Turns(from, to, inside), PointsForEachChange * (to - from) / outside.Shortest))));
        }
        // After a release of all the motors, nothing is held. When only some motors are released, nobody knows where their joints go: the others have no load.
        if (motors.Any(motor => motor?.Order.Wanted(end, end) is not null))
            yield return new(end * (1 + 2 * SameTime), end, end, 0);
    }

    internal static IEnumerable<double> Between(double from, double to, int count) => Enumerable.Range(0, count + 1).Select(k => from + (to - from) * k / count);

    // The instants from 0 s to the end when an order or an outside force changes at once.
    internal static double[] Limits(IEnumerable<JointMotor?> motors, OutsideTimes outside, double end)
    {
        var limits = new List<double> { 0 };
        foreach (var time in motors.OfType<JointMotor>().SelectMany(motor => motor.Order.Instants).Concat(outside.Instants).Append(end).Order())
        {
            // Two motors that change at the same time can have two numbers for it, a rounding apart.
            if (time > limits[^1] + SameTime * end && time <= end)
                limits.Add(time);
        }
        if (limits.Count > 1)
            limits[^1] = Math.Max(limits[^1], end);
        return [.. limits];
    }
}
