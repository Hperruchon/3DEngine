using Design.Values;

namespace Design.Electric;

// A number that is not known, for example the resistance of a battery or the length of a wire (docs/design/sheets/electronique.md, section
// 4.5). It is 0 or more, and a larger one is worse.
public static class MissingNumber
{
    // The rounding of a voltage, as a part of it. It is much smaller than the part of CircuitChecks, so that the limit stays exact.
    private const double Rounding = 1e-12;

    // Volts gives the voltage of the line for a value of the number, or null when it falls. Needed is the lowest voltage that passes.
    // Refused: also 0 fails. Depends: the line passes up to the limit. Good: the number changes nothing, up to 1e12.
    public static (Verdict Word, double? Limit) Limit(Func<double, double?> volts, double needed)
    {
        bool Passes(double number) => volts(number) >= needed - Rounding * Math.Abs(needed);
        if (!Passes(0))
            return (Verdict.Refused, null);
        var (passes, fails) = (0.0, 1.0);
        while (Passes(fails))
        {
            if (fails > 1e12)
                return (Verdict.Good, null);
            (passes, fails) = (fails, fails * 2);
        }
        for (var i = 0; i < 60; i++)
        {
            var middle = (passes + fails) / 2;
            if (Passes(middle))
                passes = middle;
            else
                fails = middle;
        }
        return (Verdict.Depends, passes);
    }
}
