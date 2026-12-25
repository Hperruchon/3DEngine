using Design.Values;

namespace Design.Electric;

// The sheet of a wire, for its heat. The diameter of the core is the one of the strands together, with the air between them.
public readonly record struct WireKind(double OhmPerMetre20, double CoreMm2, double CoreDiameterMm, double OuterDiameterMm);

// The temperature of the core with the strongest and with the weakest cooling, in °C. No high side: the wire gets hotter with no limit, because
// its resistance grows with the heat. No low side: this law does not cover the wire.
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

    // Amps is the root mean square of the current of each wire. Together is the number of wires that touch: a supply has two at least. The air
    // has two sides in a closed box.
    public static WireTemperature Temperature(WireKind wire, double amps, int together, double lowAir, double highAir)
    {
        if (BundleFactor(together) is not { } factor || lowAir < 0 || highAir > 70)
            return default;
        var metres = factor * wire.OuterDiameterMm / 1000;
        if (metres is < 0.001 or > 0.015)
            return default;
        var watts = amps * amps * wire.OhmPerMetre20;
        var outside = together / (Math.PI * metres);
        var inside = (wire.OuterDiameterMm / wire.CoreDiameterMm - 1) / (2 * Math.PI * Insulation) + (together > 1 ? together / (4 * Math.PI * StillAir) : 0);
        return new(Hot(watts * outside / StrongestCooling(metres), lowAir), Hot(watts * (outside / WeakestCooling(metres) + inside), highAir));
    }

    // Permitted: below it, the wire is good. Damage: above it, the wire or the plastic that it touches is damaged.
    public static Verdict Word(WireTemperature wire, double permitted, double damage)
        => wire.Low is not { } low ? Verdict.NotVerified
            : !CircuitChecks.AtMost(low, damage) ? Verdict.Refused
            : wire.High is { } high && CircuitChecks.AtMost(high, permitted) ? Verdict.Good : Verdict.Depends;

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
