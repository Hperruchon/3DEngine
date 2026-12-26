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

    // The steps between two reports of the progress.
    public const int StepsInSlice = 250;

    // shortest  the shortest time in which an order or a floor changes, in s, or the duration when nothing changes. A floor that shakes one time in each step
    //           stands still for the calculation. An order that jumps is not for this run.
    // margins   for each number, the distance to the limit that decides the word.
    // read      sees each piece in its order, and it writes the numbers that decide the word. Each run starts with a list of 0.
    // stop      the caller has the clock. A limit in seconds here would give another word on a slow machine.
    // tell      gets the part of the work that is done, from 0 to 1, after each slice. A slice is a count of whole steps, and its size changes no number (section 5).
    public static SettledMotion Of(
        GroundMotion motion, GroundState start, double duration, double shortest, IReadOnlyList<double> margins, Action<GroundPiece, double[]> read, CancellationToken stop = default,
        Action<double>? tell = null, int slice = StepsInSlice)
    {
        if (!(duration > 0 && double.IsFinite(duration) && shortest > 0) || !margins.All(margin => margin >= 0) || slice < 1)
            throw new ArgumentException("A motion takes more than 0 s, a margin is 0 or more, and a slice has one step or more.");

        var first = (long)Math.Ceiling(duration / Math.Min(LongestStep, shortest / StepsInShortest) * (1 - 1e-12));
        if ((double)first * motion.PointCount > MostGaps)
            return new(null, [], 0, ValueState.Unknown, MotionFault.Limits);
        var before = default((double[] Numbers, Dictionary<int, double[]> Lowest)?);
        var (changes, passes) = (default(double[]), new Dictionary<int, double[]>());
        var hits = new List<int>();

        // A point that passes near its plane can touch it in the true motion, so its lowest gaps must also settle, and their limit is the plane: a machine with a
        // landing that no run saw has no number. One lowest gap for the whole machine would hide a pass with a larger error.
        var count = margins.Count;
        for (var times = 1; ; times *= 2)
        {
            var (result, lowest) = (new double[count], new Dictionary<int, double[]>());
            var (lastChanges, lastPasses, lastHits) = (changes, passes, hits);
            hits = [];
            var fault = Run(motion, start, duration, first, times, result, lowest, hits, read, stop, tell, slice, out var dependsOnOrder, out var hasSlowShock);

            // Two runs whose shocks are at other points, or in another order, did not see the same motion. Their numbers can agree by accident.
            if (!hits.SequenceEqual(lastHits))
                before = null;

            // A point can come down in a part of one run only: it then turns back at the end of the part, and its gap in the part beside it is compared.
            // Another list of points has no gap to compare.
            (changes, passes) = (null, []);
            if (before is { } last)
            {
                changes = Changes(result, last.Numbers);
                foreach (var (name, gaps) in lowest)
                    if (last.Lowest.TryGetValue(name, out var then))
                        passes[name] = Changes(gaps, then);
            }

            // A run whose energy has too large an error has numbers to compare, but it is never the last one. Two runs can agree by accident, so the rule of
            // the held machines asks for three.
            if (fault is null && changes is not null && lastChanges is not null && AllSettled(changes, lastChanges, margins)
                && lowest.All(own => AllSettled(passes.GetValueOrDefault(own.Key), lastPasses.GetValueOrDefault(own.Key), own.Value)))
            {
                var settled = new SettledMotion(result, changes, first * times, motion.Status, null);
                if (dependsOnOrder)
                    settled = InOther(settled, MotionFault.Shock, motion.InOrder(ShockOrder.FirstToLast), motion.InOrder(ShockOrder.LastToFirst));
                return hasSlowShock && settled.Numbers is not null ? InOther(settled, MotionFault.NotSettled, motion.WithSlowBounces()) : settled;
            }
            if (fault is MotionFault.Stopped or MotionFault.UnknownValue or MotionFault.Twist or MotionFault.Shock || times == MostTimes)
                return new(null, changes ?? [], first * times, ValueState.Unknown, fault ?? MotionFault.NotSettled);
            if (fault is null or MotionFault.Energy)
                before = (result, lowest);
            else
                (before, changes) = (null, null);
        }

        // The same motion with other shocks. The numbers stay only when none of them can move one over its limit.
        SettledMotion InOther(SettledMotion settled, MotionFault fault, params GroundMotion[] others)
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

    private static double[] Changes(double[] now, double[] then) =>
        [.. now.Zip(then, (one, other) => double.IsPositiveInfinity(one) || double.IsPositiveInfinity(other) ? 0 : Math.Abs(one - other))];

    // No list: nothing changed.
    private static bool AllSettled(double[]? changes, double[]? last, IReadOnlyList<double> margins) =>
        margins.Select((margin, i) => SettledMotion.HasSettled(changes?[i] ?? 0, last?[i] ?? 0, margin)).All(settled => settled);

    // Hits: the names of the points of each fast shock, in their order, with -1 after each one. The slow bounces before the rest are never the same in two runs.
    private static MotionFault? Run(GroundMotion motion, GroundState start, double duration, long first, int times, double[] numbers, Dictionary<int, double[]> lowest, List<int> hits,
        Action<GroundPiece, double[]> read, CancellationToken stop, Action<double>? tell, int slice, out bool dependsOnOrder, out bool hasSlowShock)
    {
        (dependsOnOrder, hasSlowShock) = (false, false);
        var (steps, hasTooMany) = (first * times, false);
        var halved = (MotionFault?)null;

        // The lowest gaps of each point while it comes down. They count when it goes up again, or at the end. A point that touches did not pass near its plane.
        // By name: the real shapes of a machine give another list of points in each step.
        var down = new Dictionary<int, List<(long At, double Gap)>>();
        void Passes(int name)
        {
            if (!down.Remove(name, out var gaps))
                return;
            foreach (var (at, gap) in gaps)
                Pass(name, at, gap);
        }
        void Pass(int name, long at, double gap)
        {
            if (!lowest.TryGetValue(name, out var own))
            {
                if ((lowest.Count + 1.0) * first > MostGaps)
                {
                    hasTooMany = true;
                    return;
                }
                lowest[name] = own = new double[first];
                Array.Fill(own, double.PositiveInfinity);
            }
            own[at] = Math.Min(own[at], gap);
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
                var at = (i - 1) / times;
                for (var point = 0; point < piece.End.Contacts.Length; point++)
                {
                    var name = piece.Name(point);
                    if (piece.HasTouched(point))
                    {
                        down.Remove(name);
                        if (piece.IsFast)
                            hits.Add(name);
                    }
                    else if (piece.LowestGaps?[point] is { } gap && !double.IsPositiveInfinity(gap))
                    {
                        if (!down.TryGetValue(name, out var gaps))
                            down[name] = gaps = [];
                        gaps.Add((at, gap));
                    }
                    else if (!piece.IsLanding)
                        Passes(name);
                }
                if (piece.End.Names is { } names)
                    foreach (var name in down.Keys.Where(name => !names.Any(own => own.Id == name)).ToArray())
                        Passes(name);
                foreach (var (name, distance) in piece.Borders ?? [])
                    Pass(name, at, distance);
                if (hasTooMany)
                    return MotionFault.Limits;
                if (piece.IsFast)
                    hits.Add(-1);
                state = piece.End;
                work += piece.Work.Weight + piece.Work.Pushes + piece.Work.Landings;
                corrections += Math.Abs(piece.Work.Corrections);
                largest = Math.Max(largest, Math.Max(motion.OwnKinetic(state), Math.Abs(work)));
                error = Math.Max(error, Math.Abs(piece.Kinetic - kinetic - work));
            }

            // The runs have 1, 2, 4 and 8 times the steps of the first one.
            if (i % slice == 0)
                tell?.Invoke((times - 1 + (double)i / first) / (2 * MostTimes - 1));
        }
        foreach (var name in down.Keys.ToArray())
            Passes(name);
        if (hasTooMany)
            return MotionFault.Limits;

        // The next run can have the same small steps, and two equal runs prove nothing. So this run is not compared.
        if (halved is not null)
            return halved;
        if (!numbers.All(double.IsFinite))
            return MotionFault.TooLarge;
        var small = motion.WeightSize * SmallMove;
        return error <= EnergyError * largest + small && corrections <= CorrectionError * largest + small ? null : MotionFault.Energy;
    }
}
