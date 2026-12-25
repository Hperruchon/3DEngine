using Design.Values;

namespace Design.Making;

// Where the error of a size comes from. A class gives how wrong the best and the worst parts are. Limits are the smallest and the largest size of a
// product that a seller gives. A measured error comes from parts that a person made and measured.
public enum ErrorKind
{
    Class,
    Limits,
    Measured,
}

// ADR-0613 item 2 (row B7.2, TASK-1221): how much a made size is below or above its drawn size, in mm, for the best parts and for the worst ones.
public sealed class PartError
{
    private PartError(LowHigh best, LowHigh worst, ErrorKind kind) => (Best, Worst, Kind) = (best, worst, kind);

    public LowHigh Best { get; }

    public LowHigh Worst { get; }

    public ErrorKind Kind { get; }

    // A class gives the two halves of a width, one for the best parts and one for the worst. The smaller one is always "best", so a data sheet with the
    // two in the wrong order never hides the larger error.
    public static PartError OfClass(double halfBest, double halfWorst, ValueState state)
    {
        var (small, large) = (Math.Min(halfBest, halfWorst), Math.Max(halfBest, halfWorst));
        return new PartError(new LowHigh(-small, 0, small, state), new LowHigh(-large, 0, large, state), ErrorKind.Class);
    }

    // The error from the low side to the high side. The best and the worst part have the same limits.
    public static PartError OfLimits(double low, double high, ValueState state, bool measured)
    {
        var limits = new LowHigh(low, null, high, state);
        return new PartError(limits, limits, measured ? ErrorKind.Measured : ErrorKind.Limits);
    }
}
