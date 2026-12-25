using Design.Values;

namespace Design.Mechanics.Motion;

// The spring and the damper of a joint: their effort is Stiffness x (Rest - value) - Damping x speed. In N.m, rad and s for a pivot, in N, m and s for a
// slider. Joint is the number of the joint in the list. Some springs on one joint add their efforts.
public readonly record struct JointSpring(int Joint, double Stiffness, double Rest, double Damping, ValueState Status);

// One instant of a motion, in s: the value and the speed of each joint, and what the sources of force remember, one source after the other. The next
// step needs nothing else. So a program can save it, put it back and get the same bits. Nobody changes its lists.
public sealed record MotionState(double Time, double[] Values, double[] Speeds, double[] Memory);

// The work of one step, in J: what the weight, the springs of the joints, the outside forces and the dampers of the joints give to the motion. A damper
// takes energy, so its work is negative. Gross is never less than the sum of the parts with no sign: the rounding is in proportion to it.
public readonly record struct StepWork(double Weight, double Springs, double Outside, double Dampers, double Gross);

// One step. Forces are those of its middle. Kinetic is the energy of the motion at its end, in J. Status is the weakest state of the numbers that the
// joints feel. A fixed joint moves nothing, so its force keeps its own state.
public sealed record StepResult(MotionState Start, MotionState End, JointForce[] Forces, StepWork Work, double Kinetic, ValueState Status);

// Why a motion has no number. The word is then "not verified" (docs/design/sheets/pieces-reliees.md, section 4).
public enum MotionFault
{
    // The numbers still change at the smallest step.
    NotSettled,

    // A spring, a damper, a turn or the change of an outside force is too fast for the step.
    TooFast,

    // A joint moves almost no mass.
    AlmostNoMass,

    // Nobody knows a mass, a spring or an outside force.
    UnknownValue,

    // A number is too large, or it is not a number.
    TooLarge,

    // The efforts of the step do not agree with a second calculation.
    Efforts,

    // The work does not agree with the change of the energy.
    Energy,

    // The caller stopped the calculation.
    Stopped,
}

// From the efforts to the motion, one step at a time (docs/design/sheets/pieces-reliees.md, sections 3.6 and 3.7). The rule takes each effort at the
// middle of the step. So its error becomes 4 times smaller with half of the step, and a spring keeps its energy.
public sealed class MotionStep
{
    // A step is at most 1/16 of the period of the fastest spring (section 3.12): w h is at most 2 pi / 16. In the matrix of the step, this spring has the
    // part x / (1 + x), with x = (w h)^2 / 4. A damper has x = h c / (2 m). Above 1, the rule turns its speed around at each step. A damper on the same
    // joint makes the part of the spring smaller, so the step is then at most 1/11 of the period.
    private const double LargestSpringPart = 0.0371;
    private const double LargestDamperPart = 0.5;

    // A part turns at most 1/16 of a turn in a step. A part that makes whole turns in each step feels its weight always on the same side, also with half of
    // the step, and its false speed would settle.
    private const double LargestTurn = Math.PI / 8;

    // The two calculations of the efforts agree to this part of the largest one (section 3.12, check 3).
    private const double EffortError = 1e-9;

    // In rad or in m. Our own sine refuses an angle a little above it.
    private const double LargestValue = 1e6;

    private readonly LinkedParts linked;
    private readonly JointSpring[] springs;
    private readonly IForceSource[] sources;
    private readonly IMedium medium;
    private readonly ValueState springState;

    // With no medium, the machine is in the vacuum.
    public MotionStep(LinkedParts linked, IReadOnlyList<JointSpring> springs, IReadOnlyList<IForceSource> sources, IMedium? medium = null)
    {
        (this.linked, this.springs, this.sources, this.medium) = (linked, [.. springs], [.. sources], medium ?? new Vacuum());
        if (springs.Any(spring => spring.Joint < 0 || spring.Joint >= linked.Moves.Count || !linked.Moves[spring.Joint]))
            throw new ArgumentException("A spring is on a joint that is not in the list, or on a fixed joint.", nameof(springs));
        if (!springs.All(spring => spring.Stiffness >= 0 && spring.Damping >= 0 && double.IsFinite(spring.Stiffness + spring.Damping + spring.Rest)))
            throw new ArgumentException("The stiffness and the damping of a spring are 0 or more, and its rest is a number.", nameof(springs));
        springState = springs.Select(spring => spring.Status).DefaultIfEmpty(ValueState.Standard).Min();
    }

    // The energy of the motion at an instant, in J.
    public double Kinetic(MotionState state) => linked.Energy(linked.Bodies(Motions(state.Values, state.Speeds, 0))).Kinetic;

    // The next instant, or null with the reason.
    public StepResult? Next(MotionState start, double step, out MotionFault? fault)
    {
        var (time, values, speeds, memory) = start;
        var count = linked.Moves.Count;
        if (values.Length != count || speeds.Length != count || memory.Length != sources.Sum(source => source.StateSize))
            throw new ArgumentException("The state does not have one value and one speed for each joint, and the memory of each source.", nameof(start));
        if (!(step > 0))
            throw new ArgumentException("A step takes more than 0 s.", nameof(step));

        // The first pass takes the middle of the step from the speeds at its start, and the second one from the end that the first one found.
        fault = null;
        var end = speeds;
        for (var pass = 1; ; pass++)
        {
            var guess = end;
            double[] middle = [.. speeds.Zip(guess, (first, last) => (first + last) / 2)];
            var motions = Motions(values, middle, step / 2);
            if (!motions.All(motion => Math.Abs(motion.Value) < LargestValue))
                return Without(MotionFault.TooLarge, out fault);
            var bodies = linked.Bodies(motions);
            var outside = Outside(start, step, middle, bodies);
            var needed = linked.Forces(motions, outside);

            // How the efforts of the springs, of the dampers and of the outside forces resist a change of the speed at the end.
            var (springPart, damperPart) = (new double[count, count], new double[count, count]);
            var (springEfforts, damperEfforts, outsideEfforts, sizes) = (new double[count], new double[count], new double[count], new double[count]);
            foreach (var (joint, stiffness, rest, damping, _) in springs)
            {
                var (push, brake) = (stiffness * (rest - motions[joint].Value), -damping * middle[joint]);
                springEfforts[joint] += push;
                damperEfforts[joint] += brake;
                sizes[joint] += Math.Abs(push) + Math.Abs(brake);
                springPart[joint, joint] += step * step / 4 * stiffness;
                damperPart[joint, joint] += step / 2 * damping;
            }
            foreach (var record in outside)
                Add(record, bodies, step, outsideEfforts, sizes, springPart, damperPart);

            // A u = r of section 3.7. A fixed joint keeps the speed 0.
            var matrix = linked.MassMatrix(bodies);
            var right = new double[count];
            for (var row = 0; row < count; row++)
            {
                right[row] = -step * (needed[row].Effort - springEfforts[row] - damperEfforts[row]);
                for (var column = 0; column < count; column++)
                {
                    var resistance = damperPart[row, column] + springPart[row, column];
                    right[row] += matrix[row, column] * speeds[column] + resistance * guess[column];
                    matrix[row, column] += resistance;
                }
                if (!linked.Moves[row])
                    (matrix[row, row], right[row]) = (1, 0);
            }
            if (!right.All(double.IsFinite))
                return Without(outside.Any(record => record.Status == ValueState.Unknown) ? MotionFault.UnknownValue : MotionFault.TooLarge, out fault);
            if (SymmetricSolver.Of(matrix) is not { } solver)
                return Without(Weakest(needed) == ValueState.Unknown ? MotionFault.UnknownValue : MotionFault.AlmostNoMass, out fault);
            end = solver.Solve(right);
            if (pass == 1)
                continue;

            if (Trace(solver, springPart) > LargestSpringPart || Trace(solver, damperPart) > LargestDamperPart)
                return Without(MotionFault.TooFast, out fault);
            if (bodies.Any(body => body.TurnRate.Length() * step > LargestTurn))
                return Without(MotionFault.TooFast, out fault);
            double[] places = [.. values.Select((value, joint) => value + step * ((speeds[joint] + end[joint]) / 2))];
            if (!places.Concat(end).All(number => Math.Abs(number) < LargestValue))
                return Without(MotionFault.TooLarge, out fault);

            // The efforts again, from the motion that came out. The roots of the diagonal give one unit to an angle and to a length.
            var forces = linked.Forces([.. motions.Select((motion, joint) => motion with { Acceleration = (end[joint] - speeds[joint]) / step })], outside);
            double Root(int joint) => Math.Sqrt(matrix[joint, joint]);
            var size = linked.WeightSize * step;
            for (var joint = 0; joint < count; joint++)
                size = Math.Max(size, Root(joint) * Math.Max(Math.Abs(speeds[joint]), Math.Abs(end[joint])) + step * sizes[joint] / Root(joint));
            for (var row = 0; row < count; row++)
            {
                var rest = step * (forces[row].Effort - springEfforts[row] - damperEfforts[row]);
                for (var column = 0; column < count; column++)
                    rest += (damperPart[row, column] + springPart[row, column]) * (end[column] - guess[column]);
                if (!(Math.Abs(rest) <= EffortError * Root(row) * size))
                    return Without(MotionFault.Efforts, out fault);
            }

            var status = Weakest(forces);
            if (status == ValueState.Unknown)
                return Without(MotionFault.UnknownValue, out fault);

            double Work(double[] efforts) => step * efforts.Zip(middle, (effort, speed) => effort * speed).Sum();
            var (kinetic, weightPower) = linked.Energy(bodies);
            var weight = step * weightPower;
            var work = new StepWork(weight, Work(springEfforts), Work(outsideEfforts), Work(damperEfforts),
                step * linked.WeightSize * Math.Sqrt(2 * kinetic) + step * sizes.Zip(middle, (effort, speed) => effort * Math.Abs(speed)).Sum());
            var after = new MotionState(time + step, places, end, Remembered(memory, time + step / 2, step, bodies));
            return new(start, after, forces, work, Kinetic(after), status);
        }
    }

    private ValueState Weakest(JointForce[] forces) =>
        forces.Where((_, joint) => linked.Moves[joint]).Select(force => force.Drive.Status).Append(springState).Min();

    private static StepResult? Without(MotionFault reason, out MotionFault? fault)
    {
        fault = reason;
        return null;
    }

    // The outside forces at the middle of the step. The memory at the middle is a copy that moves by half of the step.
    private List<ForceRecord> Outside(MotionState start, double step, double[] middle, BodyMotion[] bodies)
    {
        var memory = start.Memory;
        if (memory.Length > 0)
        {
            double[] quarter = [.. start.Speeds.Zip(middle, (first, last) => (first + last) / 2)];
            memory = Remembered(memory, start.Time + step / 4, step / 2, linked.Bodies(Motions(start.Values, quarter, step / 4)));
        }
        var (forces, place) = (new List<ForceRecord>(), 0);
        foreach (var source in sources)
        {
            source.Evaluate(start.Time + step / 2, bodies, medium, memory.AsSpan(place, source.StateSize), forces);
            place += source.StateSize;
        }
        return forces;
    }

    // What the sources remember after a step. The time and the bodies are those of its middle.
    private double[] Remembered(double[] memory, double time, double step, BodyMotion[] bodies)
    {
        double[] after = [.. memory];
        var place = 0;
        foreach (var source in sources)
        {
            source.Advance(time, step, bodies, medium, after.AsSpan(place, source.StateSize));
            place += source.StateSize;
        }
        return after;
    }

    // An outside force as an effort of each joint, and its two matrices for the joints: the sum of each column with the change of the force that another
    // column makes.
    private void Add(ForceRecord record, BodyMotion[] bodies, double step, double[] efforts, double[] sizes, double[,] springPart, double[,] damperPart)
    {
        var point = bodies[record.Body].Position + bodies[record.Body].Turn * record.Point;
        var columns = linked.Columns(bodies, record.Body, point);
        if (record.Against is { } against)
            columns = [.. columns.Zip(linked.Columns(bodies, against, point), (left, right) => (left.Velocity - right.Velocity, left.TurnRate - right.TurnRate))];
        for (var row = 0; row < columns.Length; row++)
        {
            var (velocity, turnRate) = columns[row];
            var effort = velocity.Dot(record.Force) + turnRate.Dot(record.Moment);
            efforts[row] += effort;
            sizes[row] += Math.Abs(effort);
            for (var column = 0; column <= row; column++)
            {
                var other = columns[column];
                var spring = step * step / 4 * velocity.Dot((record.Stiffness ?? default) * other.Velocity);
                var damper = step / 2 * (velocity.Dot((record.Damping ?? default) * other.Velocity) + turnRate.Dot((record.TurnDamping ?? default) * other.TurnRate));
                springPart[row, column] += spring;
                damperPart[row, column] += damper;
                if (column != row)
                {
                    springPart[column, row] += spring;
                    damperPart[column, row] += damper;
                }
            }
        }
    }

    // The sum of the diagonal of A^-1 S. No direction has a larger part of S than this sum.
    private static double Trace(SymmetricSolver solver, double[,] part)
    {
        var (count, sum) = (part.GetLength(0), 0.0);
        for (var column = 0; column < count; column++)
        {
            double[] numbers = [.. Enumerable.Range(0, count).Select(row => part[row, column])];
            if (numbers.Any(number => number != 0))
                sum += solver.Solve(numbers)[column];
        }
        return sum;
    }

    private static JointMotion[] Motions(double[] values, double[] speeds, double time) =>
        [.. values.Zip(speeds, (value, speed) => new JointMotion(value + speed * time, speed, 0))];

    private sealed class Vacuum : IMedium
    {
        public MediumAtPoint At(Vector3D point, double time) => default;
    }
}
