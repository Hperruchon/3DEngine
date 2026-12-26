using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Motors;

// How one motor follows its order in one run (docs/design/sheets/pieces-reliees.md, sections 3.12 and 4). Lags are in rad or m.
//
// LargestLag  the largest gap to the wanted place.
// LagAtEnds   the largest gap at the planned end of a move.
// StuckAtEnds the largest gap at the planned end of a move when the motor is at its limit then: it gives all that it has, and its part is not there.
// Error       the error of these gaps, 10 times smaller than what the word leaves to a limit: the last change, a part of the gap to a run with other steps, and never less
//             than a part of the margin.
// Share       how much of the motor the order asks: see MotorLoad. Null: nobody knows it.
// Status      the weakest state of the numbers of the motion: the masses, the forces, the motors.
public sealed record FollowedOrder(double LargestLag, double LagAtEnds, double StuckAtEnds, double Error, double? Share, ValueState Status)
{
    // A limit decides nothing when a number is nearer to it than this many times the error.
    private const double Errors = 10;

    // Of 650 random machines against 16 times more steps, 12 had an error above 2 margins. The gap to the run with other steps, 5 times, covers 11 of them (E307).
    // A wider search found 25 of 7913 that it does not cover (R-0710). Each is a motor above its limit, and such a motor never has "good".
    private const double PartOfApart = 0.5;
    private const double PartOfMargin = 0.2;

    // Nearer than this to the limit of the motor, the motor is at its limit.
    private const double AtLimit = 1e-6;

    private const double SameTime = 1e-9;

    // A lag below this, in rad or m, is a rounding.
    public const double NoLag = 1e-9;

    private const double SameMotion = 1e-6;

    // The largest speed and the largest acceleration of the joint in the calculated runs. A late motor can have larger ones than its order.
    public double LargestSpeed { get; private init; }
    public double LargestAcceleration { get; private init; }

    // True: no run is faster than these two numbers, so a force that was calculated with them is large enough.
    public bool IsWithin(double speed, double acceleration) =>
        LargestSpeed <= speed * (1 + SameMotion) + NoLag && LargestAcceleration <= acceleration * (1 + SameMotion) + NoLag;

    // Nearer than this to a limit, the word is "depends".
    public double Near => Math.Max(Errors * Error, NoLag);

    // The word of this run alone.
    //
    // gap       the largest gap that the function permits at the end of a move, or null: the project has none.
    // accepted  the delay that the person accepts, or null: the app gives the delay, and "good" waits for his choice.
    public Verdict Word(double? gap, double? accepted)
    {
        if (Status <= ValueState.Unconfirmed || Share is not { } share || !double.IsFinite(LargestLag + LagAtEnds + StuckAtEnds + Error) || double.IsNaN(share))
            return Verdict.NotVerified;
        if ((gap is { } most ? LagAtEnds > most + Near : StuckAtEnds > Near) || LargestLag > accepted + Near)
            return Verdict.Refused;
        // A supposed number, just at a limit, or a lag that waits for a choice.
        return Status <= ValueState.Supposed || LagAtEnds > (gap - Near ?? Near) || LargestLag > (accepted - Near ?? gap - Near ?? Near) || !(share < 1 - Errors * MotorLoad.ShareError)
            ? Verdict.Depends : Verdict.Good;
    }

    // How each motor of the machine follows its order from the start of the state to the end, or null for a joint with no motor. No list: the calculation has no
    // number, and Fault says why. Margin is the gap that must be exact: the calculation settles to 1/10 of it, and nearer than 2 times it to a limit the word is "depends".
    public static (IReadOnlyList<FollowedOrder?>? Motors, MotionFault? Fault) Of(
        MotionStep motion, OutsideTimes outside, MotionState start, double end, double margin, CancellationToken stop = default)
    {
        const int numbers = 3;
        var motors = motion.Motors;
        if (MotorLoad.Of(motion, outside, end, out var fault, stop) is not { } loads)
            return (null, fault);
        double[][] planned = [.. motors.Select(motor => motor is null ? [] : motor.Order.Ends.ToArray())];
        var (speeds, accelerations) = (new double[motors.Count], new double[motors.Count]);
        void Read(StepResult step, double[] found)
        {
            for (var joint = 0; joint < motors.Count; joint++)
            {
                // A change of speed below NoLag is a rounding, and a cut can make a very short part.
                var (from, to) = (step.Start.Speeds[joint], step.End.Speeds[joint]);
                speeds[joint] = Math.Max(speeds[joint], Math.Abs(to));
                accelerations[joint] = Math.Max(accelerations[joint], (Math.Abs(to - from) - NoLag) / (step.End.Time - step.Start.Time));
                if (motors[joint] is not { } motor || motor.Lag(step) is not { } lag)
                    continue;
                var at = numbers * joint;
                found[at] = Math.Max(found[at], lag);
                if (!planned[joint].Any(time => Math.Abs(step.End.Time - time) <= SameTime * end))
                    continue;
                found[at + 1] = Math.Max(found[at + 1], lag);
                if (motor.Share(step.Motors[joint], (step.Start.Speeds[joint] + step.End.Speeds[joint]) / 2) >= 1 - AtLimit)
                    found[at + 2] = Math.Max(found[at + 2], lag);
            }
        }
        double[] ends = [.. MotorLoad.Limits(motors, outside, end).Skip(1)];
        var settled = SettledMotion.Of(motion, start, ends, Math.Min(end, outside.Shortest), [.. Enumerable.Repeat(margin, numbers * motors.Count)], Read, stop);
        double ErrorOf(int joint) => Enumerable.Range(numbers * joint, numbers)
            .Max(i => Math.Max(PartOfMargin * margin, Math.Max(settled.Changes[i], PartOfApart * settled.Apart[i])));
        return settled.Numbers is not { } found
            ? (null, settled.Fault)
            : ([.. motors.Select((motor, joint) => motor is null ? null : new FollowedOrder(
                found[numbers * joint], found[numbers * joint + 1], found[numbers * joint + 2], ErrorOf(joint), loads[joint]!.Share, settled.Status)
                { LargestSpeed = speeds[joint], LargestAcceleration = accelerations[joint] })], null);
    }
}
