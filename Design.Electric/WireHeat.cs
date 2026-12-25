using Design.Values;

namespace Design.Electric;

// The sheet of a wire, for its heat. The diameter of the core is the one of the strands together, with the air between them.
public readonly record struct WireKind(double OhmPerMetre20, double CoreMm2, double CoreDiameterMm, double OuterDiameterMm);

// The temperature of the core with the strongest and with the weakest cooling, in °C. Null: the wire gets hotter with no limit, because its
// resistance grows with the heat.
public readonly record struct WireTemperature(double? Low, double? High);

// The heat of a wire in still air (docs/design/sheets/electronique.md, section 4.8).
public static class WireHeat
{
    // Between these two, in W/m2.K with the diameter in m, stay two published laws and the radiation. They hold for a diameter from 1 to 15 mm
    // and for air from 0 to 70 °C.
    private static double WeakestCooling(double metres) => 0.0182 / metres + 4.0;

    private static double StrongestCooling(double metres) => 0.0416 / metres + 23.4;

    // W/m.K. The insulation conducts better than this number, and nothing in a bundle conducts less than air that does not move.
    private const double Insulation = 0.16;
    private const double StillAir = 0.026;

    // A copper wire with an insulation of PVC, from 70 to 160 °C, in A, s and mm2.
    private const double HeatFactor = 115;

    // The heat that copper takes, in J for each degree, for 1 m of 1 mm2.
    private const double HeatOfCopper = 3.45;

    // Amps is the constant current of each wire, or CurrentCycle.HeatAmps of a cycle. Null: this law does not cover the wire. Together is the number of wires that touch: a supply has two at least. The air
    // has two sides in a closed box.
    public static WireTemperature? Temperature(WireKind wire, double amps, int together, double lowAir, double highAir)
    {
        if (DegreesPerWatt(wire, together) is not { } degrees || lowAir < 0 || highAir > 70)
            return null;
        var watts = amps * amps * wire.OhmPerMetre20;
        return new(Hot(watts * degrees.Low, lowAir), Hot(watts * degrees.High, highAir));
    }

    // How fast the core follows the current, in s. It counts the heat of the copper only: a real wire also heats its insulation, so it is slower.
    public static double? TimeConstant(WireKind wire, int together) => DegreesPerWatt(wire, together)?.High * HeatOfCopper * wire.CoreMm2;

    // The rise for each W in 1 m of each wire, with the strongest and with the weakest cooling.
    private static (double Low, double High)? DegreesPerWatt(WireKind wire, int together)
    {
        if (BundleFactor(together) is not { } factor || factor * wire.OuterDiameterMm / 1000 is not (>= 0.001 and <= 0.015 and var metres))
            return null;
        var outside = together / (Math.PI * metres);
        var inside = (wire.OuterDiameterMm / wire.CoreDiameterMm - 1) / (2 * Math.PI * Insulation) + (together > 1 ? together / (4 * Math.PI * StillAir) : 0);
        return (outside / StrongestCooling(metres), outside / WeakestCooling(metres) + inside);
    }

    // Permitted: below it, the wire is good. Damage: above it, the wire or the plastic that it touches is damaged.
    public static Verdict Word(WireTemperature? wire, double permitted, double damage)
        => wire is not { } known ? Verdict.NotVerified
            : known.Low is not { } low || !CircuitChecks.AtMost(low, damage) ? Verdict.Refused
            : known.High is { } high && CircuitChecks.AtMost(high, permitted) ? Verdict.Good : Verdict.Depends;

    // The time that the core supports a short circuit, with no loss of heat. A real wire loses some heat, so it supports at least this time.
    public static double SecondsOfShortCircuit(double coreMm2, double amps)
    {
        var part = HeatFactor * coreMm2 / amps;
        return part * part;
    }

    // The rise at the resistance of 20 °C, then with the resistance at its own heat.
    private static double? Hot(double rise, double air)
    {
        var growth = Wire.GrowthPerCelsius * rise;
        return growth < 1 ? air + rise * (1 + Wire.GrowthPerCelsius * (air - 20)) / (1 - growth) : null;
    }

    // The diameter of the smallest circle around N equal circles, for a circle of 1.
    private static double? BundleFactor(int together) => together switch
    {
        1 => 1,
        2 => 2,
        3 => 2.155,
        4 => 2.414,
        5 => 2.701,
        6 or 7 => 3,
        >= 8 and <= 19 => 5,
        _ => null,
    };
}
