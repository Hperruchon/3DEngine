namespace Design.Electric;

// A circuit whose numbers have a low and a high side. A side that is not known is not in this form: MissingNumber searches its limit.
public sealed record CircuitRange(int Nets, IReadOnlyList<ConductorRange> Conductors, IReadOnlyList<SourceRange> Sources, IReadOnlyList<LoadRange> Loads);

public readonly record struct ConductorRange(int A, int B, double LowOhm, double HighOhm);

// A battery goes from its high side to its low side while it empties, so a line must pass at both. For a supply, the two sides are the
// tolerance of its sheet: the true voltage is one number between them, and nobody knows it.
public readonly record struct SourceRange(int Plus, int Minus, double LowVolts, double HighVolts, double LowOhm, double HighOhm, bool IsBattery);

// Least and Most are the same load with the smallest and the largest current that it can take. CanBlock: a motor. It can stand still with no
// current, and it can be blocked with a current from Least to Most. Another load always takes a current from Least to Most.
public readonly record struct LoadRange(Load Least, Load Most, bool CanBlock)
{
    public LoadRange(Load load, bool canBlock = false) : this(load, load, canBlock)
    {
    }
}

// A voltage of a load, or the state that says why it has none.
public readonly record struct LoadVoltage(CircuitState State, double? Volts);
