using Design.Values;

namespace Design.Mechanics.Motion;

// The numbers of a motion that settled, or the reason why there are none (docs/design/sheets/pieces-reliees.md, section 3.12).
//
// Numbers  null when Fault has a reason. A number that did not settle never comes out.
// Changes  how much each number changed when the step became half as long the last time: the error is smaller. Empty: no two runs came to their end.
// Apart    how far each number is from the one of a run whose steps do not fall on the same instants. Empty when Fault has a reason, 0 when no number is above its margin: then nothing is late. A driver that starts to brake at the limit
//          of a step does it at the same instant with steps that are half as long: the changes are small, and the numbers are still false (E307).
// Steps    the count of steps of the last run.
// Status   the weakest state of the numbers that the joints feel.
public sealed record SettledMotion(double[]? Numbers, double[] Changes, long Steps, ValueState Status, MotionFault? Fault)
{
    public double[] Apart { get; init; } = [];

    // The first run has 8 steps in the shortest part of the motion, and each next run has two times more steps. A number needs 3 runs, so the third one has
    // 4 times more steps. No run has more steps in a second than the limit.
    private const double FirstSteps = 8;
    private const long ThirdRun = 4;
    private const double StepsPerSecond = 32768;

    // A number has settled when its last change is below this part of its margin and at least 1.5 times smaller than the change before. The change before is
    // below the whole margin: after a large change, a small one can be an accident.
    private const double PartOfMargin = 0.1;
    private const double Decrease = 1.5;

    // Below this part of the margin, a change can be the rounding, which does not decrease.
    private const double PartOfMarginThatIsNothing = 0.001;

    // The part of the steps of the last run that the run of Apart has: it is not 1/2, 1/4 or 1/8, so only a few of its instants are the same.
    private const double OtherSteps = 11.0 / 32;

    // The largest difference between the work and the change of the energy, as a part of the largest of them (check 2).
    private const double EnergyError = 0.01;
    private const double Rounding = 1e-9;

    // The motion of some seconds, with smaller steps until the numbers settle.
    //
    // ends      the instants when an order or an outside force changes at once, in s from the start, and at last the end of the motion. Each one is the limit
    //           of a step: a push that starts inside a step gives a false number, and the number settles.
    // shortest  the shortest time in which an order or an outside force changes little by little, in s, or the duration when they are constant. A push that
    //           comes and goes in less than a step is 0 for the calculation, and the step cannot see it. A force that depends on the place changes too. It must
    //           never jump at a place: nobody knows the instant, and a false number settles. Its source spreads the jump over a width, and the shortest time
    //           is at most 1/3 of the time that a part takes to go through this width.
    //           The friction and the stops of the joints jump too, but the step finds their instants.
    // margins   for each number, the distance to the limit that decides the word.
    // read      sees each part of each step in its order, and it writes the numbers that decide the word: a place at the end, the largest effort. Each run starts
    //           with a list of 0.
    // stop      the caller has the clock. A limit in seconds here would give another word on a slow machine.
    public static SettledMotion Of(
        MotionStep motion, MotionState start, IReadOnlyList<double> ends, double shortest, IReadOnlyList<double> margins, Action<StepResult, double[]> read, CancellationToken stop = default)
    {
        double[] parts = [.. ends.Select((end, i) => i == 0 ? end : end - ends[i - 1])];
        if (parts.Length == 0 || !parts.All(part => part > 0 && double.IsFinite(part)) || !(shortest > 0))
            throw new ArgumentException("Each part of a motion takes more than 0 s, and the instants are in their order.", nameof(ends));

        shortest = Math.Min(shortest, parts.Min());
        double[] first = [.. parts.Select(part => Math.Ceiling(part * FirstSteps / shortest))];
        var inOneSecond = parts.Zip(first, (part, count) => count / part).Max();
        if (inOneSecond * ThirdRun > StepsPerSecond)
            return new(null, [], 0, ValueState.Unknown, MotionFault.TooFast);

        double[]? before = null;
        var changes = Array.Empty<double>();
        for (var times = 1L; ; times *= 2)
        {
            var numbers = new double[margins.Count];
            var steps = (long)first.Sum() * times;
            var fault = Run(motion, start, [.. parts.Zip(first, (part, count) => (part, (long)count * times))], numbers, read, stop, out var status);

            // A run whose energy has too large an error has numbers to compare, but it is never the last one. Another fault stops a run before its end.
            if (fault is null or MotionFault.Energy)
            {
                var lastChanges = changes;
                changes = before is null ? [] : [.. numbers.Zip(before, (now, last) => Math.Abs(now - last))];
                before = numbers;
                if (fault is null && lastChanges.Length > 0 && margins.Select((margin, i) => HasSettled(changes[i], lastChanges[i], margin)).All(settled => settled))
                {
                    var others = new double[margins.Count];
                    if (numbers.Zip(margins, (number, margin) => Math.Abs(number) <= margin).All(small => small))
                        return new(numbers, changes, steps, status, null) { Apart = others };
                    var why = Run(motion, start, [.. parts.Zip(first, (part, count) => (part, (long)Math.Ceiling(count * times * OtherSteps)))], others, read, stop, out _);
                    if (why is MotionFault.Stopped)
                        return new(null, changes, steps, ValueState.Unknown, why);
                    return new(numbers, changes, steps, status, null)
                    {
                        // A run that does not come to its end says nothing of the error.
                        Apart = [.. numbers.Zip(others, (one, other) => why is null or MotionFault.Energy ? Math.Abs(one - other) : double.PositiveInfinity)],
                    };
                }
            }
            else
            {
                (before, changes) = (null, []);
            }

            // More steps do not help the first two.
            if (fault is MotionFault.Stopped or MotionFault.UnknownValue || inOneSecond * times * 2 > StepsPerSecond)
                return new(null, changes, steps, ValueState.Unknown, fault ?? MotionFault.NotSettled);
        }
    }

    internal static bool HasSettled(double change, double last, double margin) =>
        last <= margin && (change <= PartOfMargin * margin && change * Decrease <= last || change <= PartOfMarginThatIsNothing * margin);

    // One run, with equal steps in each part.
    private static MotionFault? Run(
        MotionStep motion, MotionState start, (double Duration, long Steps)[] parts, double[] numbers, Action<StepResult, double[]> read, CancellationToken stop, out ValueState status)
    {
        status = ValueState.Standard;
        var (state, first) = (start, 0.0);
        var (gross, largest, error) = (0.0, 0.0, 0.0);
        var works = new double[7];
        foreach (var (time, size) in EachStep(start.Time, parts))
        {
            if (stop.IsCancellationRequested)
                return MotionFault.Stopped;
            // The time comes from the start of its part and does not add up: many small errors would put a step on the two sides of an instant of the ends.
            if (motion.Next(state with { Time = time }, size, out var fault) is not { } partsOfStep)
                return fault;
            if (ReferenceEquals(state, start))
                first = motion.Kinetic(start);
            foreach (var step in partsOfStep)
            {
                read(step, numbers);
                status = step.Status < status ? step.Status : status;
                state = step.End;

                gross += step.Work.Gross;
                double[] more = [step.Work.Weight, step.Work.Springs, step.Work.Outside, step.Work.Dampers, step.Work.Friction, step.Work.Motors, step.Work.Shocks];
                for (var i = 0; i < works.Length; i++)
                {
                    works[i] += more[i];
                    largest = Math.Max(largest, Math.Abs(works[i]));
                }
                largest = Math.Max(largest, step.Kinetic);
                error = Math.Max(error, Math.Abs(step.Kinetic - first - works.Sum()));
            }
        }
        if (!numbers.All(double.IsFinite))
            return MotionFault.TooLarge;
        return error <= EnergyError * largest + Rounding * gross ? null : MotionFault.Energy;
    }

    private static IEnumerable<(double Time, double Size)> EachStep(double start, (double Duration, long Steps)[] parts)
    {
        foreach (var (duration, steps) in parts)
        {
            for (var i = 0L; i < steps; i++)
                yield return (start + duration * i / steps, duration / steps);
            start += duration;
        }
    }
}
