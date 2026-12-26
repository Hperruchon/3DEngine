using Design.Mechanics.Motion;

namespace Design.Mechanics.Motors;

// An instant of a motion. Inside says which side counts when an order changes at this instant.
public readonly record struct MotionInstant(double Time, double Inside);

// What the motors do at the same instants, for a calculation that needs them all together, such as the one of their wires. Before and after each change of an
// order there is an instant: the highest need of a motor is often there.
public static class MotorMoments
{
    private const int Points = 16;

    // The instants of the motion, part by part. Null: the motion needs too many.
    public static IReadOnlyList<IReadOnlyList<MotionInstant>>? Instants(MotionStep motion, OutsideTimes outside, double end, int most)
    {
        var parts = MotorLoad.Parts(motion.Motors, outside, end).ToList();
        return parts.Sum(part => part.Count + 1) > most ? null : [.. parts.Select(part => part.Times.Select(time => new MotionInstant(time, part.Inside)).ToList())];
    }

    // Instants between two others, for a closer look at one of them.
    public static IReadOnlyList<MotionInstant> Between(MotionInstant from, MotionInstant to) => [.. MotorLoad.Between(from.Time, to.Time, Points).Select(time => new MotionInstant(time, from.Inside))];

    // The effort of the motor of one joint, as the joint feels it, and the speed of the joint. Null: a value is not known, or a motor holds nothing.
    public static (double Effort, double Speed)? At(MotionStep motion, int joint, MotionInstant instant)
        => motion.Needed(instant.Time, instant.Inside, out _, out _) is { } needed ? (needed[joint].Effort, needed[joint].Motion.Speed) : null;
}
