using Design.Contracts.Data;
using Design.Core.Queries;
using Design.Values;

namespace Design.Core.Data;

// ADR-0807 item 7 (row S3.2, TASK-1626): what a data sheet lacks for the calculation of a motor, a spring or a transmission.
internal static class MechanicsValues
{
    // Without one of the four values at one voltage, the line of the motor has no place at this voltage.
    private static readonly string[] AtEachVoltage = ["stallTorque", "stallAmps", "freeSpeed", "freeAmps"];

    // The voltages with the four values, as the sheet writes them, from the lowest to the highest.
    public static IReadOnlyList<string> Voltages(IReadOnlyList<DataValue> values)
        => [.. values.Where(value => value.Key == AtEachVoltage[0] && Volts(value.Condition) is not null && AtEachVoltage.All(key => At(values, key, value.Condition) is not null))
            .Select(value => value.Condition!)
            .OrderBy(condition => VoltsOf(condition))];

    // ADR-0412 (row S6.9, TASK-0829): the curves of a stepper, one for each voltage, from the lowest to the highest.
    public static IReadOnlyList<SheetTable> Curves(DataSheetText.Content sheet)
        => sheet.Kind == DataKeys.Stepper ? [.. sheet.Parts.Tables.OrderBy(curve => VoltsOf(curve.Condition))] : [];

    // The values that the word of a motor reads: those of each voltage of the list.
    public static IReadOnlyList<DataValue> OfMotor(IReadOnlyList<DataValue> values, IReadOnlyList<string> voltages)
        => [.. values.Where(value => IsKnown(value) && voltages.Contains(value.Condition) && (AtEachVoltage.Contains(value.Key) || value.Key == "ratedTorque"))];

    public static DataValue? Known(IReadOnlyList<DataValue> values, string key) => values.FirstOrDefault(value => value.Key == key && IsKnown(value));

    // Missing holds the reasons that end in "not-verified". Used holds the values that the calculation reads.
    public static (string Word, IReadOnlyList<string> Reasons) Word(IEnumerable<string> missing, IReadOnlyList<DataValue> used)
    {
        List<string> reasons = [.. missing];
        if (used.Any(value => State(value) <= ValueState.Unconfirmed))
            reasons.Add(MechanicsWords.Unconfirmed);
        var word = reasons.Count > 0 ? MechanicsWords.NotVerified : MechanicsWords.Depends;
        if (used.Any(value => State(value) == ValueState.Supposed))
            reasons.Add(MechanicsWords.Supposed);
        if (used.Any(value => value.Low is null || value.High is null))
            reasons.Add(MechanicsWords.NoSides);
        return (word, reasons);
    }

    public static DataValue? At(IReadOnlyList<DataValue> values, string key, string? condition)
        => values.FirstOrDefault(value => value.Key == key && value.Condition == condition && IsKnown(value));

    // The number of a condition such as "7.4 V", or null.
    public static double? VoltsOf(string? condition) => Volts(condition) is { } volts ? Units.Read(null, volts, null, ValueState.Standard, "V", "V").Value : null;

    // "7.4 V" is a voltage. Another text of a condition is none, and its values are for no voltage.
    private static DecimalText? Volts(string? condition)
        => condition is not null && condition.EndsWith(" V", StringComparison.Ordinal) && DecimalText.Read(condition[..^2]) is { } volts && volts.IsAbove(DecimalText.Read("0")!) ? volts : null;

    private static bool IsKnown(DataValue value) => State(value) != ValueState.Unknown;

    private static ValueState? State(DataValue value) => ValueStates.Read(value.State);
}
