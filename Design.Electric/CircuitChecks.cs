using Design.Values;

namespace Design.Electric;

// The words that follow from a circuit (docs/design/sheets/electronique.md, sections 4.1 and 4.4).
public static class CircuitChecks
{
    // Two numbers that differ by less than this part of the larger one are equal: in binary, 3 x 4.2 gives 12.600000000000001.
    internal const double EqualPart = 1e-9;

    // The largest open voltage of a source that the app permits, with the battery full and a supply at its highest (section 1.1 of the sheet).
    public const double MostSourceVolts = 30;

    public static Verdict SourceVoltage(double volts) => volts >= 0 && AtMost(volts, MostSourceVolts) ? Verdict.Good : Verdict.Refused;

    // Equal to the limit is permitted.
    public static bool AtMost(double value, double limit)
        => value <= limit || Math.Abs(value - limit) < EqualPart * Math.Max(Math.Abs(value), Math.Abs(limit));

    // The word for the voltage of one load. No source, no way back and a voltage that falls are proofs. A loop that did not settle is not one.
    public static Verdict Voltage(CircuitState state, double? volts, double lowest, double highest) => (state, volts) switch
    {
        (CircuitState.Solved, { } known) => AtMost(known, highest) && AtMost(lowest, known) ? Verdict.Good : Verdict.Refused,
        (CircuitState.Solved or CircuitState.NotSettled, _) => Verdict.NotVerified,
        _ => Verdict.Refused,
    };

    // The word of each source: "refused" when conductors join its plus pin to the plus pin of another source. A component whose inputs
    // are separated has one net for each input.
    public static IReadOnlyList<Verdict> PlusNets(Circuit circuit)
    {
        var joined = CircuitGraph.Groups(circuit.Nets, circuit.Conductors.Select(wire => (wire.A, wire.B)));
        return [.. circuit.Sources.Select(source => circuit.Sources.Count(other => joined[other.Plus] == joined[source.Plus]) > 1 ? Verdict.Refused : Verdict.Good)];
    }
}
