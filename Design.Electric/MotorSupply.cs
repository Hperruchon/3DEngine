namespace Design.Electric;

// What a motor does at one instant: its torque and its speed at its shaft, in N.m and rad/s, with their signs. FreePart is for a sheet with no free current: see
// MotorRows. The motor takes its whole current from the circuit. This is the most: a driver that switches the voltage takes less.
public readonly record struct TurningMotor(MotorRows Rows, double Torque, double Speed, double FreePart = 0);

// Volts   the voltage at the motor.
// Needed  the voltage that the torque and the speed need. A motor that gets less comes late.
// Amps    what the motor takes from the circuit.
// IsKnown the sheet has rows around this voltage.
public readonly record struct MotorVoltage(double Volts, double Needed, double Amps, bool IsKnown)
{
    public double Margin => Volts - Needed;
}

// The voltages at one instant, and the current that leaves each source.
public sealed record SupplyInstant(IReadOnlyList<MotorVoltage> Motors, IReadOnlyList<double> SourceAmps);

// The voltage of motors that move together (docs/design/sheets/electronique.md, section 4.14). The circuit is solved one time for each load whose current changes with
// its voltage: 1 mA in this load lowers each voltage by a known part. Each instant of a motion then needs no matrix.
public sealed class MotorSupply
{
    // Each load gets this current in turn. The circuit is in proportion, so its size says nothing.
    private const double SmallAmps = 1e-3;

    private const int MostTurns = 60;
    private const double SettledVolts = 1e-10;

    private readonly int motors;
    private readonly double[] watts;
    private readonly double[] openVolts;
    private readonly double[] openAmps;
    private readonly double[,] drops;
    private readonly double[,] shares;

    private MotorSupply(int motors, double[] watts, CircuitSolution open, CircuitSolution[] each, int[] changing)
    {
        (this.motors, this.watts) = (motors, watts);
        openVolts = [.. changing.Select(load => open.LoadVolts[load]!.Value)];
        openAmps = [.. open.SourceAmps.Select(amps => amps!.Value)];
        (drops, shares) = (new double[changing.Length, changing.Length], new double[openAmps.Length, changing.Length]);
        for (var by = 0; by < changing.Length; by++)
        {
            for (var at = 0; at < changing.Length; at++)
                drops[at, by] = (openVolts[at] - each[by].LoadVolts[changing[at]]!.Value) / SmallAmps;
            for (var source = 0; source < openAmps.Length; source++)
                shares[source, by] = (each[by].SourceAmps[source]!.Value - openAmps[source]) / SmallAmps;
        }
    }

    // Motors gives the places of the motors in the loads of the circuit. What these loads take in the circuit says nothing. Null: the circuit has no sure voltages.
    public static MotorSupply? Of(Circuit circuit, IReadOnlyList<int> motors)
    {
        int[] changing = [.. motors, .. Enumerable.Range(0, circuit.Loads.Count).Where(load => circuit.Loads[load].Kind == LoadKind.Watts && !motors.Contains(load))];
        CircuitSolution Solve(int one) => CircuitSolver.Solve(circuit with
        {
            Loads = [.. circuit.Loads.Select((load, i) => changing.Contains(i) ? new Load(load.Plus, load.Minus, LoadKind.Amps, i == one ? SmallAmps : 0) : load)],
        });
        bool IsSure(CircuitSolution solution) => changing.All(load => solution.LoadVolts[load] is not null) && solution.SourceAmps.All(amps => amps is not null);
        var open = Solve(-1);
        CircuitSolution[] each = [.. changing.Select(Solve)];
        return IsSure(open) && each.All(IsSure) ? new(motors.Count, [.. changing.Skip(motors.Count).Select(load => circuit.Loads[load].Amount)], open, each, changing) : null;
    }

    // The voltage of a motor when no motor turns and no load of constant power is on.
    public double OpenVolts(int motor) => openVolts[motor];

    // One instant, with the motors in the order of Of. It starts at the voltages with no current, so it comes to the highest solution, as CircuitSolver does. Null: a voltage
    // falls, or the voltages do not settle. This proves nothing. A motor that is null takes no current and gets no answer.
    public SupplyInstant? At(IReadOnlyList<TurningMotor?> turning)
    {
        if (turning.Count != motors)
            throw new ArgumentException("Each motor of the circuit needs its torque and its speed, or null.", nameof(turning));
        var (volts, amps) = ((double[])openVolts.Clone(), new double[openVolts.Length]);
        for (var turn = 0; turn < MostTurns; turn++)
        {
            if (!volts.All(one => one > 0))
                return null;
            for (var i = 0; i < amps.Length; i++)
                amps[i] = i >= motors ? watts[i - motors] / volts[i] : turning[i] is { } motor ? RowOf(motor, volts[i]).AmpsFor(motor.Torque) : 0;
            var change = 0.0;
            for (var at = 0; at < volts.Length; at++)
            {
                var next = openVolts[at];
                for (var by = 0; by < amps.Length; by++)
                    next -= drops[at, by] * amps[by];
                change = Math.Max(change, Math.Abs(next - volts[at]));
                volts[at] = next;
            }
            if (change < SettledVolts)
                return new([.. turning.Select((one, i) => one is { } motor ? new MotorVoltage(volts[i], RowOf(motor, volts[i]).VoltsFor(motor.Torque, motor.Speed), amps[i], motor.Rows.Knows(volts[i])) : default)],
                    [.. openAmps.Select((open, source) => open + Enumerable.Range(0, amps.Length).Sum(by => shares[source, by] * amps[by]))]);
        }
        return null;
    }

    private static MotorRow RowOf(TurningMotor motor, double volts) => motor.Rows.At(volts, motor.FreePart);
}
