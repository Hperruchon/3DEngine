using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Motors;

// A gear, a belt or a screw between a motor and a joint (docs/design/sheets/pieces-reliees.md, section 3.9): value of the joint = Ratio x turn of the motor
// + a start, in rad and m. The sign of Ratio is the direction.
//
// Forward  the efficiency when the motor drives the load, above 0 and at most 1.
// Back     the efficiency when the load drives the motor, at most 1. At 0 or below, the transmission holds the load alone.
public readonly record struct Transmission(double Ratio, double Forward = 1, double Back = 1)
{
    private const double Turn = 2 * Math.PI;

    // The efficiencies of a screw come from its lead for each turn, its mean diameter and its friction. When the friction stops each motion, Forward is
    // not above 0 and there is no such transmission.
    public static Transmission ScrewWithFriction(double lead, double diameter, double friction)
    {
        var (way, turn) = (lead / Turn, Math.PI * diameter);
        var against = turn - friction * lead;
        if (!(lead > 0 && diameter > 0 && friction >= 0 && against > 0))
            throw new ArgumentException("A screw has a lead and a diameter above 0, and its motor can turn it.");
        return Screw(lead, way / (diameter / 2 * (lead + friction * turn) / against), diameter / 2 * (lead - friction * turn) / (turn + friction * lead) / way);
    }

    public static Transmission Screw(double lead, double forward, double back) => new(-lead / Turn, forward, back);

    public static Transmission Rack(double diameter, double forward = 1, double back = 1) => new(diameter / 2, forward, back);

    public static Transmission Worm(int threads, int teeth, double forward, double back) => new(-(double)threads / teeth, forward, back);

    public static Transmission Gear(int motorTeeth, int drivenTeeth, double forward = 1, double back = 1) => new(-(double)motorTeeth / drivenTeeth, forward, back);

    public static Transmission Belt(double motorDiameter, double drivenDiameter, double forward = 1, double back = 1) => new(motorDiameter / drivenDiameter, forward, back);

    // This one, and then a next one that is nearer to the load. When the next one holds the load alone, the motor must drive this one, also down.
    public Transmission Then(Transmission next) => new(Ratio * next.Ratio, Forward * next.Forward, next.Back >= 0 ? Back * next.Back : next.Back / Forward);

    // The inertia of the rotor, the friction and the line of the motor, as the joint feels them.
    public (MotorAtJoint Side, SpeedLine Line) AtJoint(SpeedLine line, double rotorInertia, double friction)
    {
        var size = Math.Abs(Ratio);
        return (new(rotorInertia / (Ratio * Ratio), friction / size, Forward, Back), line.Times(1 / size, size));
    }

    // A limit of the effort of the motor, as a limit at the joint. The efforts of MotorLoad already have the loss of the transmission.
    public LowHigh AtJoint(LowHigh effort) => effort.Times(LowHigh.Exact(1 / Math.Abs(Ratio)));

    public TimedLimit AtJoint(TimedLimit limit) => limit with { Effort = AtJoint(limit.Effort) };
}
