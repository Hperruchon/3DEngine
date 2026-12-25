using Design.Values;

namespace Design.Electric;

// A number that is not known, for example the resistance of a battery or the length of a wire (docs/design/sheets/electronique.md, section
// 4.5). It is 0 or more, and a larger one is worse.
public static class MissingNumber
{
    // Margin gives what is left above the limit of the line for a value of the number. Null: the line has no voltage.
    // Refused: also 0 fails. Depends: the line passes up to the limit. Good: the number changes nothing, up to 1e12.
    public static (Verdict Word, double? Limit) Limit(Func<double, double?> margin)
    {
        bool Passes(double number) => margin(number) >= 0;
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
