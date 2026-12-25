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

    // The size of the voltage that the motor needs for this torque at this speed. The two have a sign: a motor that turns against its torque needs
    // less voltage, and the same work in the other direction needs the same voltage.
    public double VoltsFor(double torque, double speed)
        => Math.Abs(AmpsFor(torque) * Ohm + VoltsPerSpeed * (torque < 0 ? -speed : torque > 0 ? speed : Math.Abs(speed)));

    // The motor that turns behind its driver, as the circuit sees it. The driver switches the voltage on for the part "duty" of the time, so the
    // current of the circuit is the current of the motor times duty.
    public Load Turning(int plus, int minus, double duty, double speed)
        => new(plus, minus, LoadKind.Ohm, Ohm / (duty * duty), VoltsPerSpeed * Math.Abs(speed) / duty);
}
