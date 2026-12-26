namespace Design.Electric;

// One row of the sheet of a motor, in V, A, N.m and rad/s, and what follows from it (docs/design/sheets/electronique.md, sections 4.2 and
// 4.13). A sheet with no free current gives two rows: one with 0, and one with FreeAmpsLimit.
public readonly record struct MotorRow(double Volts, double StallAmps, double StallTorque, double FreeAmps, double FreeSpeed)
{
    // Two motors of one kind differ. A sheet that gives a tolerance gives 10 %. The weak motor takes more current for its torque: the three
    // numbers never move together.
    public MotorRow Weak() => this with { StallAmps = 1.1 * StallAmps, StallTorque = 0.9 * StallTorque, FreeSpeed = 0.9 * FreeSpeed };

    public MotorRow Strong() => this with { StallAmps = 0.9 * StallAmps, StallTorque = 1.1 * StallTorque, FreeSpeed = 1.1 * FreeSpeed };

    public double Ohm => Volts / StallAmps;

    // With a larger free current, the motor would give more power than it gets.
    public double FreeAmpsLimit => Math.Max(0, StallAmps - Math.Sqrt(FreeSpeed * StallTorque / Ohm));

    public double TorquePerAmp => StallTorque / (StallAmps - FreeAmps);

    public double VoltsPerSpeed => (Volts - FreeAmps * Ohm) / FreeSpeed;

    public double AmpsFor(double torque) => FreeAmps + Math.Abs(torque) / TorquePerAmp;

    // The size of the voltage that the motor needs for this torque at this speed. The two have a sign, and the same work in the other direction needs the same voltage. The free current
    // is the friction of the motor, so it is against the speed: it helps a motor that brakes.
    public double VoltsFor(double torque, double speed)
        => speed == 0 ? AmpsFor(torque) * Ohm : Math.Abs((FreeAmps * Math.Sign(speed) + torque / TorquePerAmp) * Ohm + VoltsPerSpeed * speed);

    // The driver switches the voltage on for the part of the time that the motion needs. So the supply gives the current of the motor times this part.
    public double SupplyAmps(double torque, double speed, double volts) => AmpsFor(torque) * Math.Min(1, VoltsFor(torque, speed) / volts);

}

// The rows of one sheet, for each voltage of the motor. Between two rows, each number of the row changes in a straight line (docs/design/sheets/electronique.md,
// section 4.13). FreeAmps of the rows counts only when the sheet knows it.
public sealed class MotorRows
{
    private readonly MotorRow[] rows;
    private readonly bool knowsFreeAmps;

    private MotorRows(MotorRow[] rows, bool knowsFreeAmps) => (this.rows, this.knowsFreeAmps) = (rows, knowsFreeAmps);

    // Null: the rows contradict each other. The blocked current is above the free one, and a motor with more voltage is stronger and faster.
    public static MotorRows? Of(IEnumerable<MotorRow> rows, bool knowsFreeAmps = true)
    {
        MotorRow[] all = [.. rows.OrderBy(row => row.Volts)];
        return all.Length > 0
            && all.All(row => row is { Volts: > 0, StallTorque: > 0, FreeSpeed: > 0, FreeAmps: >= 0 } && row.StallAmps > row.FreeAmps && double.IsFinite(row.Volts + row.StallAmps + row.StallTorque + row.FreeSpeed))
            && all.Zip(all.Skip(1)).All(two => two.First.Volts < two.Second.Volts && two.First.StallTorque <= two.Second.StallTorque && two.First.FreeSpeed <= two.Second.FreeSpeed) ? new(all, knowsFreeAmps) : null;
    }

    // Below the lowest row and above the highest one, the line of the nearest row is only supposed.
    public bool Knows(double volts) => CircuitChecks.AtMost(rows[0].Volts, volts) && CircuitChecks.AtMost(volts, rows[^1].Volts);

    // FreePart: when the sheet does not know the free current, the part of its limit that it is.
    public MotorRow At(double volts, double freePart)
    {
        var next = Array.FindIndex(rows, row => row.Volts >= volts);
        var row = next < 0 ? rows[^1] : next == 0 ? rows[0] : Between(rows[next - 1], rows[next], volts);
        return knowsFreeAmps ? row : row with { FreeAmps = freePart * row.FreeAmpsLimit };
    }

    // For a free current that is not in the sheet: its limit can be highest between two rows. So the search has this number of voltages more.
    private const int Inside = 16;

    // The most that the motor takes from the circuit for a torque, at each voltage from low to high. When the sheet gives the free current, it and the torque for each ampere change in one
    // direction between two rows, so the ends and the rows between them are enough.
    public double MostAmps(double low, double high, double torque, double freePart)
    {
        MotorRow[] all = [.. Between(low, high, freePart), .. Enumerable.Range(1, knowsFreeAmps ? 0 : Inside).Select(k => At(low + (high - low) * k / (Inside + 1), freePart))];
        return all.Max(row => row.FreeAmps) + Math.Abs(torque) / all.Min(row => row.TorquePerAmp);
    }

    // The rows for each voltage from low to high: the ends, and what is between them.
    public MotorRow[] Between(double low, double high, double freePart)
        => [At(low, freePart), At(high, freePart), .. rows.Where(row => row.Volts > low && row.Volts < high).Select(row => At(row.Volts, freePart))];

    private static MotorRow Between(MotorRow low, MotorRow high, double volts)
    {
        var part = (volts - low.Volts) / (high.Volts - low.Volts);
        double Of(double one, double two) => one + part * (two - one);
        return new(volts, Of(low.StallAmps, high.StallAmps), Of(low.StallTorque, high.StallTorque), Of(low.FreeAmps, high.FreeAmps), Of(low.FreeSpeed, high.FreeSpeed));
    }
}

// The two motors of one sheet: the weakest one takes the most current for the least torque and speed, and the strongest one is the opposite.
public sealed class MotorEnds
{
    private readonly MotorRows[] needs;

    private MotorEnds(MotorRows weak, MotorRows strong, MotorRows[] needs) => (Weak, Strong, this.needs) = (weak, strong, needs);

    public MotorRows Weak { get; }

    public MotorRows Strong { get; }

    // Null: the rows contradict each other.
    public static MotorEnds? Of(IReadOnlyList<(MotorRow Weak, MotorRow Strong)> rows, bool knowsFreeAmps)
    {
        bool[] sides = [false, true];
        MotorRows?[] needs = [.. from torque in sides from speed in sides from free in sides from amps in sides
            select MotorRows.Of(rows.Select(row => row.Weak with
            {
                StallTorque = (torque ? row.Strong : row.Weak).StallTorque, FreeSpeed = (speed ? row.Strong : row.Weak).FreeSpeed, FreeAmps = (free ? row.Strong : row.Weak).FreeAmps,
                StallAmps = (amps ? row.Strong : row.Weak).StallAmps,
            }), knowsFreeAmps)];
        return MotorRows.Of(rows.Select(row => row.Weak), knowsFreeAmps) is { } weak && MotorRows.Of(rows.Select(row => row.Strong), knowsFreeAmps) is { } strong && !needs.Contains(null)
            ? new(weak, strong, [.. needs.OfType<MotorRows>()]) : null;
    }

    // The highest voltage that a motor between the two needs. The weak one is the worst when it drives. A motor that brakes is worse with less friction, with more speed or with more torque, so
    // each choice counts.
    public double Need(double volts, double torque, double speed) => Each(volts).Max(row => row.VoltsFor(torque, speed));

    // The least that a motor which drives and follows its order takes, at each voltage from low to high. Its driver takes only what the motion needs. With a small torque, the weak one can take
    // less than the strong one, so each choice counts. At rest, the friction can help to hold.
    public double LeastAmps(double low, double high, double torque, double speed)
        => needs.SelectMany(rows => rows.Between(low, high, 0).Concat(rows.Between(low, high, 1))).Min(row => speed != 0 ? row.SupplyAmps(torque, speed, high)
            : Math.Max(0, Math.Abs(torque) / row.TorquePerAmp - row.FreeAmps) is var amps ? amps * Math.Min(1, amps * row.Ohm / high) : 0);

    // If a motor between the two can send current back. It brakes with more than its friction, and it turns so fast that it makes more voltage than its current needs. Least and most are the two
    // ends of the size of its torque. One choice can have the first and another choice the second: a motor between them then has the two.
    public bool CanGiveBack(double volts, double least, double most, double speed)
        => Each(volts).Any(row => most / row.TorquePerAmp > row.FreeAmps) && Each(volts).Any(row => (least / row.TorquePerAmp - row.FreeAmps) * row.Ohm < row.VoltsPerSpeed * Math.Abs(speed));

    private IEnumerable<MotorRow> Each(double volts) => needs.SelectMany(rows => new[] { rows.At(volts, 0), rows.At(volts, 1) });
}
