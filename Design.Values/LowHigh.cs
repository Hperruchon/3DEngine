namespace Design.Values;

// One value as numbers, in one unit (docs/design/registry.md, section 3.1): the low side, the typical number, the high side and
// the state. A side that is not known is absent, never 0. The true number is never below Low and never above High.
//
// Each operation keeps this property (ADR-0295 item 3). The nearest double of a result can be on the wrong side of the exact
// result, by less than one step. So the low side goes one step down and the high side goes one step up. An addition and a
// subtraction move only when their result is not exact. The two inputs of an operation are independent: a value minus itself
// gives a range around 0, which is wide and safe.
//
// The type gives no verdict. A sum of gaps and a force have different words at an exact limit (section 11.2), so the row that
// checks a limit writes its rule.
public sealed class LowHigh
{
    public double? Low { get; }

    public double? Value { get; }

    public double? High { get; }

    public ValueState State { get; }

    public LowHigh(double? low, double? value, double? high, ValueState state)
    {
        if (low is { } a && !double.IsFinite(a) || value is { } b && !double.IsFinite(b) || high is { } c && !double.IsFinite(c))
            throw new ArgumentException("A side or a value is not a finite number.");
        if (low > high || low > value || value > high)
            throw new ArgumentException("The low side is above the value or the high side, or the value is above the high side.");
        (Low, Value, High, State) = (low, value, high, state);
    }

    // A number with no doubt, for example a size of the drawing.
    public static LowHigh Exact(double number) => new(number, number, number, ValueState.Standard);

    public LowHigh Plus(LowHigh other) => Result(
        Below(Low + other.Low, Rest(Low, other.Low)),
        Value + other.Value,
        Above(High + other.High, Rest(High, other.High)),
        other);

    public LowHigh Minus(LowHigh other) => Plus(new LowHigh(-other.High, -other.Value, -other.Low, other.State));

    public LowHigh Times(LowHigh other)
    {
        double? low = null, high = null;
        if (Low >= 0 && other.Low >= 0)
        {
            // The usual case: a low side is sufficient for the low side of the result, also when no high side is known.
            low = TimesBelow(Low.Value, other.Low.Value);
            high = High is { } a && other.High is { } b ? TimesAbove(a, b) : null;
        }
        else if (Low is { } l && High is { } h && other.Low is { } ol && other.High is { } oh)
        {
            low = Math.Min(Math.Min(TimesBelow(l, ol), TimesBelow(l, oh)), Math.Min(TimesBelow(h, ol), TimesBelow(h, oh)));
            high = Math.Max(Math.Max(TimesAbove(l, ol), TimesAbove(l, oh)), Math.Max(TimesAbove(h, ol), TimesAbove(h, oh)));
        }
        return Result(low, Value * other.Value, high, other);
    }

    // A side needs a divisor that is above 0 in its whole range. If the divisor can be 0 or less, the result has no side.
    public LowHigh DividedBy(LowHigh other)
    {
        double? low = null, high = null;
        if (other.Low > 0)
        {
            low = (Low >= 0 ? other.High : other.Low) is { } a && Low is { } l ? OverBelow(l, a) : null;
            high = (High >= 0 ? other.Low : other.High) is { } b && High is { } h ? OverAbove(h, b) : null;
        }
        return Result(low, Value / other.Value, high, other);
    }

    // As for a divisor: if the number can be below 0, the result has no side. The system rounds a square root to the nearest double on each platform.
    public LowHigh SquareRoot() => new(
        Low >= 0 ? RootBelow(Low.Value) : null,
        Value >= 0 ? Math.Sqrt(Value.Value) : null,
        Low >= 0 && High is { } high ? RootAbove(high) : null,
        State);

    // A result that is too large for a double is a missing number, so it can prove nothing. Its low side can stay at the largest
    // double, which is below the exact result.
    private LowHigh Result(double? low, double? value, double? high, LowHigh other)
        => new(Known(low), Known(value), Known(high), State < other.State ? State : other.State);

    private static double? Known(double? number) => number is { } known && double.IsFinite(known) ? known : null;

    // The exact sum less its nearest double, with additions only (the two-sum of Knuth). It is exact for each finite sum, and
    // it is not a number when a step is too large: the callers then move the side.
    private static double? Rest(double? a, double? b)
    {
        var sum = a + b;
        var part = sum - a;
        return (a - (sum - part)) + (b - part);
    }

    private static double? Below(double? sum, double? rest) => sum is { } known && !(rest >= 0) ? Math.BitDecrement(known) : sum;

    private static double? Above(double? sum, double? rest) => sum is { } known && !(rest <= 0) ? Math.BitIncrement(known) : sum;

    // A product with 0, a quotient of 0 and the root of 0 are exact.
    private static double TimesBelow(double a, double b) => a == 0 || b == 0 ? 0 : Math.BitDecrement(a * b);

    private static double TimesAbove(double a, double b) => a == 0 || b == 0 ? 0 : Math.BitIncrement(a * b);

    private static double OverBelow(double a, double b) => a == 0 ? 0 : Math.BitDecrement(a / b);

    private static double OverAbove(double a, double b) => a == 0 ? 0 : Math.BitIncrement(a / b);

    private static double RootBelow(double a) => a == 0 ? 0 : Math.BitDecrement(Math.Sqrt(a));

    private static double RootAbove(double a) => a == 0 ? 0 : Math.BitIncrement(Math.Sqrt(a));
}
