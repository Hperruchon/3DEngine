using Design.Values;

namespace Design.Electric;

// One row of the time table of a fuse. At this part of its rating it opens between the two times.
public readonly record struct FuseRow(double Percent, double ShortestSeconds, double LongestSeconds);

// The largest long current of the fuse in warm air, from its sheet.
public readonly record struct FuseInAir(double Celsius, double Amps);

// A fuse of one model. Rows go from the smallest percent to the largest one, and InAir from the coldest air to the hottest one.
public sealed record FuseModel(double Amps, double MostVolts, double BreakingAmps, IReadOnlyList<FuseRow> Rows, IReadOnlyList<FuseInAir> InAir)
{
    // The time of the last row that the current reaches. Infinite: the fuse never opens.
    public double LongestSeconds(double amps) => LastRow(amps)?.LongestSeconds ?? double.PositiveInfinity;

    // Not more than the time of any fuse of this model: the shortest time of the first row above the current. 0 above the last row.
    public double ShortestSeconds(double amps)
        => LastRow(amps) is null ? double.PositiveInfinity : Rows.FirstOrDefault(row => CircuitChecks.AtMost(amps / Amps * 100, row.Percent)).ShortestSeconds;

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
    private const double NearSource = 175;
    private const double NearSourceInABox = 1000;

    // A supply has a largest current in its sheet. A battery has a resistance, and it gives the most power at half of its voltage. A source with
    // none of the two in its sheet always needs a fuse.
    public static bool IsNeeded(double fullVolts, double? lowOhm, double? mostAmps)
        => (mostAmps ?? fullVolts / lowOhm) is not { } amps || !CircuitChecks.AtMost(amps, LimitedAmps)
            || !CircuitChecks.AtMost(mostAmps is null ? fullVolts * amps / 4 : fullVolts * amps, LimitedVoltAmps);

    public static Verdict DistanceToSource(double millimetres, bool inAClosedBox) => CircuitChecks.AtMost(millimetres, NearSource) ? Verdict.Good
        : inAClosedBox && CircuitChecks.AtMost(millimetres, NearSourceInABox) ? Verdict.Depends : Verdict.Refused;

    // Test 1: the normal current, as root mean square.
    public static Verdict NormalCurrent(IReadOnlyList<FuseModel> models, double amps, double air) => EachModel(models, fuse =>
    {
        // Between two rows of the air, the true limit is between their two numbers.
        FuseInAir[] rows = [new(SheetCelsius, fuse.Amps), .. fuse.InAir];
        if (rows.FirstOrDefault(row => air <= row.Celsius) is not { Amps: > 0 } warmer)
            return Verdict.NotVerified;
        var colder = rows.LastOrDefault(row => row.Celsius <= air, rows[0]);
        return CircuitChecks.AtMost(amps, GoodPart * warmer.Amps) ? Verdict.Good
            : !CircuitChecks.AtMost(amps, RefusedPart * colder.Amps) ? Verdict.Refused : Verdict.Depends;
    });

    // A peak of the normal current can open the fuse. Each part takes a share of the time that the fuse supports its current, and the shares of parts
    // that follow each other add. "Good": they stay below 1 with the shortest times. "Refused": they pass 1 with the longest times. Between two
    // peaks the fuse cools, and test 1 looks at the mean of the cycle.
    public static Verdict Peaks(IReadOnlyList<FuseModel> models, IReadOnlyList<CurrentPart> cycle) => EachModel(models, fuse =>
    {
        double Most(Func<double, double> seconds)
        {
            // Two turns: a peak can go from the end of the cycle to its start. A cycle with no pause opens the fuse.
            var (most, now) = (0.0, 0.0);
            foreach (var part in cycle.Concat(cycle))
            {
                now = double.IsInfinity(seconds(part.Amps)) ? 0 : now + part.Seconds / seconds(part.Amps);
                most = Math.Max(most, now);
            }
            return cycle.Any(part => double.IsInfinity(seconds(part.Amps))) ? most : double.PositiveInfinity;
        }
        return Most(fuse.ShortestSeconds) < 1 ? Verdict.Good : Most(fuse.LongestSeconds) > 1 ? Verdict.Refused : Verdict.Depends;
    });

    // Tests 3 and 4: a short circuit gives a current from the lowest to the highest one, and the fuse must open before the wire is damaged. "Good": it does
    // for each current. "Refused": it does for none. SupportsLong says if the wire supports a current with no limit of time.
    public static Verdict ShortCircuit(IReadOnlyList<FuseModel> models, double lowestAmps, double highestAmps, Func<double, double> secondsOfWire, Func<double, Verdict> supportsLong)
        => !CircuitChecks.AtMost(lowestAmps, highestAmps) ? throw new ArgumentException("The lowest current is above the highest one.") : EachModel(models, fuse =>
        {
            var (isGood, isRefused) = (true, true);
            for (var i = -1; i < fuse.Rows.Count; i++)
            {
                // Below the first row, the fuse never opens.
                var from = Math.Max(lowestAmps, i < 0 ? 0 : fuse.Rows[i].Percent / 100 * fuse.Amps);
                var next = i + 1 < fuse.Rows.Count ? fuse.Rows[i + 1].Percent / 100 * fuse.Amps : double.PositiveInfinity;
                // A current that is equal to the next row belongs to it.
                if (from > highestAmps || CircuitChecks.AtMost(next, from))
                    continue;
                // The wire supports less time when the current is larger, so the end of the interval decides for "good".
                var to = Math.Min(highestAmps, next);
                isGood &= secondsOfWire(to) >= (i < 0 ? double.PositiveInfinity : fuse.Rows[i].LongestSeconds) || supportsLong(to) == Verdict.Good;
                // The time of the fuse is between the two rows. So only a wire that is damaged before the time of the next row has no protection, and the
                // start of the interval decides. Above 5 s, the wire loses heat, so its time alone proves nothing.
                var ofWire = secondsOfWire(from);
                isRefused &= i + 1 < fuse.Rows.Count && ofWire < fuse.Rows[i + 1].LongestSeconds && (ofWire <= HeatStays || supportsLong(from) == Verdict.Refused);
            }
            return isGood ? Verdict.Good : isRefused ? Verdict.Refused : Verdict.Depends;
        });

    // Test 5: the full voltage. Test 6: the largest current that a short circuit can give.
    public static Verdict Opens(IReadOnlyList<FuseModel> models, double fullVolts, double highestAmps) => EachModel(models, fuse
        => CircuitChecks.AtMost(fullVolts, fuse.MostVolts) && CircuitChecks.AtMost(highestAmps, fuse.BreakingAmps) ? Verdict.Good : Verdict.Refused);

    private static Verdict EachModel(IReadOnlyList<FuseModel> models, Func<FuseModel, Verdict> word)
    {
        var words = models.Select(word).Distinct().ToArray();
        return words.Length == 1 ? words[0] : words.Length == 0 || words.Contains(Verdict.NotVerified) ? Verdict.NotVerified : Verdict.Depends;
    }
}
