using Design.Values;

namespace Design.Electric;

// The heat that leaves the walls of a box for each degree, in W/K, with the weakest and with the strongest cooling.
public readonly record struct BoxCooling(double Weakest, double Strongest);

// The air in a closed box of PLA that holds warm parts, after a long time (docs/design/sheets/electronique.md, section 4.9). The openings and the
// air that moves through them are not in the calculation.
public static class ClosedBoxHeat
{
    // In °C: a print in PLA keeps its shape for a long time below the first one, and it bends above the second one.
    public const double PlaKeeps = 54;
    public const double PlaBends = 57;

    // The conductivity of a printed wall in W/m.K, and the cooling of its two sides in W/m2.K. The heat goes through the air, the wall, then the air.
    private const double LowConductivity = 0.13;
    private const double HighConductivity = 0.25;
    private const double LowInside = 5;
    private const double LowOutside = 8;
    private const double HighSide = 15;

    // Walls in mm, areas in m2. The small area has the faces of the space without the one against the table. If the heat goes only straight through the walls behind them, the true
    // resistance is lower, so no air is warmer (ADR-0828 item 6). The large area has each outside face.
    public static BoxCooling Cooling(double thickestWall, double smallArea, double thinnestWall, double largeArea)
        => new(smallArea / ((1 / LowInside) + (thickestWall / 1000 / LowConductivity) + (1 / LowOutside)), largeArea / ((1 / HighSide) + (thinnestWall / 1000 / HighConductivity) + (1 / HighSide)));

    public static (double Low, double High) Air(double watts, double room, BoxCooling cooling) => (room + (watts / cooling.Strongest), room + (watts / cooling.Weakest));

    // A closed box that is not proved closed can be colder than the calculation, so its word is not "refused".
    public static Verdict Word((double Low, double High) air, bool isClosed)
        => CircuitChecks.AtMost(air.High, PlaKeeps) ? Verdict.Good : CircuitChecks.AtMost(air.Low, PlaBends) || !isClosed ? Verdict.Depends : Verdict.Refused;

    // The largest heat that is good, and the heat above which the box bends. A room above the limit permits no heat.
    public static (double Good, double Refused) Watts(double room, BoxCooling cooling)
        => (Math.Max(0, PlaKeeps - room) * cooling.Weakest, Math.Max(0, PlaBends - room) * cooling.Strongest);
}
