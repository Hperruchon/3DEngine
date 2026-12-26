using Design.Values;

namespace Design.Mechanics.Motors;

// An effort that a motor cannot give for longer than a time, in s: the setting of its protection, or a line of its sheet. Before this time, the limit does nothing.
//
// Effort  the low side is for "good" and the high side for "refused".
public readonly record struct TimedLimit(LowHigh Effort, double Seconds)
{
    // The usual spread of an effort of a motor, when its sheet has no tolerance (docs/design/registry.md, section 11.3).
    private const double Spread = 0.1;

    public static LowHigh WithSpread(double effort) => WithSpread(effort, effort);

    private static LowHigh WithSpread(double least, double most) => new((1 - Spread) * least, null, (1 + Spread) * most, ValueState.Sheet);

    // A protection that cuts when the effort is above a part of the blocked effort.
    public static TimedLimit PartOfBlocked(MotorRow row, double part, double seconds) => new(WithSpread(part * row.BlockedEffort), seconds);

    // A protection that cuts above a current. Printed is the effort for each ampere that the sheet prints: it can disagree with the one of the row. The free current
    // gives no effort.
    public static TimedLimit Current(MotorRow row, double amperes, double printed, double seconds)
    {
        var useful = amperes - row.FreeCurrent;
        return new(WithSpread(useful * Math.Min(printed, row.EffortForEachAmpere), useful * Math.Max(printed, row.EffortForEachAmpere)), seconds);
    }

    // The word of this limit alone, for the efforts one after the other. Null: the limit does not act.
    public Verdict? Word(params IReadOnlyList<(double Effort, double Seconds)> efforts)
    {
        if (!IsKnown(Effort))
            return Verdict.NotVerified;
        // The times are sums, and a rounding must not hide a limit that acts.
        var least = Seconds * (1 - 1e-9);
        return EffortInTime.LongestAbove(efforts, Effort.High!.Value) >= least ? Verdict.Refused
            : EffortInTime.LongestAbove(efforts, Effort.Low!.Value) >= least ? Verdict.Depends
            : efforts.Sum(part => part.Seconds) >= least ? Effort.State <= ValueState.Supposed ? Verdict.Depends : Verdict.Good : null;
    }

    private static bool IsKnown(LowHigh limit) => limit is { Low: not null, High: not null, State: > ValueState.Unconfirmed };

    internal static Verdict WordOf(double effort, LowHigh limit) =>
        !IsKnown(limit) ? Verdict.NotVerified
            : Math.Abs(effort) <= limit.Low ? limit.State <= ValueState.Supposed ? Verdict.Depends : Verdict.Good
            : Math.Abs(effort) <= limit.High ? Verdict.Depends : Verdict.Refused;
}

// An effort that a motor permits for a short time, that the person typed: it is a store of effort x effort x time.
public readonly record struct ShortEffort(double Effort, double Seconds);

// The word for the efforts of a motor in the time of a motion (docs/design/sheets/pieces-reliees.md, section 4). It comes from the highest effort, also of a motor
// that stands still. A mean effort never gives a word: it hides the highest one.
public static class EffortInTime
{
    // efforts  a part with 0 s is a hold with no known time: it can end at once, or never.
    // status   the weakest state of the efforts. A supposed effort never gives "good".
    // rated    the effort that the motor gives with no end. Null: nobody knows it.
    // timed    the limits that need a time. A setting of a protection can also be below the rated effort. A short effort above the rated one, and below them
    //          all, has no known time.
    // noEnd    the program says that this effort has no end.
    public static Verdict Word(IReadOnlyList<(double Effort, double Seconds)> efforts, ValueState status, LowHigh? rated, IReadOnlyList<TimedLimit> timed, bool noEnd,
        ShortEffort? shortEffort = null)
    {
        if (efforts.Count == 0 || status <= ValueState.Unconfirmed || rated is null || !efforts.All(part => double.IsFinite(part.Effort) && part.Seconds >= 0))
            return Verdict.NotVerified;
        var highest = efforts.Max(part => Math.Abs(part.Effort));
        double? held = efforts.Where(part => part.Seconds == 0).Max(part => (double?)Math.Abs(part.Effort));
        var most = status == ValueState.Supposed ? Verdict.Depends : Verdict.Good;
        var word = TimedLimit.WordOf(highest, rated);
        if (word is (Verdict.Refused or Verdict.Depends) && !noEnd)
        {
            word = shortEffort is { } typed && !(held > rated.Low) && highest <= typed.Effort
                && efforts.Sum(part => part.Effort * part.Effort * part.Seconds) <= typed.Effort * typed.Effort * typed.Seconds ? Verdict.Good : Verdict.Depends;
        }
        // A limit that does not act in the motion can act in the hold.
        Verdict[] words = [most, word, .. timed.Select(limit => noEnd ? TimedLimit.WordOf(highest, limit.Effort)
            : (limit.Word(efforts) ?? Verdict.Good) is var acts && acts == Verdict.Good && held is { } hold && TimedLimit.WordOf(hold, limit.Effort) != Verdict.Good ? Verdict.Depends : acts)];
        return words.Contains(Verdict.NotVerified) ? Verdict.NotVerified : Verdicts.Worst(words);
    }

    // The longest time in which the effort stays above a limit.
    public static double LongestAbove(IReadOnlyList<(double Effort, double Seconds)> efforts, double limit)
    {
        var (longest, now) = (0.0, 0.0);
        foreach (var (effort, seconds) in efforts)
        {
            now = Math.Abs(effort) > limit ? now + seconds : 0;
            longest = Math.Max(longest, now);
        }
        return longest;
    }

    // A stepper that is asked for more than its curve loses its place at once. With no curve, or above its last speed, nobody knows it.
    public static Verdict StepperWord(SpeedLine? curve, double effort, double speed) =>
        curve is null || !(Math.Abs(speed) <= curve.LastSpeed) || double.IsNaN(effort) ? Verdict.NotVerified
            : Math.Abs(effort) > curve.At(Math.Abs(speed)).Effort ? Verdict.Refused : Verdict.Good;
}
