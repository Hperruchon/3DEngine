using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Ground;

// A motion on the ground whose numbers settled, or the reason why there are none (docs/design/sheets/sol-chocs-marche.md, section 6.3).
public static class GroundRun
{
    // The first run has steps of 1 ms or less, and each next run has two times more steps. The last one has steps of 1/8 of the first ones.
    private const double LongestStep = 0.001;
    private const int MostTimes = 8;

    // The first run has at least this count of steps in the shortest time in which an order or a floor changes.
    private const double StepsInShortest = 8;

    // The largest difference between the work and the change of the energy, and the largest work of the corrections, as parts of the largest energy. The speed of
    // the whole machine is not in this energy: it would hide the error of a part. A machine that stands gets the work of its weight over 0.001 mm.
    private const double EnergyError = 0.01;
    private const double CorrectionError = 0.001;
    private const double SmallMove = 1e-6;

    // A point that never comes nearer than this has this lowest gap, in m. All other points are far, so nothing comes near.
    private const double Far = 1;

    // shortest  the shortest time in which an order or a floor changes, in s, or the duration when nothing changes. A floor that shakes one time in each step
    //           stands still for the calculation. An order that jumps is not for this run.
    // margins   for each number, the distance to the limit that decides the word.
    // read      sees each piece in its order, and it writes the numbers that decide the word. Each run starts with a list of 0.
    // stop      the caller has the clock. A limit in seconds here would give another word on a slow machine.
    public static SettledMotion Of(
        GroundStep motion, GroundState start, double duration, double shortest, IReadOnlyList<double> margins, Action<GroundPiece, double[]> read, CancellationToken stop = default)
    {
        if (!(duration > 0 && double.IsFinite(duration) && shortest > 0) || !margins.All(margin => margin >= 0))
            throw new ArgumentException("A motion takes more than 0 s, and a margin is 0 or more.");

        var first = (long)Math.Ceiling(duration / Math.Min(LongestStep, shortest / StepsInShortest) * (1 - 1e-12));
        double[]? before = null;
        var changes = Array.Empty<double>();

        // One number more: the lowest gap of a point that comes down, and its limit is the plane. A point that passes near its plane can touch it in the true
        // motion, so this gap must also settle: a machine with a landing that no run saw has no number.
        var count = margins.Count;
        for (var times = 1; ; times *= 2)
        {
            var result = new double[count];
            var fault = Run(motion, start, duration, first * times, result, read, stop, out var lowest);
            double[] settling = [.. result, lowest];
            var lastChanges = changes;
            changes = before is null ? [] : [.. settling.Zip(before, (now, last) => Math.Abs(now - last))];

            // A run whose energy has too large an error has numbers to compare, but it is never the last one. Two runs can agree by accident, so the rule of
            // the held machines asks for three.
            if (fault is null && lastChanges.Length > 0 && margins.Append(lowest).Select((margin, i) => SettledMotion.HasSettled(changes[i], lastChanges[i], margin)).All(settled => settled))
                return new(result, changes[..count], first * times, motion.Status, null);
            if (fault is MotionFault.Stopped or MotionFault.UnknownValue or MotionFault.Shock or MotionFault.Twist || times == MostTimes)
                return new(null, [.. changes.Take(count)], first * times, ValueState.Unknown, fault ?? MotionFault.NotSettled);
            if (fault is null or MotionFault.Energy)
                before = settling;
            else
                (before, changes) = (null, []);
        }
    }

    private static MotionFault? Run(
        GroundStep motion, GroundState start, double duration, long steps, double[] numbers, Action<GroundPiece, double[]> read, CancellationToken stop, out double lowest)
    {
        lowest = Far;
        var (state, first) = (start, motion.Kinetic(start));
        var (work, corrections, largest, error) = (0.0, 0.0, motion.OwnKinetic(start), 0.0);
        for (var i = 1L; i <= steps; i++)
        {
            if (stop.IsCancellationRequested)
                return MotionFault.Stopped;
            // The time of a step comes from its number. A sum would add the small errors of each step (section 5).
            var time = start.Time + duration * i / steps;
            if (motion.Next(state, time, out var fault) is not { } pieces)
                return fault;
            foreach (var piece in pieces)
            {
                // A landing has no bounce and no second start, so what comes after it proves nothing.
                if (piece.IsLanding)
                    return MotionFault.Shock;
                if (piece.HasUnknownTwist)
                    return MotionFault.Twist;
                read(piece, numbers);
                lowest = Math.Min(lowest, piece.LowestGap);
                state = piece.End;
                work += piece.Work.Weight + piece.Work.Pushes;
                corrections += Math.Abs(piece.Work.Corrections);
                largest = Math.Max(largest, Math.Max(motion.OwnKinetic(state), Math.Abs(work)));
                error = Math.Max(error, Math.Abs(piece.Kinetic - first - work));
            }
        }
        if (!numbers.All(double.IsFinite))
            return MotionFault.TooLarge;
        var small = motion.WeightSize * SmallMove;
        return error <= EnergyError * largest + small && corrections <= CorrectionError * largest + small ? null : MotionFault.Energy;
    }
}
