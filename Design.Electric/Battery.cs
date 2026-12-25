using Design.Values;

namespace Design.Electric;

// A part of a cycle with one current.
public readonly record struct CurrentPart(double Seconds, double Amps);

// How long a battery holds, from an old pack to a new one, in minutes. SupposedLow: no sheet gives the low side.
public readonly record struct BatteryMinutes(double Low, double High, bool SupposedLow)
{
    public Verdict Word(double wanted) => !CircuitChecks.AtMost(wanted, High) ? Verdict.Refused
        : CircuitChecks.AtMost(wanted, Low) && !SupposedLow ? Verdict.Good : Verdict.Depends;
}

// The time of a battery and the two means of a current (docs/design/sheets/electronique.md, section 4.10).
public static class Battery
{
    // An old pack keeps this part of its capacity.
    private const double OldPack = 0.8;

    // Supposed: what a pack gives at a usual current, when its sheet has no row for this current.
    private const double UsualCurrent = 0.9;

    // The battery empties with this mean.
    public static double Mean(IReadOnlyCollection<CurrentPart> cycle) => cycle.Sum(part => part.Seconds * part.Amps) / cycle.Sum(part => part.Seconds);

    // A wire and a motor get hot with this mean.
    public static double RootMeanSquare(IReadOnlyCollection<CurrentPart> cycle)
        => Math.Sqrt(cycle.Sum(part => part.Seconds * part.Amps * part.Amps) / cycle.Sum(part => part.Seconds));

    // CapacityAtAmps is the capacity that the sheet gives for this current, or null.
    public static BatteryMinutes Minutes(double capacityAh, double? capacityAtAmps, double amps)
        => new((capacityAtAmps ?? UsualCurrent * capacityAh) * OldPack / amps * 60, capacityAh / amps * 60, capacityAtAmps is null);
}
