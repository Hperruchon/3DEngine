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

    // Each point has one lowest gap for each step of the first run, and there are at most this many of them (32 MB). Above, there is no number: with longer
    // parts, a low pass would hide a later one.
    private const long MostGaps = 4_000_000;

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
        if ((double)first * motion.PointCount > MostGaps)
            return new(null, [], 0, ValueState.Unknown, MotionFault.Limits);
        double[]? before = null;
        var changes = Array.Empty<double>();
        var hits = new List<int>();

        // A point that passes near its plane can touch it in the true motion, so its lowest gaps must also settle, and their limit is the plane: a machine with a
        // landing that no run saw has no number. One lowest gap for the whole machine would hide a pass with a larger error.
        var count = margins.Count;
        for (var times = 1; ; times *= 2)
        {
            var (result, lowest) = (new double[count], new double[first * motion.PointCount]);
            Array.Fill(lowest, double.PositiveInfinity);
            var (lastChanges, lastHits) = (changes, hits);
            hits = [];
            var fault = Run(motion, start, duration, first, times, result, lowest, hits, read, stop, out var dependsOnOrder, out var hasSlowShock);
            double[] settling = [.. result, .. lowest];

            // Two runs whose shocks are at other points, or in another order, did not see the same motion. Their numbers can agree by accident.
            if (!hits.SequenceEqual(lastHits))
                before = null;

            // A point can come down in a part of one run only: it then turns back at the end of the part, and its gap in the part beside it is compared.
            changes = before is null ? [] : [.. settling.Zip(before, (now, last) => double.IsPositiveInfinity(now) || double.IsPositiveInfinity(last) ? 0 : Math.Abs(now - last))];

            // A run whose energy has too large an error has numbers to compare, but it is never the last one. Two runs can agree by accident, so the rule of
            // the held machines asks for three.
            if (fault is null && changes.Length > 0 && lastChanges.Length > 0 && margins.Concat(lowest).Select((margin, i) => SettledMotion.HasSettled(changes[i], lastChanges[i], margin)).All(settled => settled))
            {
                var settled = new SettledMotion(result, changes[..count], first * times, motion.Status, null);
                if (dependsOnOrder)
                    settled = InOther(settled, MotionFault.Shock, motion.InOrder(ShockOrder.FirstToLast), motion.InOrder(ShockOrder.LastToFirst));
                return hasSlowShock && settled.Numbers is not null ? InOther(settled, MotionFault.NotSettled, motion.WithSlowBounces()) : settled;
            }
            if (fault is MotionFault.Stopped or MotionFault.UnknownValue or MotionFault.Twist or MotionFault.Shock || times == MostTimes)
                return new(null, [.. changes.Take(count)], first * times, ValueState.Unknown, fault ?? MotionFault.NotSettled);
            if (fault is null or MotionFault.Energy)
                before = settling;
            else
                (before, changes) = (null, []);
        }

        // The same motion with other shocks. The numbers stay only when none of them can move one over its limit.
        SettledMotion InOther(SettledMotion settled, MotionFault fault, params GroundStep[] others)
        {
            var most = settled.Changes;
            foreach (var one in others)
            {
                var other = Of(one, start, duration, shortest, margins, read, stop);
                if (other.Numbers is not { } numbers)
                    return other;
                most = [.. most.Select((change, i) => Math.Max(change, Math.Abs(numbers[i] - settled.Numbers![i]) + other.Changes[i]))];
            }
            return most.Zip(margins).All(pair => pair.First == 0 || pair.First < pair.Second)
                ? settled with { Changes = most }
                : new(null, most, settled.Steps, ValueState.Unknown, fault);
        }
    }

    // The word of a motion that has no numbers. When only the order of its shocks decides, or when a shock can have another answer, the word is "it depends" (section 6.5).
    public static Verdict WordWithout(MotionFault fault) => fault == MotionFault.Shock ? Verdict.Depends : Verdict.NotVerified;

    // Hits: the points of each fast shock, in their order, with -1 after each one. The slow bounces before the rest are never the same in two runs.
    private static MotionFault? Run(GroundStep motion, GroundState start, double duration, long first, int times, double[] numbers, double[] lowest, List<int> hits,
        Action<GroundPiece, double[]> read, CancellationToken stop, out bool dependsOnOrder, out bool hasSlowShock)
    {
        (dependsOnOrder, hasSlowShock) = (false, false);
        var (steps, points) = (first * times, motion.PointCount);
        var halved = (MotionFault?)null;

        // The lowest gaps of each point while it comes down. They count when it goes up again, or at the end. A point that touches did not pass near its plane.
        var down = Enumerable.Range(0, points).Select(_ => new List<(long At, double Gap)>()).ToArray();
        void Passes(int point)
        {
            foreach (var (at, gap) in down[point])
                lowest[at] = Math.Min(lowest[at], gap);
            down[point].Clear();
        }
        var (state, kinetic) = (start, motion.Kinetic(start));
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
                if (piece.HasUnknownTwist)
                    return MotionFault.Twist;
                if (piece.HasOtherAnswer)
                    return MotionFault.Shock;
                read(piece, numbers);
                halved ??= piece.Halved;
                dependsOnOrder |= piece.DependsOnOrder;
                hasSlowShock |= piece.HasSlowShock;
                var at = (i - 1) / times * points;
                for (var point = 0; point < points; point++)
                    if (piece.HasTouched(point))
                    {
                        down[point].Clear();
                        if (piece.IsFast)
                            hits.Add(point);
                    }
                    else if (piece.LowestGaps?[point] is { } gap && !double.IsPositiveInfinity(gap))
                        down[point].Add((at + point, gap));
                    else if (!piece.IsLanding)
                        Passes(point);
                if (piece.IsFast)
                    hits.Add(-1);
                state = piece.End;
                work += piece.Work.Weight + piece.Work.Pushes + piece.Work.Landings;
                corrections += Math.Abs(piece.Work.Corrections);
                largest = Math.Max(largest, Math.Max(motion.OwnKinetic(state), Math.Abs(work)));
                error = Math.Max(error, Math.Abs(piece.Kinetic - kinetic - work));
            }
        }
        for (var point = 0; point < points; point++)
            Passes(point);

        // The next run can have the same small steps, and two equal runs prove nothing. So this run is not compared.
        if (halved is not null)
            return halved;
        if (!numbers.All(double.IsFinite))
            return MotionFault.TooLarge;
        var small = motion.WeightSize * SmallMove;
        return error <= EnergyError * largest + small && corrections <= CorrectionError * largest + small ? null : MotionFault.Energy;
    }
}
