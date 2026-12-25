using Design.Values;

namespace Design.Mechanics.Motion;

// The dry friction of a joint, in N.m for a pivot and in N for a slider. At rest, it holds up to Hold. In motion, it is Slide against the speed. It does
// not change with the force in the joint. Joint is the number of the joint in the list.
public readonly record struct JointFriction(int Joint, double Hold, double Slide, ValueState Status);

// The two stops of a joint, in rad or in m. An infinite number is a side with no stop. A stop only pushes. It does not bend, and it gives no speed back.
public readonly record struct JointRange(int Joint, double Low, double High, ValueState Status);

// A joint that comes to its stop. Speed is just before. Impulse is the effort of the stop times its time, in N.m.s or N.s, and Lost is the energy that
// leaves the motion, in J. Nobody calculates the force of the shock: a part that must hold it has no word from here (section 3.8). A joint that rests on
// its stop also has a line when the shock of another joint pushes it there.
public readonly record struct JointShock(int Joint, double Time, double Speed, double Impulse, double Lost);

// What friction and stops give to the joints of one machine (docs/design/sheets/pieces-reliees.md, section 3.8).
internal sealed class JointLimits
{
    private readonly double[] hold;
    private readonly double[] slide;
    private readonly double[] low;
    private readonly double[] high;

    public JointLimits(IReadOnlyList<bool> moves, IReadOnlyList<JointFriction> frictions, IReadOnlyList<JointRange> ranges)
    {
        bool AreOnTheirJoints(IEnumerable<int> joints) =>
            joints.All(joint => joint >= 0 && joint < moves.Count && moves[joint]) && joints.Distinct().Count() == joints.Count();
        if (!AreOnTheirJoints(frictions.Select(friction => friction.Joint)) || !frictions.All(friction => friction.Slide >= 0 && friction.Hold >= friction.Slide && double.IsFinite(friction.Hold)))
            throw new ArgumentException("A joint that moves has one friction. Its value in motion is 0 or more, and its value at rest is not below.", nameof(frictions));
        if (!AreOnTheirJoints(ranges.Select(range => range.Joint)) || !ranges.All(range => range.Low <= range.High && range.Low < double.PositiveInfinity && range.High > double.NegativeInfinity))
            throw new ArgumentException("A joint that moves has one range, and its low stop is not above its high stop.", nameof(ranges));

        (hold, slide) = (new double[moves.Count], new double[moves.Count]);
        (low, high) = ([.. moves.Select(_ => double.NegativeInfinity)], [.. moves.Select(_ => double.PositiveInfinity)]);
        foreach (var friction in frictions)
            (hold[friction.Joint], slide[friction.Joint]) = (friction.Hold, friction.Slide);
        foreach (var range in ranges)
            (low[range.Joint], high[range.Joint]) = (range.Low, range.High);
        Joints = [.. frictions.Select(friction => friction.Joint).Union(ranges.Select(range => range.Joint)).Order()];
        Status = frictions.Select(friction => friction.Status).Concat(ranges.Select(range => range.Status)).DefaultIfEmpty(ValueState.Standard).Min();
    }

    // The joints that have a friction or a stop.
    public IReadOnlyList<int> Joints { get; }

    public ValueState Status { get; }

    // How far a value is inside its two stops. It is below 0 when it is outside.
    public double Room(int joint, double value) => Math.Min(value - low[joint], high[joint] - value);

    public double Stop(int joint, double value) => value - low[joint] < high[joint] - value ? low[joint] : high[joint];

    // A state in which a motion can start: each value is between its stops, and no speed goes into a stop.
    public bool Permits(double[] values, double[] speeds) => Joints.All(joint =>
        Room(joint, values[joint]) >= 0 && !(values[joint].Equals(low[joint]) && speeds[joint] < 0) && !(values[joint].Equals(high[joint]) && speeds[joint] > 0));

    // The pushes that the friction and the stops can give to a joint with this value and this speed.
    public PushRange Pushes(int joint, double value, double speed)
    {
        if (speed != 0)
            return PushRange.Of(speed > 0 ? -slide[joint] : slide[joint]);
        var (onLow, onHigh) = (value.Equals(low[joint]), value.Equals(high[joint]));
        return new(
            onHigh ? double.NegativeInfinity : -hold[joint], onLow ? double.PositiveInfinity : hold[joint],
            onHigh ? double.NegativeInfinity : -slide[joint], onLow ? double.PositiveInfinity : slide[joint]);
    }

    // The same for a shock. It takes no time, so a friction, which has a limit, gives nothing.
    public PushRange Shock(int joint, double value)
    {
        var (least, most) = (value.Equals(high[joint]) ? double.NegativeInfinity : 0, value.Equals(low[joint]) ? double.PositiveInfinity : 0);
        return new(least, most, least, most);
    }
}
