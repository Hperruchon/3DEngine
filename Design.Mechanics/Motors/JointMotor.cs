using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Motors;

// A motor with its transmission, as its joint feels it, with the numbers of one run, and what the program wants from it (docs/design/sheets/pieces-reliees.md,
// sections 3.8 to 3.10). Joint is the number of the joint in the list. Status is the weakest state of its numbers.
//
// A motor that pushes in its motion is below its line. A motor that brakes has at most its blocked effort. The program closes the gap to its place, as far as the motor can.
public sealed record JointMotor(int Joint, MotorAtJoint Side, SpeedLine Line, JointOrder Order, ValueState Status)
{
    // A stepper is on its line when it pushes and also when it brakes, and nothing holds its place above the last speed of the line.
    public bool IsStepper { get; init; }

    // How much of the motor an effort takes at one speed: 1 is the limit. Null: the line does not say what the motor gives at this speed.
    public double? Share(double effort, double speed)
    {
        if (IsStepper)
            return Math.Abs(speed) > Line.LastSpeed ? null : Line.At(Math.Abs(speed)).Effort is > 0 and var curve ? Math.Abs(effort) / curve : double.PositiveInfinity;
        if (!Line.IsComplete && Math.Abs(speed) > Line.LastSpeed)
            return null;
        var most = Line.At(Math.Abs(speed)).Effort;
        if (effort * speed > 0)
            return most > 0 ? Math.Abs(effort) / most : double.PositiveInfinity;
        // Above its free speed, the motor brakes, and it cannot brake less than its line.
        return Math.Max(Math.Abs(effort) / Line.Stall, most < 0 ? Math.Min(-most, Line.Stall) / Math.Abs(effort) : 0);
    }

    // The gap between the wanted place and the real one, at the end of a part of a step. Null: the order gives no place then.
    public double? Lag(StepResult step) =>
        Order.Wanted(step.End.Time, (step.Start.Time + step.End.Time) / 2) is { } wanted ? Math.Abs(wanted.Value - step.End.Values[Joint]) : null;

    // The effort of a motor on a joint that stands. A motor that wants to move and cannot gives all that it has. A joint gets no help from its friction, but
    // a transmission that holds alone holds it.
    internal double Standing(double load, double? aim) =>
        aim is null ? 0 : aim != 0 ? Math.Sign(aim.Value) * Line.Stall : Side.Back > 0 ? Math.Clamp(load, -Line.Stall, Line.Stall) : 0;

    // The two limits of the motor in one direction of the motion, as straight lines of x: effort - Slope x. Middle is a speed near the one of the middle of the step.
    private (double Low, double LowSlope, double High, double HighSlope) Limits(double direction, double speed, double middle)
    {
        var (effort, fall) = Line.At(Math.Abs(middle));
        effort += fall * (Math.Abs(middle) - direction * speed);
        var slope = fall / 2;
        if (!(effort > -Line.Stall))
            (effort, slope) = (-Line.Stall, 0);
        return direction > 0 ? (-Line.Stall, 0, effort, slope) : (-effort, slope, Line.Stall, 0);
    }

    // A joint that moves in one direction in the step. Speed is at the start, and guess is near the speed at the end.
    internal GearedRow Moving(double direction, double speed, double guess, double? aim)
    {
        var friction = -direction * Side.Friction;
        if (aim is not { } target)
            return new(Side, [PushPiece.Free(friction, 0, direction)], 0);
        var (low, lowSlope, high, highSlope) = Limits(direction, speed, (speed + guess) / 2);
        var change = target - speed;
        return new(Side, [
            PushPiece.Free(high + friction, highSlope, direction),
            PushPiece.Fixed(change, low - lowSlope * change + friction, high - highSlope * change + friction, direction),
            PushPiece.Free(low + friction, lowSlope, direction)], 1);
    }

    // A joint at rest. The motor gives what holds it, or it starts to move. Range has an infinite side where a stop is.
    internal GearedRow Rest(double? aim, PushRange range)
    {
        var (friction, stall) = (Side.Friction, Line.Stall);
        List<PushPiece> below = [], above = [];
        double low, high;
        if (aim is not { } target)
        {
            (low, high) = (-friction, friction);
            below.Add(PushPiece.Free(friction, 0, -1));
            above.Add(PushPiece.Free(-friction, 0, 1));
        }
        else
        {
            low = target > 0 ? stall - friction : -stall - friction;
            high = target < 0 ? -stall + friction : stall + friction;
            below.AddRange(target < 0 ? Moving(-1, 0, target, aim).Pieces : [PushPiece.Free(stall + friction, 0, -1)]);
            above.AddRange(target > 0 ? Moving(1, 0, target, aim).Pieces : [PushPiece.Free(-stall - friction, 0, 1)]);
        }
        if (double.IsInfinity(range.High))
            (below, high) = ([], double.PositiveInfinity);
        if (double.IsInfinity(range.Low))
            (above, low) = ([], double.NegativeInfinity);
        return new(Side, [.. below, PushPiece.Fixed(0, low, high, 0), .. above], below.Count);
    }
}
