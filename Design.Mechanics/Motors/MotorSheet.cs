using Design.Values;

namespace Design.Mechanics.Motors;

// One row of the sheet of a motor, for one voltage: the current and the effort when nothing moves, the current and the speed when nothing resists, and the
// effort that the maker permits with no end. Volts, amperes, N.m and rad/s. The numbers of a direct-current motor come from it
// (docs/design/sheets/faits-a-confirmer.md, section 3.2 B).
public sealed record MotorRow(double Volts, double BlockedCurrent, double FreeCurrent, double BlockedEffort, double FreeSpeed, double? RatedEffort)
{
    public double Resistance => Volts / BlockedCurrent;

    public double EffortForEachAmpere => BlockedEffort / (BlockedCurrent - FreeCurrent);

    public double VoltsForEachSpeed => (Volts - FreeCurrent * Resistance) / FreeSpeed;

    // The calculated row of the same motor at another voltage. The maker can print another one: this row judges the sheet, and it is not a row of the sheet.
    public MotorRow At(double volts) => new(volts, volts / Resistance, FreeCurrent,
        EffortForEachAmpere * (volts / Resistance - FreeCurrent), (volts - FreeCurrent * Resistance) / VoltsForEachSpeed, null);

    public SpeedLine Line => SpeedLine.Of(BlockedEffort, FreeSpeed);
}

public sealed class MotorSheet(IReadOnlyList<MotorRow> rows)
{
    // The row of this voltage, or null. With no row, nobody knows the motor, and its word is "not verified".
    public MotorRow? RowOf(double volts) => rows.FirstOrDefault(row => row.Volts == volts);
}
