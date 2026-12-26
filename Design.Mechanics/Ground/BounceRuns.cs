using Design.Values;

namespace Design.Mechanics.Ground;

// The word of a motion on a floor whose bounce is between two ends (docs/design/sheets/sol-chocs-marche.md, section 6.7).
public static class BounceRuns
{
    // The highest bounce of a pair of surfaces that nobody measured.
    private const double Highest = 0.9;

    // Bounce: null, or a state that nobody confirmed: from 0 to 0.9. A side that nobody knows gets the same end.
    // Run: the word of the motion with one bounce, and if a part hits the ground in it. Without a shock, the bounce decides nothing and one run is enough.
    //
    // The bounces between the two ends have no run, so the word is then at most "it depends".
    public static Verdict Of(LowHigh? bounce, Func<double, (Verdict Word, bool HasShock)> run)
    {
        var isKnown = bounce is { State: > ValueState.Unconfirmed };
        var (low, high) = (isKnown ? bounce!.Low ?? 0 : 0, isKnown ? bounce!.High ?? Math.Max(Highest, bounce.Value ?? bounce.Low ?? 0) : Highest);
        if (!(low >= 0 && high <= 1))
            throw new ArgumentException("A bounce is from 0 to 1.", nameof(bounce));
        var (word, hasShock) = run(low);
        if (!hasShock)
            return word;
        return FrictionRuns.Common(low < high ? [word, run(high).Word] : [word], bounce?.State == ValueState.Supposed, low == high);
    }
}
