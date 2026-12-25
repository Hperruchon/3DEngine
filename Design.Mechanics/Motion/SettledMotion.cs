using Design.Values;

namespace Design.Mechanics.Motion;

// The numbers of a motion that settled, or the reason why there are none (docs/design/sheets/pieces-reliees.md, section 3.12).
//
// Numbers  null when Fault has a reason. A number that did not settle never comes out.
// Changes  how much each number changed when the step became half as long the last time: the error is smaller. Empty: no two runs came to their end.
// Steps    the count of steps of the last run.
// Status   the weakest state of the numbers that the joints feel.
public sealed record SettledMotion(double[]? Numbers, double[] Changes, long Steps, ValueState Status, MotionFault? Fault)
{
    // The first run has 8 steps in the shortest part of the motion, and each next run has two times more steps. There are at least 3 runs.
    private const long FirstSteps = 8;
    private const long LeastRuns = 3;
    private const double StepsPerSecond = 32768;

    // A number has settled when its last change is below this part of its margin and at least 1.5 times smaller than the change before. The change before is
    // below the whole margin: after a large change, a small one can be an accident.
    private const double PartOfMargin = 0.1;
    private const double Decrease = 1.5;

    // Below this part of the margin, a change can be the rounding, which does not decrease.
    private const double PartOfMarginThatIsNothing = 0.001;

    // The largest difference between the work and the change of the energy, as a part of the largest of them (check 2).
    private const double EnergyError = 0.01;
    private const double Rounding = 1e-9;

    // The motion of some seconds, with smaller steps until the numbers settle.
    //
    // shortest  the shortest time in which an order or an outside force changes, in s, or the duration when they do not change with the time. A push that
    //           goes back and forth in less than a step is 0 for the calculation, and the step cannot see it.
    // margins   for each number, the distance to the limit that decides the word.
    // read      sees each step in its order, and it writes the numbers that decide the word: a place at the end, the largest effort. Each run starts
    //           with a list of 0.
    // stop      the caller has the clock. A limit in seconds here would give another word on a slow machine.
    public static SettledMotion Of(
        MotionStep motion, MotionState start, double duration, double shortest, IReadOnlyList<double> margins, Action<StepResult, double[]> read, CancellationToken stop = default)
    {
        if (!(shortest > 0 && duration >= shortest && double.IsFinite(duration)))
            throw new ArgumentException("A motion and its shortest part take more than 0 s, and the part is not longer than the motion.", nameof(duration));

        var steps = FirstSteps;
        while (steps * shortest < FirstSteps * duration)
        {
            if (steps > duration * StepsPerSecond)
                return new(null, [], 0, ValueState.Unknown, MotionFault.TooFast);
            steps *= 2;
        }

        double[]? before = null;
        var changes = Array.Empty<double>();
        for (var run = 1; ; run++, steps *= 2)
        {
            var numbers = new double[margins.Count];
            var fault = Run(motion, start, duration, steps, numbers, read, stop, out var status);

            // A run whose energy has too large an error has numbers to compare, but it is never the last one. Another fault stops a run before its end.
            if (fault is null or MotionFault.Energy)
            {
                var lastChanges = changes;
                changes = before is null ? [] : [.. numbers.Zip(before, (now, last) => Math.Abs(now - last))];
                before = numbers;
                if (fault is null && lastChanges.Length > 0 && margins.Select((margin, i) => HasSettled(changes[i], lastChanges[i], margin)).All(settled => settled))
                    return new(numbers, changes, steps, status, null);
            }
            else
            {
                (before, changes) = (null, []);
            }

            // More steps do not help the first two.
            if (fault is MotionFault.Stopped or MotionFault.UnknownValue || run >= LeastRuns && steps * 2 > duration * StepsPerSecond)
                return new(null, changes, steps, ValueState.Unknown, fault ?? MotionFault.NotSettled);
        }
    }

    private static bool HasSettled(double change, double last, double margin) =>
        last <= margin && (change <= PartOfMargin * margin && change * Decrease <= last || change <= PartOfMarginThatIsNothing * margin);

    // One run with equal steps.
    private static MotionFault? Run(
        MotionStep motion, MotionState start, double duration, long steps, double[] numbers, Action<StepResult, double[]> read, CancellationToken stop, out ValueState status)
    {
        status = ValueState.Standard;
        var (state, first) = (start, 0.0);
        var (weight, springs, outside, dampers, gross, largest, error) = (0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
        for (var i = 0L; i < steps; i++)
        {
            if (stop.IsCancellationRequested)
                return MotionFault.Stopped;
            if (motion.Next(state, duration / steps, out var fault) is not { } step)
                return fault;
            if (i == 0)
                largest = first = motion.Kinetic(start);
            read(step, numbers);
            status = step.Status < status ? step.Status : status;
            state = step.End;

            weight += step.Work.Weight;
            springs += step.Work.Springs;
            outside += step.Work.Outside;
            dampers += step.Work.Dampers;
            gross += step.Work.Gross;
            foreach (var term in new[] { step.Kinetic, Math.Abs(weight), Math.Abs(springs), Math.Abs(outside), Math.Abs(dampers) })
                largest = Math.Max(largest, term);
            error = Math.Max(error, Math.Abs(step.Kinetic - first - (weight + springs + outside + dampers)));
        }
        if (!numbers.All(double.IsFinite))
            return MotionFault.TooLarge;
        return error <= EnergyError * largest + Rounding * gross ? null : MotionFault.Energy;
    }
}
