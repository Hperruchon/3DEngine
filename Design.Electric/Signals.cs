using Design.Values;

namespace Design.Electric;

// The checks of the pins of cards and sensors (docs/design/sheets/electronique.md, sections 4.1 and 4.11).
public static class Signals
{
    // The largest low level of the output and what the input still reads as low. The current of the motors moves the minus of one part up by
    // "rise", so the input sees the level with it.
    public static Verdict LowLevel(double? highestOutput, double? highestInput, double rise) => Below(highestOutput + Math.Abs(rise), highestInput);

    // The smallest high level of the output, and what the input still reads as high.
    public static Verdict HighLevel(double? lowestOutput, double? lowestInput, double rise) => Below(lowestInput, lowestOutput - Math.Abs(rise));

    // The lowest and the highest voltage at a pin, and those that it accepts. The rise of a minus moves the voltage up or down. A lowest one
    // above the highest one is a mistake in the numbers, and it proves nothing.
    public static Verdict PinVoltage(double? lowest, double? highest, double? lowestAccepted, double? highestAccepted, double rise)
        => lowest is { } low && highest is { } high && !CircuitChecks.AtMost(low, high) ? Verdict.NotVerified
            : Verdicts.Worst([Below(highest + Math.Abs(rise), highestAccepted), Below(lowestAccepted, lowest - Math.Abs(rise))]);

    // The current of each output of one card. The card has a limit for one pin, and another one for all pins together. An output
    // gives a current or takes one: the sign says it, and the limits hold for the size. What it gives and what it takes use two wires of the card.
    public static Verdict PinCurrents(IReadOnlyCollection<double> amps, double? ofOnePin, double? ofAllPins)
        => amps.Count == 0 ? Verdict.Good : Verdicts.Worst([Below(amps.Max(Math.Abs), ofOnePin), Below(amps.Sum(one => Math.Max(0, one)), ofAllPins),
            Below(amps.Sum(one => Math.Max(0, -one)), ofAllPins)]);

    // Two parts with one address on one bus answer at the same time.
    public static Verdict Addresses(IReadOnlyCollection<int> ofOneBus) => ofOneBus.Distinct().Count() == ofOneBus.Count ? Verdict.Good : Verdict.Refused;

    // A bus sda and scl needs a resistance to its plus. A part can have one that its sheet does not say.
    public static Verdict PullUp(int sheetsWithOne) => sheetsWithOne > 0 ? Verdict.Good : Verdict.Depends;

    // A number that no sheet gives proves nothing.
    private static Verdict Below(double? value, double? limit)
        => value is not { } number || limit is not { } most ? Verdict.NotVerified : CircuitChecks.AtMost(number, most) ? Verdict.Good : Verdict.Refused;
}
