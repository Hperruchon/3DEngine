using Design.Values;

namespace Design.Electric;

// One row of the time table of a fuse: from this part of its rating up to the next row, it opens in LongestSeconds at most.
public readonly record struct FuseRow(double Percent, double LongestSeconds);

// The largest long current of the fuse in warm air, from its sheet.
public readonly record struct FuseInAir(double Celsius, double Amps);

// A fuse of one model. Rows go from the smallest percent to the largest one, and InAir from the coldest air to the hottest one.
public sealed record FuseModel(double Amps, double MostVolts, double BreakingAmps, IReadOnlyList<FuseRow> Rows, IReadOnlyList<FuseInAir> InAir)
{
    // The time of the last row that the current reaches. Infinite: the fuse never opens.
    public double LongestSeconds(double amps)
        => Rows.LastOrDefault(row => CircuitChecks.AtMost(row.Percent, amps / Amps * 100), new(0, double.PositiveInfinity)).LongestSeconds;

    // The straight line between two rows. The curve of a fuse is below it.
    public double StraightLineSeconds(double amps)
    {
        var (percent, seconds) = (amps / Amps * 100, LongestSeconds(amps));
        var next = Rows.FirstOrDefault(row => !CircuitChecks.AtMost(row.Percent, percent));
        if (next.Percent == 0 || double.IsInfinity(seconds))
            return seconds;
        var from = Rows.Last(row => CircuitChecks.AtMost(row.Percent, percent));
        return seconds + (percent - from.Percent) / (next.Percent - from.Percent) * (next.LongestSeconds - seconds);
    }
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

    // Tests 3 and 4: a short circuit at an end of the wire gives a current from the lowest to the highest one, and the fuse must open before the
    // wire is damaged. SupportsLong says if the wire supports a current with no limit of time.
    public static Verdict ShortCircuit(IReadOnlyList<FuseModel> models, double lowestAmps, double highestAmps, Func<double, double> secondsOfWire, Func<double, Verdict> supportsLong)
        => EachModel(models, fuse =>
        {
            var word = Verdict.Good;
            for (var i = -1; i < fuse.Rows.Count; i++)
            {
                // Below the first row, the fuse never opens.
                var from = Math.Max(lowestAmps, i < 0 ? 0 : fuse.Rows[i].Percent / 100 * fuse.Amps);
                var next = i + 1 < fuse.Rows.Count ? fuse.Rows[i + 1].Percent / 100 * fuse.Amps : double.PositiveInfinity;
                var to = Math.Min(highestAmps, next);
                // A current that is equal to the next row belongs to it.
                if (from > highestAmps || CircuitChecks.AtMost(next, from))
                    continue;
                var seconds = i < 0 ? double.PositiveInfinity : fuse.Rows[i].LongestSeconds;
                // The wire supports less time when the current is larger, so the end of the row decides.
                if (secondsOfWire(to) >= seconds || supportsLong(to) == Verdict.Good)
                    continue;
                word = Verdict.Depends;
                // A wire that is damaged before the straight line has no protection. Above 5 s, the wire loses heat, so its time alone proves nothing.
                for (var step = 0; step <= 17; step++)
                {
                    var amps = from + (to - from) * step / 17;
                    var ofWire = secondsOfWire(amps);
                    if (ofWire < fuse.StraightLineSeconds(amps) && (ofWire <= 5 || supportsLong(amps) == Verdict.Refused))
                        return Verdict.Refused;
                }
            }
            return word;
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
