using Design.Values;

namespace Design.Electric;

// One row of the time table of a fuse. At this part of its rating it opens between the two times.
public readonly record struct FuseRow(double Percent, double ShortestSeconds, double LongestSeconds);

// The largest long current of the fuse in warm air, from its sheet.
public readonly record struct FuseInAir(double Celsius, double Amps);

// A fuse of one model. Rows go from the smallest percent to the largest one, and InAir from the coldest air to the hottest one.
public sealed record FuseModel(double Amps, double MostVolts, double BreakingAmps, IReadOnlyList<FuseRow> Rows, IReadOnlyList<FuseInAir> InAir)
{
    // A row of the table with this time, 100 hours, or a longer one holds for ever.
    private const double ForEver = 360000;

    // The largest current that each fuse of this model supports for this time. With no row for it, the rating: a fuse always holds it.
    public double SafeAmps(double seconds) => Rows.LastOrDefault(row => row.ShortestSeconds >= Math.Min(seconds, ForEver), new FuseRow(100, ForEver, ForEver)).Percent / 100 * Amps;

    // The time of the last row that the current reaches. Infinite: the fuse never opens.
    public double LongestSeconds(double amps) => LastRow(amps)?.LongestSeconds ?? double.PositiveInfinity;

    private FuseRow? LastRow(double amps) => Rows.Where(row => CircuitChecks.AtMost(row.Percent, amps / Amps * 100)).Select(row => (FuseRow?)row).LastOrDefault();
}

// The six tests of a fuse (docs/design/sheets/electronique.md, section 4.7). A fuse protects the wire. It does not protect a plug, a motor or
// a cell. A fuse with no maker name can be each model of the list, so its word holds for each one.
public static class FuseCheck
{
    // The makers advise 75 % of the rating for a long time. The table permits 110 % for 100 hours.
    private const double GoodPart = 0.75;
    private const double RefusedPart = 1.10;

    // At this part of its rating, the fuse can need 600 s to open.
    public const double LongOverload = 1.35;

    // Up to this time, a wire in a short circuit keeps its heat.
    private const double HeatStays = 5;

    // The air for which the rating is true.
    private const double SheetCelsius = 25;

    // A source below these two limits is a "limited power source" of the safety standard, and needs no fuse (section 1.2 of the sheet).
    private const double LimitedAmps = 8;
    private const double LimitedVoltAmps = 100;

    // From the plus pin of the source to its fuse, in mm. The wire has no protection there. The second limit is for a closed box or a sleeve.
    public const double NearSource = 175;
    private const double NearSourceInABox = 1000;

    // A supply has a largest current in its sheet. A battery has a resistance, and it gives the most power at half of its voltage. A source with
    // none of the two in its sheet always needs a fuse.
    public static bool IsNeeded(double fullVolts, double? lowOhm, double? mostAmps)
        => (mostAmps ?? fullVolts / lowOhm) is not { } amps || !CircuitChecks.AtMost(amps, LimitedAmps)
            || !CircuitChecks.AtMost(mostAmps is null ? fullVolts * amps / 4 : fullVolts * amps, LimitedVoltAmps);

    public static Verdict DistanceToSource(double millimetres, bool inAClosedBox) => CircuitChecks.AtMost(millimetres, NearSource) ? Verdict.Good
        : inAClosedBox && CircuitChecks.AtMost(millimetres, NearSourceInABox) ? Verdict.Depends : Verdict.Refused;

    // Test 1: the normal current, as root mean square. Its sign is only its direction.
    public static Verdict NormalCurrent(IReadOnlyList<FuseModel> models, double amps, double air) => EachModel(models, fuse
        => InAir(fuse, air) is not { } limit ? Verdict.NotVerified
            : CircuitChecks.AtMost(Math.Abs(amps), GoodPart * limit.Low) ? Verdict.Good
            : !CircuitChecks.AtMost(Math.Abs(amps), RefusedPart * limit.High) ? Verdict.Refused : Verdict.Depends);

    // The largest long current in this air. Between two rows of the sheet, the true one is between their two numbers. Null above the last row.
    private static (double Low, double High)? InAir(FuseModel fuse, double air)
    {
        FuseInAir[] rows = [new(SheetCelsius, fuse.Amps), .. fuse.InAir];
        return double.IsFinite(air) && rows.FirstOrDefault(row => air <= row.Celsius) is { Amps: > 0 } warmer ? (warmer.Amps, rows.LastOrDefault(row => row.Celsius <= air, rows[0]).Amps) : null;
    }

    // A peak of the normal current can open the fuse. "Good": the fuse stays colder than its wire that melts, also when the cycle repeats for ever.
    // "Refused": one row of the table says that the fuse opens during a peak. Warm air takes the same part from each current of the table.
    public static Verdict Peaks(IReadOnlyList<FuseModel> models, IReadOnlyList<CurrentPart> cycle, double air)
    {
        if (cycle.Any(part => !(part.Seconds >= 0 && double.IsFinite(part.Seconds) && double.IsFinite(part.Amps))) || cycle.Sum(part => part.Seconds) <= 0)
            throw new ArgumentException("Each part of a cycle has a time and a current, and the cycle has a time above 0.");
        // A motor that brakes gives its current back, and the fuse gets the same heat.
        CurrentPart[] parts = [.. cycle.Where(part => part.Seconds > 0).Select(part => part with { Amps = Math.Abs(part.Amps) })];
        return EachModel(models, fuse => InAir(fuse, air) is not { } limit ? Verdict.NotVerified
            : parts.Any(part => StaysCold(fuse with { Amps = limit.Low }, parts, part.Amps)) ? Verdict.Good
            : fuse.Rows.Any(row => Peaks(parts, amps => CircuitChecks.AtMost(row.Percent, amps / fuse.Amps * 100)).Any(peak => peak.Seconds > row.LongestSeconds)) ? Verdict.Refused
            : Verdict.Depends);
    }

    // The heat of a fuse follows the square of its current, and a past current counts less than a present one. So its temperature, as a part of the one
    // that melts it, is at most the sum of three parts. First: the level, a current that never stops. Second: what is above the level, as a mean
    // of the cycle. It counts two times, because a peak can also be cut by the start of the cycle. Third: each peak above the level, as a constant
    // current for its whole time. No pause removes heat from this sum.
    private static bool StaysCold(FuseModel fuse, CurrentPart[] cycle, double level)
    {
        double Above(double amps) => Math.Max(0, amps * amps - level * level);
        double Part(double heat, double seconds) => heat / (fuse.SafeAmps(seconds) * fuse.SafeAmps(seconds));
        var mean = cycle.Sum(part => part.Seconds * Above(part.Amps)) / cycle.Sum(part => part.Seconds);
        return Part(level * level + 2 * mean, double.PositiveInfinity) + Peaks(cycle, amps => amps > level).Sum(peak => Part(Above(peak.MostAmps), peak.Seconds)) < 1;
    }

    // The peaks of a cycle that repeats: the parts that follow each other and are in the peak. A peak can go from the end of the cycle to its start.
    private static IEnumerable<(double Seconds, double MostAmps)> Peaks(CurrentPart[] cycle, Func<double, bool> isInPeak)
    {
        var pause = Array.FindIndex(cycle, part => !isInPeak(part.Amps));
        if (pause < 0)
            return [(double.PositiveInfinity, cycle.Max(part => part.Amps))];
        List<(double Seconds, double MostAmps)> peaks = [];
        var isOn = false;
        foreach (var part in cycle[pause..].Concat(cycle[..pause]))
        {
            var wasOn = isOn;
            isOn = isInPeak(part.Amps);
            if (isOn && wasOn)
                peaks[^1] = (peaks[^1].Seconds + part.Seconds, Math.Max(peaks[^1].MostAmps, part.Amps));
            else if (isOn)
                peaks.Add((part.Seconds, part.Amps));
        }
        return peaks;
    }

    // Tests 3 and 4: a short circuit gives a current from the lowest to the highest one, and the fuse must open before the wire is damaged. "Good": it does
    // for each current. "Refused": it does for none. SupportsLong says if the wire supports a current with no limit of time. The two currents are sizes.
    public static Verdict ShortCircuit(IReadOnlyList<FuseModel> models, double lowestAmps, double highestAmps, Func<double, double> secondsOfWire, Func<double, Verdict> supportsLong)
        => !(lowestAmps >= 0 && double.IsFinite(lowestAmps) && CircuitChecks.AtMost(lowestAmps, highestAmps)) ? throw new ArgumentException("The lowest current is below 0, has no limit, or is above the highest one.") : EachModel(models, fuse =>
        {
            var (isGood, isRefused) = (true, true);
            // Rounding can put the highest current below the lowest one.
            var most = Math.Max(lowestAmps, highestAmps);
            for (var i = -1; i < fuse.Rows.Count; i++)
            {
                // Below the first row, the fuse never opens.
                var from = Math.Max(lowestAmps, i < 0 ? 0 : fuse.Rows[i].Percent / 100 * fuse.Amps);
                var next = i + 1 < fuse.Rows.Count ? fuse.Rows[i + 1].Percent / 100 * fuse.Amps : double.PositiveInfinity;
                // A current that is equal to the next row belongs to it, also when rounding makes one of them larger.
                if (!CircuitChecks.AtMost(from, most) || CircuitChecks.AtMost(next, from))
                    continue;
                // The wire supports less time when the current is larger, so the end of the interval decides for "good".
                var to = Math.Min(most, next);
                isGood &= secondsOfWire(to) >= fuse.LongestSeconds(from) || supportsLong(to) == Verdict.Good;
                // The time of the fuse is between the two rows. So only a wire that is damaged before the time of the next row has no protection, and the
                // start of the interval decides. Above 5 s, the wire loses heat, so its time alone proves nothing.
                var ofWire = secondsOfWire(from);
                isRefused &= i + 1 < fuse.Rows.Count && ofWire < fuse.Rows[i + 1].LongestSeconds && (ofWire <= HeatStays || supportsLong(from) == Verdict.Refused);
            }
            return isGood ? Verdict.Good : isRefused ? Verdict.Refused : Verdict.Depends;
        });

    // Test 5: the full voltage. Test 6: the largest current that a short circuit can give.
    public static Verdict Opens(IReadOnlyList<FuseModel> models, double fullVolts, double highestAmps) => EachModel(models, fuse
        => CircuitChecks.AtMost(Math.Abs(fullVolts), fuse.MostVolts) && CircuitChecks.AtMost(Math.Abs(highestAmps), fuse.BreakingAmps) ? Verdict.Good : Verdict.Refused);

    private static Verdict EachModel(IReadOnlyList<FuseModel> models, Func<FuseModel, Verdict> word)
    {
        var words = models.Select(word).Distinct().ToArray();
        return words.Length == 1 ? words[0] : words.Length == 0 || words.Contains(Verdict.NotVerified) ? Verdict.NotVerified : Verdict.Depends;
    }
}
